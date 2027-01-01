// The test of the native players. .github/workflows/platforms.yml runs it on each system. It needs no package.
//   node test/platforms.mjs draw <target> <programs> <pictures>    plays 5 seconds of the sample game, and asks the system
//   node test/platforms.mjs compare <reference> <pictures>         against the Linux pictures of the same run
// test/platforms/build makes the programs. For Android and iOS, `draw` uses the running emulator or simulator.
import assert from 'node:assert/strict'
import {execFileSync, spawnSync} from 'node:child_process'
import {mkdirSync, readFileSync, writeFileSync} from 'node:fs'
import {join, resolve} from 'node:path'
import {decodePng} from '../.tools/threeblood/test/png.mjs'

const appId = name => name === 'game' ? 'com.example.gemrun' : 'org.threeblood.app'
// The clock goes on by 1/60 s in each frame, so each system draws the same moment: physics, paths and animation too.
const settings = (name, out) => ({
  STRESS_MODE: 'capture', STRESS_THREADS: '2', STRESS_FREEZE: '0', STRESS_STEP: '16.6666667', STRESS_FRAMES: name === 'game' ? '300' : '3',
  STRESS_OUT: out, STRESS_SEED: '7', STRESS_CPU_ADAPTER: '1',
})
const call = (command, ...args) => execFileSync(command, args, {maxBuffer: 1 << 28, timeout: 600000})
const adb = (...args) => call('adb', ...args), simctl = (...args) => call('xcrun', 'simctl', ...args)
const pause = seconds => new Promise(done => setTimeout(done, seconds * 1000))

// Each player gives its log. The picture goes to <pictures>/<name>.png.
async function phone(start, log) {
  start()
  for (let i = 0; i < 1200; i++) {
    const text = log()
    if (/^exit \d+$/m.test(text)) { assert.match(text, /^exit 0$/m, text.slice(-3000)); return text }
    await pause(1)
  }
  assert.fail('the app did not end: ' + log().slice(-3000))
}
const players = {
  desktop(program, name, out) {
    const run = spawnSync(join(program, 'threeblood-host'), [], {env: {...process.env, XDG_CONFIG_HOME: resolve(out, '../config'), ...settings(name, out)}, encoding: 'utf8', timeout: 600000})
    assert.equal(run.status, 0, `${name}: ${run.error ?? run.signal ?? ''} ${run.stderr}`)
    return run.stderr
  },
  async android(program, name, out, first) {
    const APP = appId(name)
    if (first) adb('install', '-r', '-g', join(program, 'threeblood.apk'))
    adb('shell', 'am', 'force-stop', APP)
    adb('shell', 'run-as', APP, 'rm', '-f', 'files/host.log')
    const text = await phone(
      () => adb('shell', 'am', 'start', '-W', '-n', APP + '/org.threeblood.app.GameActivity', ...Object.entries(settings(name, name + '.png')).flatMap(([key, value]) => ['-e', key, value])),
      () => spawnSync('adb', ['exec-out', 'run-as', APP, 'cat', 'files/host.log'], {encoding: 'utf8', maxBuffer: 1 << 28}).stdout)
    writeFileSync(out, adb('exec-out', 'run-as', APP, 'cat', `files/${name}.png`))
    return text
  },
  ios(program, name, out, first) {
    const APP = appId(name)
    if (first) simctl('install', 'booted', join(program, 'threeblood-host.app'))
    const log = resolve('ios.log')
    writeFileSync(log, '')
    return phone(() => execFileSync('xcrun', ['simctl', 'launch', '--terminate-running-process', '--stderr=' + log, 'booted', APP], {
      env: {...process.env, ...Object.fromEntries(Object.entries(settings(name, out)).map(([key, value]) => ['SIMCTL_CHILD_' + key, value]))}, timeout: 600000,
    }), () => readFileSync(log, 'utf8'))
  },
}

// Application.platform, SystemInfo.operatingSystemFamily and the start of SystemInfo.operatingSystem in Unity.
const SYSTEMS = {
  'linux-x64': [13, 3, 'Linux'], 'windows-x64': [2, 2, 'Windows'], 'macos-arm64': [1, 1, 'Mac OS X'],
  'android-arm64': [11, 0, 'Android OS'], 'ios-sim-arm64': [8, 0, 'iOS'],
}
async function draw(target, programs, pictures) {
  const system = SYSTEMS[target], mobile = /android|ios/.test(target), player = players[mobile ? target.split('-')[0] : 'desktop']
  assert(system, 'the target is one of ' + Object.keys(SYSTEMS))
  mkdirSync(pictures, {recursive: true})
  const run = async (name, first = true) => {
    const text = await player(join(programs, name), name, resolve(pictures, name + '.png'), first)
    writeFileSync(join(pictures, name + '.log'), text)
    assert.doesNotMatch(text, /error|panick|exception|threeblood-host:/i, name)
    return text
  }
  await run('game')
  const facts = text => Object.fromEntries([...text.matchAll(/^SYSTEM (\w+) (.*?)\r?$/gm)].map(match => match.slice(1)))
  const one = facts(await run('system')), two = facts(await run('system', false))
  console.log(target, two)
  assert.deepEqual([+two.platform, +two.family, two.mobile], [...system.slice(0, 2), String(mobile)])
  assert(two.system.startsWith(system[2]), two.system)
  assert(+two.processors >= 1 && +two.memory > 500, 'the processors and the memory')
  const folder = /^(\/|[A-Z]:\/).*\/%00Nul\.txt\/Ca\$h%3A Deluxe%2E$/
  assert.match(two.data, folder)
  assert.match(two.temporary, folder)
  assert.equal(+two.runs, +one.runs + 1, 'PlayerPrefs of the run before')
  console.log(target + ': the game plays, the system answers and a setting stays')
}

function compare(reference, pictures) {
  const a = decodePng(join(reference, 'game.png')), b = decodePng(join(pictures, 'game.png'))
  assert.deepEqual([b.width, b.height], [a.width, a.height])
  let near = 0
  const colors = new Map()
  for (let i = 0; i < a.rgba.length; i += 4) {
    if ([0, 1, 2].every(j => Math.abs(a.rgba[i + j] - b.rgba[i + j]) <= 8)) near++
    const color = b.rgba.readUInt32LE(i)
    colors.set(color, (colors.get(color) ?? 0) + 1)
  }
  const pixels = a.width * a.height, equal = near / pixels, scene = 1 - Math.max(...colors.values()) / pixels
  console.log(`game: ${(equal * 100).toFixed(2)}% within 8 levels of Linux, scene ${(scene * 100).toFixed(0)}%`)
  assert(scene > 0.2, 'the picture is blank')
  assert(equal >= 0.98, 'the picture is not the one of Linux')
}

const [mode, ...args] = process.argv.slice(2)
await {draw, compare}[mode](...args)
