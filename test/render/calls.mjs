// Compares the values of one exported case with what Unity wrote in test/golden/render/<name>/values.json.
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

function same(got, expected, at) {
  if (typeof expected === 'number') assert.ok(Math.abs(got - expected) <= 1e-6 + 1e-5 * Math.abs(expected), at + ' got ' + got + ' expected ' + expected)
  else if (Array.isArray(expected)) {
    assert.equal(got?.length, expected.length, at + ' length, got ' + JSON.stringify(got))
    expected.forEach((v, i) => same(got[i], v, at + ' ' + i))
  } else assert.equal(got, expected, at)
}
const dir = mkdtempSync(join(tmpdir(), 'ua006c-calls-'))
try {
  const file = join(dir, 'calls.wasm')
  execFileSync('tools/runtime/build', ['test/render/calls', 'callcase.root', file], { stdio: 'inherit' })
  const module = new WebAssembly.Module(readFileSync(file))
  // export name -> golden folder. A case checks the keys that it writes.
  const cases = { quality: 'quality', ranges: 'quality', submits: 'draw', misc: 'draw' }
  for (const [name, golden] of Object.entries(cases)) {
    // Each case starts with new state, as its Unity case starts with the default project.
    const e = new WebAssembly.Instance(module).exports
    const at = Number(e[name]())
    const size = new DataView(e.memory.buffer).getUint32(at, true)
    const actual = JSON.parse(new TextDecoder().decode(new Uint8Array(e.memory.buffer, at + 4, size)))
    const expected = JSON.parse(readFileSync('test/golden/render/' + golden + '/values.json'))
    for (const [key, value] of Object.entries(actual)) same(value, expected[key], name + ' ' + key)
  }
} finally { rmSync(dir, { recursive: true, force: true }) }
