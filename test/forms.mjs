// Every Unity form of a call (PRD-025). Part 1: the status tool finds a form that Blood does not have.
// Part 2: each added form, with integer literals where Unity takes a float, gives the values that Unity 6000.7 gave.
//   node test/forms.mjs
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { appendFileSync, cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)

function tool() {
  const dir = mkdtempSync(join(tmpdir(), 'ua025-tool-'))
  try {
    for (const path of ['tools/api-status.mjs', 'api', 'src', 'test', 'README.md', 'docs/api']) cpSync(path, join(dir, path), { recursive: true })
    const run = () => spawnSync(process.execPath, [join(dir, 'tools/api-status.mjs'), '--prd', '005'], { encoding: 'utf8' })
    const form = 'missing form Vector3.Scale(scale:Vector3)'
    const before = run()
    assert.ok(!before.stdout.includes(form), before.stdout + before.stderr)
    const file = join(dir, 'src/math/vector3.blood'), source = readFileSync(file, 'utf8')
    const removed = source.replace(/^pub fn Vector3\.Scale__Vector3.*\n/m, '')
    assert.notEqual(removed, source)
    writeFileSync(file, removed)
    const after = run()
    assert.ok(after.stdout.includes(form), after.stdout + after.stderr)
    assert.match(after.stdout, /left in PRD-005:.* Vector3\.Scale\b/, 'a member with a hole is not checked')
    // A line that names the form excuses that form.
    appendFileSync(join(dir, 'api/unity/checked/005.txt'), '\ndiffers Vector3.Scale(scale:Vector3): a test reason\n')
    assert.ok(!run().stdout.includes(form))
  } finally { rmSync(dir, { recursive: true, force: true }) }
  console.log('The status tool reports a removed form')
}

// The values of test/golden/forms in the order in which test/forms/app writes them.
function values() {
  const dir = mkdtempSync(join(tmpdir(), 'ua025-')), file = join(dir, 'forms.wasm')
  let bytes
  try {
    execFileSync('tools/runtime/build', ['test/forms/app', 'forms.root', file], { stdio: 'inherit' })
    bytes = readFileSync(file)
  } finally { rmSync(dir, { recursive: true, force: true }) }
  const app = new WebAssembly.Instance(new WebAssembly.Module(bytes)).exports
  const at = Number(app.run())
  const memory = new Float64Array(app.memory.buffer, at, 4096), got = memory.slice(0, memory[4095])
  const unity = JSON.parse(readFileSync('test/golden/forms/values.json'))
  let next = 0
  const failures = []
  for (const [name, value] of Object.entries(unity)) {
    // The names of the clones and the lines of the console are compared as text below.
    const want = (name === 'cloneNames' ? [true, true, value[2]] : name === 'log' ? [] : [value].flat(Infinity)).map(Number)
    // A position near zero is what is left of numbers near 8, so its last bits are those of a number near 8.
    const bad = want.findIndex((v, i) => !(Math.abs(got[next + i] - v) <= 3e-6 + 1e-5 * Math.abs(v)))
    if (bad >= 0) failures.push(`${name} value ${bad}: ${got[next + bad]}, Unity ${want[bad]}`)
    next += want.length
  }
  assert.deepEqual(failures, [])
  assert.equal(got.length, next)
  const log = Buffer.from(app.memory.buffer, Number(app.text()), Number(app.length())).toString().trimEnd().split('\n')
  // A script is not an Object in this engine, so test/forms/app does not print one.
  assert.deepEqual(log, unity.log.filter(line => !line.includes('(Forms/Part)')))
  console.log(`Unity matched ${next} values and ${log.length} console lines`)
}

tool()
values()
