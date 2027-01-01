// The game UI: UI Toolkit elements with Tailwind classes (PRD-037).
//   node test/ui.mjs [listeners|classes]
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readdirSync, readFileSync, rmSync } from 'node:fs'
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
  // Each class of the collected screens has rules, and a wrong class gets the nearest correct one.
  classes() {
    const app = build('classes'), names = new Set()
    for (const file of readdirSync('test/ui/screens')) {
      const source = readFileSync(`test/ui/screens/${file}`, 'utf8')
      const pattern = file.endsWith('.uxml') ? /class="([^"]*)"/g : /(?:ClassList|AddClasses)\([^"\n]*"([^"]*)"/g
      for (const [, list] of source.matchAll(pattern)) for (const name of list.split(/\s+/)) if (name) names.add(name)
    }
    assert.ok(names.size > 200, `${names.size} classes`)
    // property.edge=value, u: unit, c: color, s: state, f: screen width, r: rank.
    const expected = [
      '-mt-4 18.1=-16.0u1c0s0f0.0r2', 'w-1/2 12.0=50.0u2c0s0f0.0r1', 'w-[420px] 12.0=420.0u1c0s0f0.0r1',
      `md:hover:bg-red-500 30.0=0.0u1c${0xef4444ff}s1f768.0r20100`, `bg-[#ff8800]/25 30.0=0.0u1c${0xff880040}s0f0.0r0`,
      'border-t-4 20.1=4.0u1c0s0f0.0r2',
      'bg-slat-500 ? bg-slate-500', 'flex-colum ? flex-col', 'hover:bg-blu-500/50 ? hover:bg-blue-500/50', 'text-whit ? text-white',
      '-p-4 ? p-4', 'columns-3 ?', 'grid ?',
    ]
    const bytes = Buffer.from([...names, ...expected.map(line => line.split(' ')[0])].join('\n'))
    const at = Number(app.blood_alloc(bytes.length, 1))
    new Uint8Array(app.memory.buffer).set(bytes, at)
    app.run(at, bytes.length)
    const lines = text(app).trimEnd().split('\n').map(line => line.trimEnd())
    assert.deepEqual(lines.slice(0, names.size).filter(line => line.includes(' ?')), [])
    assert.deepEqual(lines.slice(names.size), expected)
  },
}
const asked = process.argv.slice(2)
for (const name of asked.length ? asked : Object.keys(tests)) {
  await tests[name]()
  console.log(`ok ${name}`)
}
