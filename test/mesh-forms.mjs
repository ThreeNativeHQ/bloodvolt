// The call forms of meshes, lines and trails with a level of detail, a short index array or a view of an array, and
// the three Optimize members. Compared with Unity 6000.7.
//   node test/mesh-forms.mjs
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)

const dir = mkdtempSync(join(tmpdir(), 'ua008b-')), file = join(dir, 'forms.wasm')
let bytes
try {
  execFileSync('tools/runtime/build', ['test/mesh-forms/app', 'meshforms.root', file], { stdio: 'inherit' })
  bytes = readFileSync(file)
} finally { rmSync(dir, { recursive: true, force: true }) }
const app = new WebAssembly.Instance(new WebAssembly.Module(bytes)).exports
const read = at => {
  const length = new Float64Array(app.memory.buffer, Number(at), 1)[0]
  return Array.from(new Float64Array(app.memory.buffer, Number(at) + 8, length))
}
const unity = JSON.parse(readFileSync('test/golden/mesh-forms/values.json'))
const numbers = read(app.run()), want = unity.numbers.map(Number)
const first = want.findIndex((w, i) => !(Math.abs(numbers[i] - w) <= 1e-5))
assert.equal(first, -1, `number ${first}\n ours  ${numbers.slice(first - 12, first + 20)}\n Unity ${want.slice(first - 12, first + 20)}`)
assert.equal(numbers.length, want.length, 'count of numbers')

// Unity puts the count of numbers before each console message, to tell which call logged it.
const log = Buffer.from(app.memory.buffer, Number(app.text()), Number(app.length())).toString().trimEnd().split('\n')
assert.deepEqual(log, unity.log.map(line => line.slice(line.indexOf(' ') + 1)).filter(line => !line.startsWith('GetIndices: destination buffer')))

// Another order than Unity can be right. The vertex count and the triangles must be the same, and the order must
// cost at most a tenth more transforms than the order of Unity in a cache of 16 vertices.
function report(values) {
  let at = 0
  const next = () => Number(values[at++])
  const result = { vertices: next(), triangles: [], misses: [] }
  for (let s = 0; s < 2; s++) {
    const count = next()
    result.triangles.push(Array.from({ length: count }, next))
    result.misses.push(next())
  }
  result.ordered = next()
  return result
}
for (const kind of [0, 1, 2]) {
  const ours = report(read(app.optimize(BigInt(kind)))), theirs = report(unity[`optimize${kind}`])
  console.log(`optimize${kind}: vertices ${ours.vertices} (Unity ${theirs.vertices}), transforms ${ours.misses} (Unity ${theirs.misses}), ordered ${ours.ordered} (Unity ${theirs.ordered})`)
  assert.equal(ours.vertices, theirs.vertices)
  assert.deepEqual(ours.triangles, theirs.triangles)
  for (let s = 0; s < 2; s++) assert.ok(ours.misses[s] <= theirs.misses[s] * 1.1, `submesh ${s} of optimize${kind}`)
}
console.log(`Unity matched ${want.length} numbers`)
