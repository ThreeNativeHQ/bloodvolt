// One million Matrix4x4 * Matrix4x4 and Quaternion * Vector3 calls against the 32-bit math of `three` in the same Wasm:
// no allocation, and not slower. three 0.x of the pinned ThreeBlood has its 32-bit product private in
// animation/rig.blood (product32) and no 32-bit rotation, so both are copied here (the rotation from
// Vector3.applyQuaternion, at f32).
//   node test/math-speed.mjs
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join } from 'node:path'
import { countAllocations } from './math/allocations.mjs'

const self = new URL(import.meta.url).pathname
process.chdir(new URL('..', import.meta.url).pathname)
const calls = 1_000_000, rounds = 21

const bench = `namespace UnityEngine

priv struct Bench {
    left: Vec<Matrix4x4>, right: Vec<Matrix4x4>, product: Vec<Matrix4x4>
    left32: Vec<[simd<f32,4>;4]>, right32: Vec<[simd<f32,4>;4]>, product32: Vec<[simd<f32,4>;4]>
    turns: Vec<Quaternion>, points: Vec<Vector3>, turned: Vec<Vector3>
}
priv fn bench() -> std.web.Ref<Bench> { std.web.Ref.from_id<Bench>(stateRoot(31)) }

@inline(always) priv fn product32(a: [simd<f32,4>;4], b: [simd<f32,4>;4]) -> [simd<f32,4>;4] {
    let out = [std.simd.f32x4.splat(0.0f32);4]
    for i: u64 in 0..4 {
        let v = std.simd.f32x4.to_array(b[i])
        out[i] = a[0]*std.simd.f32x4.splat(v[0])+a[1]*std.simd.f32x4.splat(v[1])+a[2]*std.simd.f32x4.splat(v[2])+a[3]*std.simd.f32x4.splat(v[3])
    }
    out
}
@inline(always) priv fn rotate32(q: Quaternion, v: Vector3) -> Vector3 {
    let tx = 2.0f32 * (q.y * v.z - q.z * v.y)
    let ty = 2.0f32 * (q.z * v.x - q.x * v.z)
    let tz = 2.0f32 * (q.x * v.y - q.y * v.x)
    Vector3 { x: v.x + q.w * tx + q.y * tz - q.z * ty, y: v.y + q.w * ty + q.z * tx - q.x * tz, z: v.z + q.w * tz + q.x * ty - q.y * tx }
}
priv fn columns(m: Matrix4x4) -> [simd<f32,4>;4] {
    [std.simd.f32x4.from_array([m.m00, m.m10, m.m20, m.m30]), std.simd.f32x4.from_array([m.m01, m.m11, m.m21, m.m31]),
        std.simd.f32x4.from_array([m.m02, m.m12, m.m22, m.m32]), std.simd.f32x4.from_array([m.m03, m.m13, m.m23, m.m33])]
}

pub fn speedSetup() {
    let b = Bench { left: Vec.new(), right: Vec.new(), product: Vec.new(), left32: Vec.new(), right32: Vec.new(), product32: Vec.new(), turns: Vec.new(), points: Vec.new(), turned: Vec.new() }
    Random.InitState(7i32)
    for i: u64 in 0..256 {
        let p = Random.insideUnitSphere()
        let q = Random.rotation()
        let l = Matrix4x4.TRS(p, q, Vector3.one())
        let r = Matrix4x4.TRS(Random.insideUnitSphere(), Random.rotation(), Vector3.one())
        b.left.push(l)
        b.right.push(r)
        b.product.push(l)
        b.left32.push(columns(l))
        b.right32.push(columns(r))
        b.product32.push(columns(l))
        b.turns.push(q)
        b.points.push(p)
        b.turned.push(p)
    }
    setStateRoot(31, std.web.Ref.new(move b).id())
}

// Each loop is its own function, so that one side does not take registers from the other.
@inline(never) priv fn ourProducts(mut b: Bench, calls: u64) {
    for i: u64 in 0..calls { b.product[i % 256] = Matrix4x4.op_Multiply(b.left[i % 256], b.right[(i * 7 + i / 256) % 256]) }
}
@inline(never) priv fn threeProducts(mut b: Bench, calls: u64) {
    for i: u64 in 0..calls { b.product32[i % 256] = product32(b.left32[i % 256], b.right32[(i * 7 + i / 256) % 256]) }
}
@inline(never) priv fn ourRotations(mut b: Bench, calls: u64) {
    for i: u64 in 0..calls { b.turned[i % 256] = Quaternion.op_Multiply__Vector3(b.turns[i % 256], b.points[(i * 7 + i / 256) % 256]) }
}
@inline(never) priv fn threeRotations(mut b: Bench, calls: u64) {
    for i: u64 in 0..calls { b.turned[i % 256] = rotate32(b.turns[i % 256], b.points[(i * 7 + i / 256) % 256]) }
}
pub fn speedRun(kind: u32, calls: u64) {
    bench().edit { b =>
        if kind == 0u32 { ourProducts(mut b, calls) } else if kind == 1u32 { threeProducts(mut b, calls) } else if kind == 2u32 { ourRotations(mut b, calls) } else { threeRotations(mut b, calls) }
    }
}

// The sum of the last results, so that the work cannot be removed and both sides can be compared.
pub fn speedSum(kind: u32) -> f64 {
    bench().edit { b =>
        let sum = 0.0
        for i: u64 in 0..256 {
            if kind == 0u32 {
                let m = columns(b.product[i])
                for c: u64 in 0..4 { let v = std.simd.f32x4.to_array(m[c]); sum += (v[0] + v[1] + v[2] + v[3]).to_f64() }
            } else if kind == 1u32 {
                for c: u64 in 0..4 { let v = std.simd.f32x4.to_array(b.product32[i][c]); sum += (v[0] + v[1] + v[2] + v[3]).to_f64() }
            } else {
                sum += (b.turned[i].x + b.turned[i].y + b.turned[i].z).to_f64()
            }
        }
        sum
    }
}
`
const main = `namespace math_speed
pub fn root() {}

@export("setup")
pub fn setup() { UnityEngine.speedSetup() }
@export("run")
pub fn run(kind: u32, calls: u32) { UnityEngine.speedRun(kind, calls.to_u64()) }
@export("sum")
pub fn sum(kind: u32) -> f64 { UnityEngine.speedSum(kind) }
`

