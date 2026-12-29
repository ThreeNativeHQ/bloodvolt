// The math types compared with Unity 6000.7. Each case of test/golden/math/ has the inputs and results that Unity
// wrote (test/math/unity/), and this test replays them in Wasm. Floats may differ by 1e-5 relative plus 1e-6.
//   node test/math.mjs [name filter]
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { dispatch } from './math/gen.mjs'
import specs, { sequences } from './math/spec.mjs'

process.chdir(new URL('..', import.meta.url).pathname)
const golden = JSON.parse(readFileSync('test/golden/math/values.json', 'utf8'))
const number = v => typeof v === 'string' ? Number(v) : v === true ? 1 : v === false ? 0 : v
const same = (a, b, absolute = 1e-6) => Object.is(a, b) || a === b || (Number.isNaN(a) && Number.isNaN(b)) || Math.abs(a - b) <= absolute + 1e-5 * Math.abs(b)
// Two cases where the float rounding of Unity is not reproduced, both recorded in the PRD:
// a curve value near zero, where the rounding of the wrapped time and of the weighted solver is as large as the key values,
// and PerceptualBlend in gamma space, which Unity rounds to bytes, so a value near a byte boundary can take the next byte.
const absolute = (id, input) =>
  id === 'AnimationCurve.Evaluate' ? 5e-6 * Math.max(1, ...Array.from({ length: input[2] }, (_, k) => Math.abs(input[4 + 7 * k]))) :
  id === 'Gradient.Evaluate' && input[0] === 2 && input[1] !== 1 ? 1 / 255 + 1e-6 : 1e-6
const filter = process.argv[2] ? new RegExp(process.argv[2]) : null

const work = mkdtempSync(join(tmpdir(), 'unity-math-'))
try {
  const app = join(work, 'app')
  cpSync('test/math', app, { recursive: true, filter: f => !f.includes('unity') })
  writeFileSync(join(app, 'calls.blood'), dispatch())
  execFileSync('tools/runtime/build', [app, 'math_test.root', join(work, 'math.wasm')], { stdio: 'inherit' })
  const { instance: { exports: e } } = await WebAssembly.instantiate(readFileSync(join(work, 'math.wasm')))
  e.__wasm_call_ctors()
  const size = 1 << 16, inAt = e.blood_alloc(size * 8, 16), outAt = e.blood_alloc(size * 8, 16)
  const failures = []
  let cases = 0, checked = 0
  const entries = [...specs.map(([id], n) => [id, `${id}#${n}`]), ...sequences.map(([id]) => [id, id])]
  entries.forEach(([id, key], n) => {
    if (filter && !filter.test(id)) return
    assert.ok(golden[key], `no golden values for ${key}: run tools/oracle/run test/math/unity test/golden/math`)
    let bad = 0, first = ''
    golden[key].forEach(([input, expected], k) => {
      cases++
      new Float64Array(e.memory.buffer, inAt, input.length).set(input.map(number))
      let got
      try {
        const count = e.run(n, inAt, input.length, outAt, size)
        got = Array.from(new Float64Array(e.memory.buffer, outAt, count))
      } catch (error) {
        failures.push(`${key} case ${k}: ${error.message}. A trap ends the instance. in=${JSON.stringify(input)}`)
        throw Error(failures.join('\n'))
      }
      const want = expected.map(number)
      checked += want.length
      const floor = absolute(id, input)
      if (got.length === want.length && want.every((v, i) => same(got[i], v, floor))) return
      if (process.env.ALL_CASES) console.log(`${key} case ${k}`)
      if (!bad++) {
        const i = want.findIndex((v, i) => !same(got[i], v, floor))
        first = `case ${k} result ${i}: Unity ${want[i]}, got ${got[i]} (${got.length}/${want.length} results) in=${JSON.stringify(input).slice(0, 200)}`
      }
    })
    if (bad) failures.push(`${id} (${bad}/${golden[key].length}): ${first}`)
  })
  console.log(failures.join('\n'))
  assert.equal(failures.length, 0, `${failures.length} functions differ from Unity`)
  console.log(`${cases} cases, ${checked} values equal to Unity`)
} finally { rmSync(work, { recursive: true, force: true }) }
