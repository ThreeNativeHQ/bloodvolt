// PRD-041: a new material does not stop the game when it first appears.
//   node test/first-draw.mjs [speed] [linux] [web] [count]
//     speed  the measurement of both hosts: three runs each, the longest frame of each round of 60 frames
//     linux  the same on Linux only (AC-1)
//     web    the same in the browser (AC-2), with a new profile of the browser for each run
//     count  the pipelines made after Shader.WarmupAllShaders() while the game spawns (AC-3), the groups of
//            instancingFrame, the calls from Awake and Start, and modes 4 to 10 of the app (a late caster, pools of
//            instancing enemies, callbacks, a static batch, a mirrored copy). FIRST_DRAW_COUNT_MODES picks modes, FIRST_DRAW_WEB_ONLY=1 leaves
//            out the Linux player.
//     build  builds the apps and runs nothing: with FIRST_DRAW_WORKSPACE the next parts reuse them
//   No argument runs linux, web and count. The time measurements need the graphics card alone, so the command
//   holds the word speed, which gives it the exclusive lock of desk.sh.
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, statSync, writeFileSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'

const root = resolve(import.meta.dirname, '..')
const limit = 2.0
const parts = new Set(process.argv.slice(2))
const all = parts.size === 0
for (const part of parts) if (!['speed', 'linux', 'web', 'count', 'build'].includes(part)) { console.error('usage: node test/first-draw.mjs [speed] [linux] [web] [count] [build]'); process.exit(2) }
const wantCount = all || parts.has('count')
const wantLinux = all || parts.has('linux') || parts.has('speed')
const wantWeb = all || parts.has('web') || parts.has('speed')
const buildOnly = parts.has('build')
const webOnly = !!process.env.FIRST_DRAW_WEB_ONLY
const workspace = process.env.FIRST_DRAW_WORKSPACE || mkdtempSync(join(tmpdir(), 'first-draw-'))

// The app with its two prefabs of Resources: the warden of the sample game and the hero of test/assets.
function build(mode) {
  const dir = join(workspace, `mode-${mode}`), app = join(dir, 'app')
  if (!existsSync(join(app, 'main.blood'))) {
    cpSync(join(root, 'test/first-draw/app'), app, { recursive: true })
    // The copy is outside the repository, so the builds need the files of the project.
    execFileSync(join(root, 'tools/cli/engine'), ['init'], { cwd: app, stdio: 'inherit' })
    mkdirSync(join(app, 'assets/Resources/models'), { recursive: true })
    cpSync(join(root, 'examples/game/assets/Resources/models/warden.glb'), join(app, 'assets/Resources/models/warden.glb'))
    cpSync(join(root, 'test/assets/unity/Resources/models/hero.glb'), join(app, 'assets/Resources/models/hero.glb'))
    const main = join(app, 'main.blood'), text = readFileSync(main, 'utf8')
    assert.equal(text.split('const MODE:i32 = 0').length, 2, 'the MODE line of the app')
    writeFileSync(main, text.replace('const MODE:i32 = 0', `const MODE:i32 = ${mode}`))
  }
  if (!existsSync(join(dir, 'web/dist/app.wasm'))) {
    mkdirSync(join(dir, 'web'), { recursive: true })
    execFileSync(join(root, 'tools/web/build'), [app], { cwd: join(dir, 'web'), stdio: 'inherit' })
  }
  if (!webOnly && !existsSync(join(dir, 'linux/threeblood-host'))) execFileSync(join(root, 'tools/native/build'), [app, join(dir, 'linux')], { stdio: 'inherit' })
  return { web: join(dir, 'web/dist'), host: join(dir, 'linux/threeblood-host') }
}

// The three rounds of the game: "first-draw round <n> <microseconds>".
function rounds(text) {
  const found = [...text.matchAll(/first-draw round (\d+) (-?\d+)/g)].map(match => ({ round: Number(match[1]), ms: Number(match[2]) / 1000 }))
  assert.deepEqual(found.map(row => row.round), [1, 2, 3], 'the three rounds in the log of the game:\n' + text.slice(-2000))
  return found.map(row => row.ms)
}
const show = ms => `${ms.toFixed(1)} ms`
function report(host, run, ms, load) {
  console.log(`first-draw ${host} run ${run}: round 1 ${show(ms[0])}, round 2 ${show(ms[1])}, round 3 ${show(ms[2])}, first - second ${show(ms[1] - ms[2])}, load ${load.map(v => v.toFixed(1)).join(' ')}`)
}
const median = values => [...values].sort((a, b) => a - b)[Math.floor(values.length / 2)]