async function measure(wasm) {
  const { exports: e } = await WebAssembly.instantiate(countAllocations(readFileSync(wasm)))
  e.__wasm_call_ctors()
  const idle = e.allocations.value
  e.setup()
  assert.ok(e.allocations.value > idle, 'the counter does not count')
  for (let kind = 0; kind < 4; kind++) e.run(kind, calls)
  const before = e.allocations.value, buffer = e.memory.buffer, times = [[], [], [], []], load = loadavg()[0]
  // The kinds take turns, so that other work on the machine hits each of them the same.
  for (let round = 0; round < rounds; round++) for (let kind = 0; kind < 4; kind++) {
    const start = performance.now()
    e.run(kind, calls)
    times[kind].push(performance.now() - start)
  }
  assert.equal(e.allocations.value, before, 'the calls allocate')
  assert.equal(e.memory.buffer, buffer, 'the memory grew')
  const ms = times.map(t => t.sort((a, b) => a - b)[t.length >> 1])
  console.log(`load ${load.toFixed(2)} -> ${loadavg()[0].toFixed(2)}, median of ${rounds} runs of ${calls} calls, 0 allocations`)
  console.log(`Matrix4x4 * Matrix4x4: ${ms[0].toFixed(2)} ms, three at f32 ${ms[1].toFixed(2)} ms, ratio ${(ms[0] / ms[1]).toFixed(3)}`)
  console.log(`Quaternion * Vector3:  ${ms[2].toFixed(2)} ms, three at f32 ${ms[3].toFixed(2)} ms, ratio ${(ms[2] / ms[3]).toFixed(3)}`)
  assert.equal(e.sum(0), e.sum(1), 'the two matrix products differ')
  assert.ok(Math.abs(e.sum(2) - e.sum(3)) < 1e-2, 'the two rotations differ')
  // 5% is the noise between equal code on this machine.
  assert.ok(ms[0] <= ms[1] * 1.05, 'Matrix4x4 * Matrix4x4 is slower')
  assert.ok(ms[2] <= ms[3] * 1.05, 'Quaternion * Vector3 is slower')
}

if (process.argv[2] === '--measure') await measure(process.argv[3])
else {
  const work = mkdtempSync(join(tmpdir(), 'unity-speed-'))
  try {
    const app = join(work, 'app')
    cpSync('test/math/package.blood', join(app, 'package.blood'))
    writeFileSync(join(app, 'package.blood'), readFileSync('test/math/package.blood', 'utf8').replaceAll('math_test', 'math_speed').replace('["run"]', '["setup", "run", "sum"]'))
    writeFileSync(join(app, 'main.blood'), main)
    writeFileSync(join(app, 'bench.blood'), bench)
    execFileSync('tools/runtime/build', [app, 'math_speed.root', join(work, 'speed.wasm')], { stdio: 'inherit' })
    // The lock is for the run only, not for the build.
    execFileSync('flock', ['/tmp/threeblood-gpu.lock', process.execPath, self, '--measure', join(work, 'speed.wasm')], { stdio: 'inherit' })
  } finally { rmSync(work, { recursive: true, force: true }) }
}
