// node test/cli.mjs [api|errors|run]   The command-line tool in a folder with a space in its name.
import assert from 'node:assert/strict'
import {spawn, spawnSync} from 'node:child_process'
import {existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync, symlinkSync, writeFileSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
import {chromium} from 'playwright'
import {hook, ready} from './reference/gpu.mjs'

const root = resolve(import.meta.dirname, '..')
const engine = join(root, 'tools/cli/engine')
const sleep = ms => new Promise(done => setTimeout(done, ms))

function tool(args, options = {}) {
  return spawnSync(engine, args, {encoding: 'utf8', ...options})
}

function ok(args, options) {
  const result = tool(args, options)
  assert.equal(result.status, 0, `engine ${args.join(' ')} failed:\n${result.stdout}${result.stderr}`)
  return result.stdout + result.stderr
}

function tempDir() {
  return mkdtempSync(join(tmpdir(), 'cli test-'))
}

function newGame(dir, folder) {
  const game = join(dir, folder)
  ok(['new', game], {cwd: dir})
  return game
}

async function startProcess(command, args, options) {
  const child = spawn(command, args, {stdio: ['ignore', 'pipe', 'pipe'], detached: true, ...options})
  child.output = ''
  child.stdout.on('data', data => { child.output += data })
  child.stderr.on('data', data => { child.output += data })
  return child
}

function waitForExit(child, timeout) {
  if (child.exitCode !== null || child.signalCode) return Promise.resolve(true)
  return new Promise(done => {
    const onExit = () => { clearTimeout(timer); done(true) }
    const timer = setTimeout(() => { child.off('exit', onExit); done(false) }, timeout)
    child.once('exit', onExit)
  })
}

async function stopProcess(child) {
  if (!child || child.exitCode !== null || child.signalCode) return
  try { process.kill(-child.pid, 'SIGTERM') } catch {}
  if (await waitForExit(child, 5000)) return
  try { process.kill(-child.pid, 'SIGKILL') } catch {}
  await waitForExit(child, 5000)
}

async function waitForOutput(child, test, what, timeout = 400000) {
  const deadline = Date.now() + timeout
  while (Date.now() < deadline) {
    if (test(child.output)) return
    if (child.exitCode !== null || child.signalCode) throw Error(what + ' ended early:\n' + child.output)
    await sleep(100)
  }
  throw Error(what + ' timed out:\n' + child.output)
}

async function moreThanOneColor(file) {
  const chrome = await chromium.launch()
  try {
    const page = await chrome.newPage()
    return await page.evaluate(async data => {
      const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + data)).blob())
      const canvas = new OffscreenCanvas(64, 64).getContext('2d')
      canvas.drawImage(bitmap, 0, 0, 64, 64)
      const pixels = canvas.getImageData(0, 0, 64, 64).data
      const seen = new Set()
      for (let i = 0; i < pixels.length; i += 4) seen.add((pixels[i] << 16) | (pixels[i + 1] << 8) | pixels[i + 2])
      return seen.size > 1
    }, readFileSync(file).toString('base64'))
  } finally {
    await chrome.close()
  }
}

