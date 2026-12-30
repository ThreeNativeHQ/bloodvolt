// The constructor forms of textures with a graphics format, creation flags or createUninitialized, and the forms of
// RenderTargetSetup and Sprite.GetPhysicsOutline. Compared with Unity 6000.7.
//   node test/texture-forms.mjs
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)

const dir = mkdtempSync(join(tmpdir(), 'ua008b-')), file = join(dir, 'forms.wasm')
let bytes
try {
  execFileSync('tools/runtime/build', ['test/texture-forms/app', 'textureforms.root', file], { stdio: 'inherit' })
  bytes = readFileSync(file)
} finally { rmSync(dir, { recursive: true, force: true }) }
const app = new WebAssembly.Instance(new WebAssembly.Module(bytes)).exports
const at = Number(app.run())
const memory = new Float64Array(app.memory.buffer, at, 1 + new Float64Array(app.memory.buffer, at, 1)[0])
const unity = JSON.parse(readFileSync('test/golden/texture-forms/values.json'))
const failures = unity.numbers.flatMap((want, i) =>
  Math.abs(memory[i + 1] - Number(want)) <= 1e-5 ? [] : [`number ${i}: ${memory[i + 1]}, Unity ${want}`])
assert.deepEqual(failures.slice(0, 12), [])
assert.equal(memory.length - 1, unity.numbers.length, 'count of numbers')
console.log(`Unity matched ${unity.numbers.length} numbers`)
