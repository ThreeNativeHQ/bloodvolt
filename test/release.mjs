// node test/release.mjs   A clean clone builds and runs with the commands of "Build from source" in CONTRIBUTING.md, and it
// builds the sample game. The clone is of the committed state. It needs the network and a WebGPU card.
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {existsSync, mkdtempSync, readFileSync, rmSync, statSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
import {browser} from './reference/browser.mjs'
import {hook, ready} from './reference/gpu.mjs'

const root = resolve(import.meta.dirname, '..')
const section = readFileSync(join(root, 'CONTRIBUTING.md'), 'utf8').split('\n## Build from source\n')[1]?.split('\n## ')[0]
assert.ok(section, 'CONTRIBUTING.md has the build steps')
const commands = [...section.matchAll(/```sh\n([\s\S]*?)```/g)].flatMap(block => block[1].trim().split('\n'))

const dir = mkdtempSync(join(tmpdir(), 'ue-release-')), clone = join(dir, 'clone')
// No shared cache of the developer: tools/setup gets the pinned dependency as a new user does.
const env = {...process.env}
delete env.THREEBLOOD
delete env.BLOOD
const shell = command => {
  console.log('$ ' + command)
  execFileSync('sh', ['-c', command], {cwd: clone, env, stdio: ['ignore', 'ignore', 'inherit'], timeout: 1800000})
}

// The page draws, and it says nothing about an error.
async function page(dist, what) {
  await browser(dist, async tab => {
    const errors = []
    tab.on('pageerror', error => errors.push(error.message))
    await ready(tab)
    let time = 0
    for (let i = 0; i < 60; i++) {
      await tab.evaluate(t => window.tick(t), time += 1000 / 60)
      await tab.waitForTimeout(20)
    }
    assert.equal(await tab.locator('p').textContent(), '', what)
    assert.deepEqual(errors, [], what)
    assert.ok(await tab.evaluate(() => window.stats.draws) > 0, what + ' draws nothing')
  }, hook)
  console.log(what + ' runs in the browser')
}

try {
  const seen = new Set()
  for (const command of commands) {
    if (command.startsWith('git clone ')) {
      execFileSync('git', ['clone', '--quiet', '--no-hardlinks', root, clone])
      seen.add('clone')
    } else if (command.startsWith('cd ')) {
      continue
    } else if (command.startsWith('python3 -m http.server ')) {
      // The test has its own server.
      await page(join(clone, 'dist'), 'the ring example')
      seen.add('page')
    } else if (command.startsWith('tools/')) {
      shell(command)
      seen.add(command.split(' ')[0])
    } else {
      // The Linux player: draw some frames on a virtual display, save the last one, and end.
      const out = join(dir, 'frame.png')
      shell(`STRESS_MODE=capture STRESS_FRAMES=30 STRESS_OUT=${out} xvfb-run -a -s '-screen 0 1280x720x24' ${command}`)
      // A picture of one color compresses to a few thousand bytes.
      assert.ok(existsSync(out) && statSync(out).size > 10000, 'the Linux player drew no picture')
      console.log('the ring example runs on Linux')
      seen.add('linux')
    }
  }
  for (const step of ['clone', 'tools/setup', 'tools/web/build', 'page', 'tools/native/build', 'linux'])
    assert.ok(seen.has(step), 'the build steps have no step for ' + step)
  shell('rm -rf dist && tools/web/build examples/game')
  await page(join(clone, 'dist'), 'the sample game')
  console.log('release: a clean clone builds and runs with the steps of CONTRIBUTING.md')
} finally {
  rmSync(dir, {recursive: true, force: true})
}