function api() {
  const dir = tempDir()
  try {
    const game = join(dir, 'new game')
    const printed = ok(['new', game], {cwd: dir})
    assert.ok(printed.trim().length > 0, 'new prints the next command')
    for (const file of ['package.blood', 'main.blood', 'AGENTS.md', 'CLAUDE.md', '.gitignore'])
      assert.ok(existsSync(join(game, file)), 'new writes ' + file)
    assert.match(readFileSync(join(game, 'package.blood'), 'utf8'), /name: "new_game"/)
    assert.match(readFileSync(join(game, 'main.blood'), 'utf8'), /namespace new_game/)
    assert.equal(readFileSync(join(game, 'CLAUDE.md'), 'utf8'), '@AGENTS.md\n')
    assert.equal(readFileSync(join(game, '.gitignore'), 'utf8'), '/build/\n')
    const agents = readFileSync(join(game, 'AGENTS.md'), 'utf8')
    assert.ok(agents.includes('engine api <words>'), 'AGENTS.md names the api search')
    assert.ok(agents.split('\n').filter(Boolean).length <= 8, 'AGENTS.md is at most 8 lines')

    const link = join(dir, 'mytool')
    symlinkSync(engine, link)
    const linkedGame = join(dir, 'linked game')
    const linked = spawnSync(link, ['new', linkedGame], {cwd: dir, encoding: 'utf8'})
    assert.equal(linked.status, 0, `mytool new failed:\n${linked.stdout}${linked.stderr}`)
    const linkedAgents = readFileSync(join(linkedGame, 'AGENTS.md'), 'utf8')
    assert.ok(linkedAgents.includes('mytool api <words>'), 'AGENTS.md uses the command name:\n' + linkedAgents)
    assert.ok(!linkedAgents.includes('engine'), 'AGENTS.md has no placeholder command name:\n' + linkedAgents)

    const quotedParent = join(dir, 'quoted parent')
    mkdirSync(quotedParent)
    const quotedName = "a'$(x)"
    const quoted = ok(['new', quotedName], {cwd: quotedParent})
    const cdLine = quoted.split('\n').find(line => line.startsWith('cd '))
    assert.ok(cdLine, 'new prints a cd command:\n' + quoted)
    const cd = spawnSync('sh', ['-c', cdLine.split(' && ')[0] + ' && pwd -P'], {cwd: quotedParent, encoding: 'utf8'})
    assert.equal(cd.status, 0, 'the printed cd command works:\n' + cd.stderr)
    assert.equal(cd.stdout.trim(), realpathSync(join(quotedParent, quotedName)))

    const dot = join(dir, 'dot game')
    mkdirSync(dot)
    ok(['new', '.'], {cwd: dot})
    assert.match(readFileSync(join(dot, 'package.blood'), 'utf8'), /name: "dot_game"/)
    assert.match(readFileSync(join(dot, 'main.blood'), 'utf8'), /namespace dot_game/)

    spawnSync('git', ['init', '-q'], {cwd: game, encoding: 'utf8'})
    const ignore = spawnSync('git', ['check-ignore', 'build/x'], {cwd: game, encoding: 'utf8'})
    assert.equal(ignore.status, 0, 'git ignores build/')

    const bloom = ok(['api', 'bloom'], {cwd: game})
    assert.ok(bloom.includes('BloomNode.new'), bloom)
    assert.ok(bloom.includes('inputNode: N'), 'bloom shows the signature:\n' + bloom)
    assert.ok(bloom.includes('-> BloomNode'), 'bloom shows the return type:\n' + bloom)
    const raycast = ok(['api', 'raycast'], {cwd: game})
    assert.ok(raycast.includes('Physics.Raycast'), raycast)
    assert.ok(!raycast.includes('Physics.Raycast__'), 'raycast hides the overload suffix')
    const groups = ok(['api'], {cwd: game})
    for (const group of ['Unity', 'ThreeBlood', 'Own features'])
      assert.ok(groups.includes(group), 'api lists ' + group + ':\n' + groups)
    const groupLines = groups.trimEnd().split('\n')
    const ownAt = groupLines.indexOf('Own features')
    assert.ok(ownAt >= 0, 'api lists Own features:\n' + groups)
    assert.deepEqual(groupLines.slice(ownAt), ['Own features', '  None yet.'], 'Own features has only the empty note')
    assert.ok(groups.includes('api raycast') && groups.includes('api bloom'), 'api shows example searches')
    const onBefore = ok(['api', 'onBeforeRender'], {cwd: game})
    assert.ok(onBefore.includes('ThreeBlood.onBeforeRender'), onBefore)
    assert.ok(!onBefore.includes('bridge()'), 'api prints signatures without bodies:\n' + onBefore)
    const bodyOnly = tool(['api', 'bridge'], {cwd: game})
    assert.equal(bodyOnly.status, 1, 'api does not match words in function bodies:\n' + bodyOnly.stdout + bodyOnly.stderr)
    const none = tool(['api', 'zzz_no_such_name'], {cwd: game})
    assert.equal(none.status, 1, 'a search without a result exits 1')
    assert.ok((none.stdout + none.stderr).trim().length > 0, 'a search without a result says so')

    const taken = join(dir, 'taken')
    mkdirSync(taken)
    writeFileSync(join(taken, 'keep.txt'), 'keep')
    const before = readdirSync(taken).sort()
    const refused = tool(['new', taken], {cwd: dir})
    assert.equal(refused.status, 1, 'new refuses a folder with files')
    assert.ok((refused.stdout + refused.stderr).trim().length > 0, 'new refusal has a message')
    assert.deepEqual(readdirSync(taken).sort(), before)
    assert.equal(readFileSync(join(taken, 'keep.txt'), 'utf8'), 'keep')

    const reserved = tool(['new', join(dir, 'web')], {cwd: dir})
    assert.equal(reserved.status, 1, 'new refuses a reserved name')
    assert.ok(!existsSync(join(dir, 'web')), 'a reserved name makes no folder')
    const namedGame = join(dir, 'game')
    ok(['new', namedGame], {cwd: dir})
    assert.match(readFileSync(join(namedGame, 'package.blood'), 'utf8'), /name: "game"/)
    for (const name of ['fn', 'test']) {
      const keyword = tool(['new', join(dir, name)], {cwd: dir})
      assert.equal(keyword.status, 1, `new refuses the Blood keyword ${name}`)
      assert.ok((keyword.stdout + keyword.stderr).trim().length > 0, 'the refusal has a message')
      assert.ok(!existsSync(join(dir, name)), `a refused keyword makes no folder: ${name}`)
    }
    console.log('api: new, api and the groups work')
  } finally {
    rmSync(dir, {recursive: true, force: true})
  }
}

