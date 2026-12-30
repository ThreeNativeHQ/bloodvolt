// The short names that a script uses: the static members that a MonoBehaviour inherits, without "Object." in front,
// and negative float literals among integer arguments. Compared with Unity 6000.7.
//   node test/shorthand.mjs
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)

const dir = mkdtempSync(join(tmpdir(), 'ua008b-')), file = join(dir, 'shorthand.wasm')
let bytes
try {
  execFileSync('tools/runtime/build', ['test/shorthand/app', 'shorthand.root', file], { stdio: 'inherit' })
  bytes = readFileSync(file)
} finally { rmSync(dir, { recursive: true, force: true }) }
const app = new WebAssembly.Instance(new WebAssembly.Module(bytes)).exports
const at = Number(app.run())
const memory = new Float64Array(app.memory.buffer, at, 1 + new Float64Array(app.memory.buffer, at, 1)[0])
const unity = JSON.parse(readFileSync('test/golden/shorthand/values.json'))
assert.equal(memory.length - 1, unity.numbers.length, 'count of numbers')
const failures = unity.numbers.flatMap((want, i) =>
  Math.abs(memory[i + 1] - Number(want)) <= 1e-6 + 1e-5 * Math.abs(Number(want)) ? [] : [`number ${i}: ${memory[i + 1]}, Unity ${want}`])
assert.deepEqual(failures, [])
const log = Buffer.from(app.memory.buffer, Number(app.text()), Number(app.length())).toString().trimEnd().split('\n')
assert.deepEqual(log, unity.log)
console.log(`Unity matched ${unity.numbers.length} numbers and ${log.length} console lines`)