// Linux: the player in measure mode. A player has an empty driver cache at its first start, so each run gets its own
// new, empty cache folders (the GL disk cache and the cache home of the driver) and no cache is shared.
function linuxRuns(built) {
  const runs = []
  for (let i = 0; i < 3; i++) {
    const cache = join(workspace, `linux-cache-${i}`)
    const home = join(cache, 'home'), gl = join(cache, 'gl')
    mkdirSync(home, { recursive: true })
    mkdirSync(gl, { recursive: true })
    const csv = join(workspace, `linux-${i}.csv`)
    const run = spawnSync(built.host, [], { encoding: 'utf8', timeout: 120000, env: { ...process.env, WAYLAND_DISPLAY: '',
      STRESS_MODE: 'measure', STRESS_SETTLE: '1', STRESS_PROFILE: '4', STRESS_UNCAPPED: '1', STRESS_OUT: csv,
      XDG_CACHE_HOME: home, __GL_SHADER_DISK_CACHE_PATH: gl } })
    assert.equal(run.status, 0, 'the Linux player: ' + run.stderr.slice(-2000))
    assert.doesNotMatch(run.stderr, /validation error/i)
    const ms = rounds(run.stderr)
    runs.push(ms)
    report('linux', i + 1, ms, loadavg())
    const rows = readFileSync(csv, 'utf8').trim().split('\n').slice(1).map(row => Number(row.split(',')[0]))
    const warm = /first-draw pipelines warm (\d+)/.exec(run.stderr), before = /first-draw pipelines before (\d+)/.exec(run.stderr), after = /first-draw pipelines after (\d+)/.exec(run.stderr)
    console.log(`first-draw linux run ${i + 1}: measure mode ${rows.length} frames, longest FrameTime ${show(Math.max(...rows))}, p50 ${show(median(rows))}, pipelines warm ${warm?.[1]}, before ${before?.[1]}, after ${after?.[1]}, empty cache ${cacheFiles(cache)} files`)
  }
  return runs
}
// The files the driver wrote into a cache folder of a run.
function cacheFiles(dir) {
  let files = 0
  for (const name of readdirSync(dir)) {
    const path = join(dir, name)
    files += statSync(path).isDirectory() ? cacheFiles(path) : 1
  }
  return files
}

// The browser: the hook captures tick and counts createRenderPipeline and createRenderPipelineAsync of GPUDevice.prototype.
// A new browser has a new profile and its own shader cache.
async function webRun(dist, max) {
  let result
  await browser(dist, async page => {
    await ready(page)
    result = await page.evaluate(async limit => {
      const snapshots = []
      const durations = []
      for (let i = 0; i < limit; i++) {
        window.tickIndex = i
        const at = performance.now()
        await window.tick(at)
        durations.push(performance.now() - at)
        snapshots.push(window.stats.pipelines)
        if (window.logs.some(line => line.text.includes('first-draw done'))) break
        // The frame of the app alone resolves in microtasks: a turn of the event loop lets the files of Resources arrive.
        await new Promise(resolve => setTimeout(resolve, 0))
      }
      return { logs: window.logs, snapshots, durations, shapes: window.shapes }
    }, max)
  }, async page => {
    await hook(page)
    await page.addInitScript(() => {
      window.logs = []
      window.tickIndex = 0
      const write = console.log
      console.log = (...args) => { window.logs.push({ tick: window.tickIndex, text: args.map(String).join(' ') }); write.apply(console, args) }
      // FIRST_DRAW_SHAPES=1 names what each new pipeline is: its vertex stride, depth, blend and topology.
      window.shapes = []
      const sources = new WeakMap()
      const module = GPUDevice.prototype.createShaderModule
      GPUDevice.prototype.createShaderModule = function (descriptor) {
        const made = module.call(this, descriptor)
        sources.set(made, descriptor.code ?? '')
        return made
      }
      const make = GPUDevice.prototype.createRenderPipelineAsync
      GPUDevice.prototype.createRenderPipelineAsync = function (descriptor) {
        const target = descriptor.fragment?.targets?.[0]
        window.shapes.push({ tick: window.tickIndex, label: descriptor.label, stride: descriptor.vertex?.buffers?.[0]?.arrayStride ?? 0,
          depth: descriptor.depthStencil?.format ?? '', write: descriptor.depthStencil?.depthWriteEnabled ?? false,
          blend: !!target?.blend, cull: descriptor.primitive?.cullMode ?? '', topology: descriptor.primitive?.topology ?? '',
          vertex: sources.get(descriptor.vertex?.module) ?? '', fragment: sources.get(descriptor.fragment?.module) ?? '' })
        return make.call(this, descriptor)
      }
    })
  })
  return result
}

