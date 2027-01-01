// PRD-041: a new material does not stop the game when it first appears.
//   node test/first-draw.mjs [speed] [linux] [web] [count]
//     speed  the measurement of both hosts: three runs each, the longest frame of each round of 60 frames
//     linux  the same on Linux only (AC-1)
//     web    the same in the browser (AC-2), with a new profile of the browser for each run
//     count  the pipelines made after Shader.WarmupAllShaders() while the game spawns (AC-3)
//     build  builds the two apps and runs nothing: with FIRST_DRAW_WORKSPACE the next parts reuse them
//   No argument runs linux, web and count. The time measurements need the graphics card alone, so the command
//   holds the word speed, which gives it the exclusive lock of desk.sh.
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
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
  if (!existsSync(join(dir, 'linux/threeblood-host'))) execFileSync(join(root, 'tools/native/build'), [app, join(dir, 'linux')], { stdio: 'inherit' })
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

// Linux: the player in measure mode. The disk cache of the driver keeps compiled shaders, so it is off.
function linuxRuns(built) {
  const runs = []
  for (let i = 0; i < 3; i++) {
    const csv = join(workspace, `linux-${i}.csv`)
    const run = spawnSync(built.host, [], { encoding: 'utf8', timeout: 120000, env: { ...process.env,
      __GL_SHADER_DISK_CACHE: '0', WAYLAND_DISPLAY: '', STRESS_MODE: 'measure', STRESS_SETTLE: '1', STRESS_PROFILE: '4', STRESS_UNCAPPED: '1', STRESS_OUT: csv } })
    assert.equal(run.status, 0, 'the Linux player: ' + run.stderr.slice(-2000))
    assert.doesNotMatch(run.stderr, /validation error/i)
    const ms = rounds(run.stderr)
    runs.push(ms)
    report('linux', i + 1, ms, loadavg())
    const rows = readFileSync(csv, 'utf8').trim().split('\n').slice(1).map(row => Number(row.split(',')[0]))
    console.log(`first-draw linux run ${i + 1}: measure mode ${rows.length} frames, longest FrameTime ${show(Math.max(...rows))}, p50 ${show(median(rows))}`)
  }
  return runs
}

// The browser: the hook captures tick and counts createRenderPipeline and createRenderPipelineAsync of GPUDevice.prototype.
// A new browser has a new profile and its own shader cache.
async function webRun(dist, max) {
  let result
  await browser(dist, async page => {
    await ready(page)
    result = await page.evaluate(async limit => {
      const snapshots = []
      for (let i = 0; i < limit; i++) {
        window.tickIndex = i
        await window.tick(performance.now())
        snapshots.push(window.stats.pipelines)
        if (window.logs.some(line => line.text.includes('first-draw done'))) break
        // The frame of the app alone resolves in microtasks: a turn of the event loop lets the files of Resources arrive.
        await new Promise(resolve => setTimeout(resolve, 0))
      }
      return { logs: window.logs, snapshots, shapes: window.shapes }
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
// and a shadow caster in 300 frames. No pipeline may be made.
async function count(built) {
  const failures = []
  const result = await webRun(built.web, 400)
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
  const png = join(workspace, 'count.png')
  const run = spawnSync(built.countHost, [], { encoding: 'utf8', timeout: 120000, env: { ...process.env, WAYLAND_DISPLAY: '',
    STRESS_MODE: 'capture', STRESS_FREEZE: '10', STRESS_FRAMES: '340', STRESS_OUT: png } })
  assert.equal(run.status, 0, 'the Linux player: ' + run.stderr.slice(-2000))
  const logged = /first-draw count (-?\d+)/.exec(run.stderr)
  assert.ok(logged, 'the count of the game in its log:\n' + run.stderr.slice(-2000))
  console.log(`first-draw count linux: ${logged[1]} pipelines after Shader.WarmupAllShaders() (renderer.info.memory.programs)`)
  if (Number(logged[1]) !== 0) failures.push(`Linux made ${logged[1]} pipelines after Shader.WarmupAllShaders()`)
  return failures
}

async function main() {
  let failures = []
  try {
    const built = {}
    if (wantLinux || wantWeb || !wantCount) Object.assign(built, build(0))
    if (wantCount) {
      const counted = build(1)
      built.countWeb = counted.web
      built.countHost = counted.host
    }
    if (buildOnly) return
    if (wantLinux) { const failed = check('linux', linuxRuns(built)); if (failed) failures.push(failed) }
    if (wantWeb) { const failed = check('web', await webRuns(built)); if (failed) failures.push(failed) }
    if (wantCount) failures = failures.concat(await count({ web: built.countWeb, countHost: built.countHost }))
  } finally {
    if (!process.env.FIRST_DRAW_WORKSPACE) rmSync(workspace, { recursive: true, force: true })
  }
  assert.deepEqual(failures, [], failures.join('\n'))
}
await main()
