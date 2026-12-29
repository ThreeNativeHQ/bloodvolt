// AC-5, its own command: later branches add code of their own, so this compares only a change of the bridge with its main.
// A game that does not use the bridge. The engine of origin/main against this one: Wasm bytes and CPU frame time.
import assert from 'node:assert/strict'
import { execFileSync, spawn } from 'node:child_process'
import { cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, realpathSync, rmSync, statSync, symlinkSync } from 'node:fs'
import { once } from 'node:events'
import { cpus, loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'

if (!process.env.DISPLAY) {
  execFileSync('xvfb-run', ['-a', process.execPath, process.argv[1]], { stdio: 'inherit' })
  process.exit(0)
}
const root = mkdtempSync(join(tmpdir(), 'ua024-cost-'))
let lock
try {
  const base = join(root, 'base')
  mkdirSync(base)
  const commit = execFileSync('git', ['merge-base', 'HEAD', 'origin/main'], { encoding: 'utf8' }).trim()
  console.log('baseline', commit)
  execFileSync('sh', ['-c', `git archive ${commit} api src tools examples test/render/moving | tar -x -C "$0"`, base])
  symlinkSync(realpathSync('.tools'), join(base, '.tools'))
  // The C libraries that this checkout has already fetched and built.
  for (const cache of ['tools/box3d/.cache', 'tools/codecs/.cache']) if (existsSync(cache)) cpSync(cache, join(base, cache), { recursive: true })
  const sides = { base, bridge: resolve('.') }
  for (const app of ['examples/ring', 'test/render/moving']) {
    const bytes = {}
    for (const [side, tree] of Object.entries(sides)) {
      const out = join(root, `size-${side}-${app.replaceAll('/', '-')}`)
      mkdirSync(out)
      execFileSync(join(tree, 'tools/web/build'), [join(tree, app)], { cwd: out, stdio: 'inherit' })
      bytes[side] = statSync(join(out, 'dist/app.wasm')).size
    }
    console.log(app, 'wasm bytes', bytes, ((bytes.bridge / bytes.base - 1) * 100).toFixed(3) + '%')
    assert.ok(bytes.bridge <= bytes.base * 1.01)
  }
  for (const [side, tree] of Object.entries(sides))
    execFileSync(join(tree, 'tools/native/build'), [join(tree, 'test/render/moving'), join(root, 'speed-' + side)], { stdio: 'inherit' })
  lock = spawn('tools/gpu-lock', ['sh', '-c', 'echo ready; cat >/dev/null'])
  await once(lock.stdout, 'data')
  console.log({ load: loadavg() })
  // Instructions do not change with the load of the machine, so they are the gate. A frame is the difference of two runs.
  const count = (side, frames) => {
    const out = join(root, 'stat.txt')
    execFileSync('perf', ['stat', '-x,', '-e', 'instructions:u,cycles:u', '-o', out, join(root, `speed-${side}/threeblood-host`), join(root, `speed-${side}/app.so`)],
      { stdio: 'ignore', timeout: 120000, env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: '0', STRESS_FRAMES: String(frames), STRESS_OUT: join(root, 'p.png') } })
    const text = readFileSync(out, 'utf8')
    return ['instructions', 'cycles'].map(event => Number(text.split('\n').find(row => row.includes(event)).split(',')[0]))
  }
  const frame = { base: [], bridge: [] }, times = { base: [], bridge: [] }
  for (let round = 0; round < 5; round++) {
    for (const side of round % 2 ? ['bridge', 'base'] : ['base', 'bridge']) {
      const short = count(side, 50), long = count(side, 450)
      frame[side].push(long.map((v, i) => (v - short[i]) / 400))
      const csv = join(root, 'host.csv')
      execFileSync(join(root, `speed-${side}/threeblood-host`), [join(root, `speed-${side}/app.so`)], { stdio: 'ignore', timeout: 120000,
        env: { ...process.env, STRESS_MODE: 'measure', STRESS_SETTLE: '2', STRESS_PROFILE: '3', STRESS_OUT: csv, STRESS_UNCAPPED: '1' } })
      const ms = readFileSync(csv, 'utf8').trim().split('\n').slice(1).map(row => Number(row.split(',')[1])).sort((a, b) => a - b)
      assert.ok(ms.length >= 100, `${side}: ${ms.length} frames`)
      times[side].push(ms[Math.floor(ms.length / 2)])
    }
  }
  const median = x => [...x].sort((a, b) => a - b)[Math.floor(x.length / 2)]
  const result = Object.fromEntries(['base', 'bridge'].map(side => [side, {
    instructions: median(frame[side].map(f => f[0])), cycles: median(frame[side].map(f => f[1])), ms: median(times[side]) }]))
  console.log('each frame, median of 5 runs', result, { times, load: loadavg() })
  assert.ok(result.bridge.instructions <= result.base.instructions * 1.01, 'instructions of a frame')
  // CPU time says something only on a machine that is not full. Runs of one build differ by a few percent.
  if (loadavg()[0] < cpus().length) assert.ok(result.bridge.ms <= result.base.ms * 1.05, 'frame time')
  else console.log('frame time not judged: the load is above the number of cores')
} finally {
  lock?.stdin.end()
  rmSync(root, { recursive: true, force: true })
}