async function errors() {
  const dir = tempDir()
  try {
    const game = newGame(dir, 'error app')
    const outside = tool(['build', 'web'], {cwd: dir})
    assert.equal(outside.status, 1, 'build outside a game exits 1')
    assert.ok((outside.stdout + outside.stderr).trim().length > 0, 'build outside a game says why')

    ok(['build', 'web'], {cwd: game})
    const index = join(game, 'build/web/index.html')
    assert.ok(existsSync(index), 'build web writes build/web')
    const good = readFileSync(index)
    const sentinel = join(game, 'build/web/keep.txt')
    writeFileSync(sentinel, 'last good')

    const main = join(game, 'main.blood')
    const original = readFileSync(main, 'utf8')
    const bad = 'noSuchName'
    const addition = (original.endsWith('\n') ? '' : '\n') + `pub fn Bad() {\n    let x = ${bad} // "game/hero"\n}\n`
    writeFileSync(main, original + addition)
    const lines = readFileSync(main, 'utf8').split('\n')
    const line = lines.findIndex(text => text.includes(bad)) + 1
    const column = lines[line - 1].indexOf(bad) + 1
    const broken = tool(['build', 'web'], {cwd: game})
    assert.notEqual(broken.status, 0, 'the bad build fails')
    const text = broken.stdout + broken.stderr
    assert.ok(text.includes('main.blood'), text)
    assert.ok(text.includes(`main.blood:${line}:${column}`), `the error is at ${line}:${column}:\n${text}`)
    assert.ok(!text.includes('game/main.blood'), 'the error path is the user file')
    assert.ok(text.includes('"game/hero"'), 'the source line keeps "game/hero":\n' + text)
    assert.ok(!readdirSync(join(game, 'build')).some(name => name.startsWith('.web.')), 'the failed build removes its temporary folder')
    assert.ok(existsSync(sentinel), 'the last good build stays')
    assert.ok(readFileSync(index).equals(good), 'the last good page stays')

    writeFileSync(main, original)
    const interrupted = await startProcess(engine, ['build', 'web'], {cwd: game})
    try {
      await sleep(2000)
      assert.ok(readdirSync(join(game, 'build')).some(name => name.startsWith('.web.')), 'the running build has a temporary folder')
      process.kill(-interrupted.pid, 'SIGINT')
      assert.ok(await waitForExit(interrupted, 10000), 'the build ends after SIGINT:\n' + interrupted.output)
      assert.ok(interrupted.exitCode !== null && interrupted.exitCode !== 0, 'SIGINT makes the build fail with a code:\n' + interrupted.output)
      assert.ok(!readdirSync(join(game, 'build')).some(name => name.startsWith('.web.')), 'SIGINT removes the temporary folder:\n' + interrupted.output)
    } finally {
      await stopProcess(interrupted)
    }
    console.log(`errors: the bad build names main.blood:${line}:${column} and keeps the last good build`)
  } finally {
    rmSync(dir, {recursive: true, force: true})
  }
}