async function webRuns(built) {
  const runs = []
  for (let i = 0; i < 3; i++) {
    const result = await webRun(built.web, 400)
    const ms = rounds(result.logs.map(line => line.text).join('\n'))
    runs.push(ms)
    report('web', i + 1, ms, loadavg())
  }
  return runs
}

function check(host, runs) {
  const values = runs.map(ms => ms[1] - ms[2])
  const first = median(values)
  const spread = (Math.max(...values) - Math.min(...values)) / Math.abs(first) * 100
  console.log(`first-draw ${host}: the first enemy adds ${show(first)} to the longest frame against the second enemy (median of [${values.map(show).join(', ')}], spread ${spread.toFixed(1)}% of the median)`)
  return first <= limit ? null : `${host}: the first enemy adds ${show(first)} to the longest frame, more than ${limit} ms`
}

// AC-3: after Shader.WarmupAllShaders() the game spawns a static prefab, a skinned prefab, a transparent material
// and a shadow caster in 300 frames. No pipeline may be made. MODE 2 checks the groups of instancingFrame (the
// first picture draws the 64 equal cubes in one draw and the warm-up keeps the batch) and MODE 3 the calls from
// Awake and Start (the automatic call of the first frame still runs).
async function count(built, modes) {
  const failures = []
  if (modes.includes(1)) {
    const runs = []
    for (let i = 0; i < 3; i++) runs.push(await webRun(built[1].web, 400))
    const result = runs[0]
    const lines = result.logs
    const warm = lines.find(line => line.text.includes('first-draw warmup'))
    const end = lines.find(line => line.text.includes('first-draw count'))
    assert.ok(warm && end, 'the warm-up and its count in the log of the game:\n' + lines.map(line => line.text).join('\n'))
    const made = result.snapshots[end.tick] - result.snapshots[warm.tick]
    if (process.env.FIRST_DRAW_SHAPES) {
      for (const line of lines) console.log(`first-draw log ${line.tick}: ${line.text}`)
      for (const shape of result.shapes) console.log('first-draw shape ' + JSON.stringify({ ...shape, vertex: shape.vertex.length, fragment: shape.fragment.length }))
    }
    if (process.env.FIRST_DRAW_WGSL) {
      mkdirSync(process.env.FIRST_DRAW_WGSL, { recursive: true })
      result.shapes.forEach((shape, i) => {
        writeFileSync(join(process.env.FIRST_DRAW_WGSL, `${String(i).padStart(2, '0')}-tick${shape.tick}-${shape.label.replace(/[^a-z0-9]/gi, '_')}-v.wgsl`), shape.vertex)
        writeFileSync(join(process.env.FIRST_DRAW_WGSL, `${String(i).padStart(2, '0')}-tick${shape.tick}-${shape.label.replace(/[^a-z0-9]/gi, '_')}-f.wgsl`), shape.fragment)
      })
    }
    // Where the pipelines of the count came from: the ticks whose count grew, with the lines the game logged then.
    for (let i = warm.tick+1; i <= end.tick; i++) if (result.snapshots[i] !== result.snapshots[i-1]) {
      const said = lines.filter(line => line.tick === i).map(line => line.text).join('; ')
      console.log(`first-draw count browser tick ${i}: +${result.snapshots[i]-result.snapshots[i-1]} pipelines${said ? ' (' + said + ')' : ''}`)
    }
    console.log(`first-draw count browser: ${made} pipelines in the ${end.tick - warm.tick} frames after Shader.WarmupAllShaders() (${result.snapshots[warm.tick]} at the warm-up)`)
    if (made !== 0) failures.push(`the browser made ${made} pipelines after Shader.WarmupAllShaders()`)
    // The frame that makes the copy pipeline against its neighbours, in three new profiles.
    const frames = []
    for (const run of runs) {
      const warmTick = run.logs.find(line => line.text.includes('first-draw warmup'))?.tick
      const endTick = run.logs.find(line => line.text.includes('first-draw count'))?.tick
      if (warmTick === undefined || endTick === undefined) continue
      let at = -1
      for (let i = warmTick+1; i <= endTick; i++) if (run.snapshots[i] !== run.snapshots[i-1]) { at = i; break }
      if (at < 0) continue
      const around = [...run.durations.slice(Math.max(0, at-5), at), ...run.durations.slice(at+1, at+6)]
      const near = median(around)
      frames.push({ at, ms: run.durations[at], near, excess: run.durations[at] - near })
      console.log(`first-draw count browser frame: tick ${at} ${run.durations[at].toFixed(1)} ms, its neighbours ${near.toFixed(1)} ms, ${(run.durations[at]-near).toFixed(1)} ms longer`)
    }
    if (frames.length > 0) {
      const excess = frames.map(f => f.excess)
      const low = Math.min(...excess), high = Math.max(...excess), mid = median(excess)
      console.log(`first-draw count browser frame: the frame that makes the pipeline is ${mid.toFixed(1)} ms longer than its neighbours (median of [${excess.map(v => v.toFixed(1)).join(', ')}], spread ${(100*(high-low)/Math.abs(mid)).toFixed(1)}% of the median)`)
    }
    if (!webOnly) {
      const logged = /first-draw count (-?\d+)/.exec(linuxCount(built[1].host, 340))
      assert.ok(logged, 'the count of the game in its log')
      console.log(`first-draw count linux: ${logged[1]} pipelines after Shader.WarmupAllShaders() (renderer.info.memory.programs)`)
      if (Number(logged[1]) !== 0) failures.push(`Linux made ${logged[1]} pipelines after Shader.WarmupAllShaders()`)
    }
  }
  if (modes.includes(2)) {
    const result = await webRun(built[2].web, 200)
    const text = result.logs.map(line => line.text).join('\n')
    const draws = /first-draw instancing draws (\d+)/.exec(text)
    const made = /first-draw instancing made (\d+)/.exec(text)
    const late = /first-draw instancing count (-?\d+)/.exec(text)
    assert.ok(draws && made && late, 'the instancing logs of the browser:\n' + text)
    console.log(`first-draw instancing browser: ${draws[1]} draws in the first picture of 64 equal cubes, ${made[1]} pipelines with the warm-up, ${late[1]} after it (the late group)`)
    if (Number(draws[1]) > 8) failures.push(`the browser drew the 64 grouped cubes in ${draws[1]} draws, not one batch`)
    if (Number(made[1]) !== 1) failures.push(`the browser made ${made[1]} pipelines with the warm-up of the 64 grouped cubes, not 1`)
    if (Number(late[1]) !== 1) failures.push(`the browser made ${late[1]} pipelines in the instancing mode after the warm-up, not 1`)
    if (!webOnly) {
      const log = linuxCount(built[2].host, 90)
      const linuxDraws = /first-draw instancing draws (\d+)/.exec(log)
      const linuxMade = /first-draw instancing made (\d+)/.exec(log)
      const linuxLate = /first-draw instancing count (-?\d+)/.exec(log)
      assert.ok(linuxDraws && linuxMade && linuxLate, 'the instancing logs of the Linux player:\n' + log.slice(-2000))
      console.log(`first-draw instancing linux: ${linuxDraws[1]} draws in the first picture of 64 equal cubes, ${linuxMade[1]} pipelines with the warm-up, ${linuxLate[1]} after it (the late group)`)
      if (Number(linuxDraws[1]) > 8) failures.push(`Linux drew the 64 grouped cubes in ${linuxDraws[1]} draws, not one batch`)
      if (Number(linuxMade[1]) !== 1) failures.push(`Linux made ${linuxMade[1]} pipelines with the warm-up of the 64 grouped cubes, not 1`)
      if (Number(linuxLate[1]) !== 1) failures.push(`Linux made ${linuxLate[1]} pipelines in the instancing mode after the warm-up, not 1`)
    }
  }
  if (modes.includes(3)) {
    const result = await webRun(built[3].web, 200)
    const text = result.logs.map(line => line.text).join('\n')
    assert.match(text, /first-draw starter awake/, 'the Awake call in the log of the browser:\n' + text)
    assert.match(text, /first-draw starter start/, 'the Start call in the log of the browser:\n' + text)
    const made = /first-draw starter count (-?\d+)/.exec(text)
    assert.ok(made, 'the count of the Awake and Start mode in the log of the browser:\n' + text)
    console.log(`first-draw starter browser: ${made[1]} pipelines after the automatic call of the first frame (a hidden cube of a new material shows at frame 10)`)
    if (Number(made[1]) !== 0) failures.push(`the browser made ${made[1]} pipelines after the automatic warm-up of the first frame was skipped by a call from Awake and Start`)
    if (!webOnly) {
      const log = linuxCount(built[3].host, 60)
      const linuxMade = /first-draw starter count (-?\d+)/.exec(log)
      assert.ok(linuxMade, 'the count of the Awake and Start mode in the log of the Linux player:\n' + log.slice(-2000))
      console.log(`first-draw starter linux: ${linuxMade[1]} pipelines after the automatic call of the first frame`)
      if (Number(linuxMade[1]) !== 0) failures.push(`Linux made ${linuxMade[1]} pipelines after the automatic warm-up of the first frame was skipped by a call from Awake and Start`)
    }
  }
  // Modes 4 to 10: one late appearance each. They count pipelines, mode 8 counts calls of callbacks.
  const cases = { 4: 'a caster behind the camera', 5: '8 of 20 pooled instancing enemies', 6: 'one pooled instancing enemy',
    7: 'a pool from a prefab of Resources', 8: 'engine callbacks during the warm-up', 9: 'an inactive static batch',
    10: 'a hidden mirrored copy of a visible mesh' }
  for (const mode of modes.filter(mode => mode >= 4)) {
    const result = await webRun(built[mode].web, 200)
    const warm = result.logs.find(line => line.text.includes('first-draw warmup'))
    const end = result.logs.find(line => line.text.includes('first-draw count'))
    assert.ok(warm && end, `mode ${mode}, the log of the browser:\n` + result.logs.map(line => line.text).join('\n'))
    const web = mode === 8 ? Number(/first-draw count (-?\d+)/.exec(end.text)[1]) : result.snapshots[end.tick] - result.snapshots[warm.tick]
    const linuxLog = webOnly ? null : linuxCount(built[mode].host, 90)
    const linux = linuxLog === null ? null : Number(/first-draw count (-?\d+)/.exec(linuxLog)?.[1])
    const what = mode === 8 ? 'calls' : 'pipelines'
    console.log(`first-draw case ${mode} (${cases[mode]}): browser ${web} ${what}, linux ${linux ?? 'not run'}`)
    if (web !== 0 || (linux !== null && linux !== 0)) failures.push(`${cases[mode]}: ${web} ${what} in the browser, ${linux ?? 'not run'} on Linux`)
    // Mode 8 also: the callbacks that a game set on nodes with ThreeBlood. None before the first picture, none in the
    // explicit call, and the first picture calls them as always: the counts of the engine without a warm-up
    // (origin/main 4e82c47 on the same app: visible mesh 4, hidden mesh 0, scene 2).
    if (mode === 8) for (const [host, text] of [['browser', result.logs.map(line => line.text).join('\n')], ['linux', webOnly ? null : linuxLog]]) {
      if (text === null) continue
      const picture = /first-draw hooks early (\d+) picture (\d+) (\d+) (\d+)/.exec(text)
      const end = /first-draw hooks at the end early (\d+) pipelines (-?\d+) hidden (\d+)/.exec(text)
      assert.ok(picture && end, `the callbacks of the nodes in the log (${host}):\n` + text.slice(-2000))
      const seen = `${end[1]} calls before the first picture or in the warm-up, first picture: visible mesh ${picture[2]}, hidden mesh ${picture[3]}, scene ${picture[4]}; after the hidden mesh showed: its calls ${end[3]}, ${end[2]} new pipelines`
      console.log(`first-draw case 8 ${host}: node callbacks: ${seen}`)
      if (end[1] !== '0' || picture[2] !== '4' || picture[3] !== '0' || picture[4] !== '2' || end[3] === '0' || end[2] !== '0') failures.push(`node callbacks of the game, ${host}: ${seen}`)
    }
  }
  return failures
}

