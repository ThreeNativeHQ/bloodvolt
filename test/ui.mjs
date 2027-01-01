// The game UI: UI Toolkit elements with Tailwind classes (PRD-037).
//   node test/ui.mjs [listeners]
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)

// Builds a test program and gives its exports.
function build(app) {
  const dir = mkdtempSync(join(tmpdir(), 'ua037-')), file = join(dir, 'app.wasm')
  try {
    execFileSync('tools/runtime/build', [`test/ui/${app}`, `${app}.root`, file], { stdio: 'inherit' })
    return new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
  } finally { rmSync(dir, { recursive: true, force: true }) }
}
const text = app => Buffer.from(app.memory.buffer, Number(app.text()), Number(app.length())).toString()

const tests = {
  listeners() {
    const app = build('listeners')
    app.run()
    assert.deepEqual(text(app).split('|'), [
      'start A;free;sound;start B;', 'start B;', 'sound;start B;', 'sound;',
    ])
  },
}
const asked = process.argv.slice(2)
for (const name of asked.length ? asked : Object.keys(tests)) {
  await tests[name]()
  console.log(`ok ${name}`)
}