async function run() {
  const dir = tempDir(), processes = []
  try {
    const game = newGame(dir, 'run app')
    const web = await startProcess(engine, ['run', 'web'], {cwd: game})
    processes.push(web)
    await waitForOutput(web, text => /http:\/\/127\.0\.0\.1:\d+/.test(text), 'engine run web')
    const address = web.output.match(/http:\/\/127\.0\.0\.1:\d+\/?/)[0]
    const chrome = await chromium.launch({args: ['--enable-unsafe-webgpu', '--use-angle=vulkan', '--enable-features=Vulkan']})
    try {
      const page = await chrome.newPage()
      const errors = []
      page.on('pageerror', error => errors.push(error.message))
      await hook(page)
      const response = await page.goto(address)
      assert.equal(await page.evaluate(() => crossOriginIsolated), true, 'the page is cross-origin isolated')
      assert.equal(response.headers()['cross-origin-opener-policy'], 'same-origin')
      assert.equal(response.headers()['cross-origin-embedder-policy'], 'require-corp')
      assert.equal(response.headers()['cache-control'], 'no-store')
      await ready(page)
      let time = 0
      for (let i = 0; i < 60; i++) {
        await page.evaluate(t => window.tick(t), time += 1000 / 60)
        await page.waitForTimeout(20)
      }
      assert.equal(await page.locator('p').textContent(), '')
      assert.deepEqual(errors, [])
      assert.ok(await page.evaluate(() => window.stats.draws) > 0, 'the page draws')
      const type = await page.evaluate(async () => (await fetch('./app.wasm')).headers.get('content-type'))
      assert.equal(type, 'application/wasm')
    } finally {
      await chrome.close()
    }
    await stopProcess(web)

    const png = join(dir, 'frame.png')
    const linux = await startProcess('hidden-display', [engine, 'run'], {
      cwd: game,
      env: {...process.env, STRESS_MODE: 'capture', STRESS_FRAMES: '30', STRESS_OUT: png},
    })
    processes.push(linux)
    assert.ok(await waitForExit(linux, 600000), 'engine run ends after the captured frames:\n' + linux.output)
    assert.equal(linux.exitCode, 0, 'engine run failed:\n' + linux.output)
    assert.ok(existsSync(png), 'the Linux player wrote a picture')
    assert.ok(await moreThanOneColor(png), 'the Linux picture has more than one color')
    console.log('run: the browser page is isolated and draws, and the Linux player draws')
  } finally {
    for (const child of processes) await stopProcess(child)
    rmSync(dir, {recursive: true, force: true})
  }
}

const parts = {api, errors, run}
const chosen = process.argv[2] ? [process.argv[2]] : ['api', 'errors', 'run']
for (const part of chosen) {
  assert.ok(parts[part], 'unknown part: ' + part)
  await parts[part]()
}