// The log of the Linux player in capture mode: the app logs its count and the player exits after the frames.
function linuxCount(host, frames) {
  const png = join(workspace, `count-${frames}.png`)
  const run = spawnSync(host, [], { encoding: 'utf8', timeout: 120000, env: { ...process.env, WAYLAND_DISPLAY: '',
    STRESS_MODE: 'capture', STRESS_FREEZE: '10', STRESS_FRAMES: String(frames), STRESS_OUT: png } })
  assert.equal(run.status, 0, 'the Linux player: ' + run.stderr.slice(-2000))
  return run.stderr
}

async function main() {
  let failures = []
  try {
    const built = {}
    if (wantLinux || wantWeb || !wantCount) Object.assign(built, build(0))
    const countModes = process.env.FIRST_DRAW_COUNT_MODES ? process.env.FIRST_DRAW_COUNT_MODES.split(',').map(Number) : [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]
    if (wantCount) for (const mode of countModes) built[mode] = build(mode)
    if (buildOnly) return
    if (wantLinux) { const failed = check('linux', linuxRuns(built)); if (failed) failures.push(failed) }
    if (wantWeb) { const failed = check('web', await webRuns(built)); if (failed) failures.push(failed) }
    if (wantCount) failures = failures.concat(await count(built, countModes))
  } finally {
    if (!process.env.FIRST_DRAW_WORKSPACE) rmSync(workspace, { recursive: true, force: true })
  }
  assert.deepEqual(failures, [], failures.join('\n'))
}
await main()
