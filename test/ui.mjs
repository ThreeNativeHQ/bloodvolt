// The game UI: UI Toolkit elements with Tailwind classes (PRD-037).
//   node test/ui.mjs [listeners|classes|compare]
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { cpSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { chromium } from 'playwright'
import { compare, golden, goldenBoxes } from './ui/compare.mjs'

process.chdir(new URL('..', import.meta.url).pathname)

// Builds a test program.
function compile(app) {
  const dir = mkdtempSync(join(tmpdir(), 'ua037-')), file = join(dir, 'app.wasm')
  try {
    execFileSync('tools/runtime/build', [`test/ui/${app}`, `${app}.root`, file], { stdio: 'inherit' })
    return new WebAssembly.Module(readFileSync(file))
  } finally { rmSync(dir, { recursive: true, force: true }) }
}
const build = app => new WebAssembly.Instance(compile(app)).exports
// The build errors of a test program after a change of its source.
function refused(app, from, to) {
  const dir = mkdtempSync(join(tmpdir(), 'ua037-')), main = join(dir, app, 'main.blood')
  try {
    cpSync(`test/ui/${app}`, join(dir, app), { recursive: true })
    const source = readFileSync(main, 'utf8')
    assert.ok(source.includes(from), from)
    writeFileSync(main, source.replace(from, to))
    const run = spawnSync('tools/runtime/build', [join(dir, app), `${app}.root`, join(dir, 'app.wasm')], { encoding: 'utf8' })
    assert.notEqual(run.status, 0, 'the build must stop')
    return run.stdout + run.stderr
  } finally { rmSync(dir, { recursive: true, force: true }) }
}
// Gives a list to a test program and reads its lines.
function answers(app, bytes) {
  const at = Number(app.blood_alloc(bytes.length, 1))
  new Uint8Array(app.memory.buffer).set(bytes, at)
  app.run(at, bytes.length)
  return text(app).trimEnd().split('\n').map(line => line.trimEnd())
}
const text = app => Buffer.from(app.memory.buffer, Number(app.text()), Number(app.length())).toString()

const tests = {
  listeners() {
    const app = build('listeners')
    app.run()
    assert.deepEqual(text(app).split('|'), [
      'start A;free;sound;start B;', 'start B;', 'sound;start B;', 'sound;', 'options C;CC C;', '',
      'start D;lambda D;', '0.0 to 0.5 D;half 0.25 D;on D;', 'lambda D;', '',
    ])
    // A listener runs later: a local of its method is gone by then.
    assert.match(refused('listeners', 'this.onPlay.AddListener({ => this.Show("options") })',
      'let slot = "one"\n    this.onPlay.AddListener({ => this.Show(slot) })'), /cannot use the local `slot`.* at app\/main\.blood:14:44/)
  },
  yoga() {
    const app = build('yoga')
    const floats = [...new Float32Array(app.memory.buffer, Number(app.run()), 20)]
    assert.deepEqual(floats.slice(0, 8), [0, 0, 800, 600, 536, 24, 240, 552])
    assert.deepEqual(floats.slice(8, 12), [7.5, 15, 85, 20])
    assert.deepEqual(floats.slice(12, 20), [0, 0, 200, 100, 0, 0, 100, 20])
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
    const lines = answers(app, bytes)
    assert.deepEqual(lines.slice(0, names.size).filter(line => line.includes(' ?')), [])
    assert.deepEqual(lines.slice(names.size), expected)
  },
  // Each element of the collected screens has the box that real Tailwind gives it in Chromium.
  tailwind() {
    const module = compile('boxes'), all = JSON.parse(readFileSync('test/golden/ui/tailwind.json', 'utf8')), wrong = []
    let count = 0
    for (const [screen, sizes] of Object.entries(all)) for (const [size, boxes] of Object.entries(sizes)) {
      const app = new WebAssembly.Instance(module).exports
      const lines = answers(app, Buffer.from(`${size.replace('x', '|')}|${readFileSync(`test/ui/screens/${screen}.uxml`, 'utf8')}`))
      const ours = new Map(lines.map(line => [line.split(' ')[0], line.split(' ').slice(1).map(Number)]))
      delete boxes[''] // the page
      assert.deepEqual([...ours.keys()].sort(), Object.keys(boxes).sort(), screen)
      for (const [path, box] of Object.entries(boxes)) {
        count += 1
        // An element that is not shown has no box in the browser.
        if (box[2] === 0 && box[3] === 0) continue
        if (box.some((v, i) => !(Math.abs(v - ours.get(path)[i]) <= 1))) wrong.push(`${screen} ${size} ${path} ours ${ours.get(path)} Tailwind ${box}`)
      }
    }
    assert.ok(count > 300, `${count} boxes`)
    assert.deepEqual(wrong, [], `${wrong.length} of ${count} boxes`)
  },
  // Each text has the width that it has in Chromium.
  text() {
    const app = build('text'), sizes = { xs: 12, sm: 14, base: 16, lg: 18, xl: 20, '2xl': 24, '3xl': 30, '4xl': 36, '5xl': 48, '6xl': 60, '7xl': 72, '8xl': 96, '9xl': 128 }
    const cases = []
    for (const [name, entry] of Object.entries(JSON.parse(readFileSync('test/golden/ui/text.json', 'utf8'))))
      for (const weight of ['regular', 'bold']) for (const [line, width] of Object.entries(entry[weight]))
        cases.push({ list: `${sizes[name.slice(5)]}|${weight}|${line}`, width })
    assert.equal(cases.length, 130)
    const ours = answers(app, Buffer.from(cases.map(c => c.list).join('\n'))).map(Number)
    const off = cases.map((c, i) => Math.abs(ours[i] - c.width)), most = Math.max(...off)
    console.log(`130 texts, at most ${most.toFixed(3)} pixels from Chromium (${cases[off.indexOf(most)].list})`)
    assert.ok(most <= 1)
  },
  // The comparison itself: it accepts the reference and rejects each damaged copy of it, in the right box.
  async compare() {
    const chrome = await chromium.launch()
    try {
      const page = await chrome.newPage(), reference = golden('pause'), boxes = goldenBoxes('pause', '1280x720')
      const [resume, restart] = ['0.0.2', '0.0.3'], [x, y, w, h] = boxes[resume], [x2, y2, w2, h2] = boxes[restart]
      const damaged = code => page.evaluate(async ([s, code]) => {
        const image = await createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob(), { colorSpaceConversion: 'none' })
        const c = new OffscreenCanvas(image.width, image.height).getContext('2d')
        c.drawImage(image, 0, 0)
        new Function('c', 'image', code)(c, image)
        const bytes = new Uint8Array(await (await c.canvas.convertToBlob()).arrayBuffer())
        return btoa(bytes.reduce((text, b) => text + String.fromCharCode(b), ''))
      }, [reference.toString('base64'), code]).then(s => Buffer.from(s, 'base64'))
      const check = async code => (await compare(page, reference, await damaged(code), boxes)).failed
      assert.deepEqual(await check(''), [], 'the same picture')
      const cases = {
        'moved by 2 pixels': [resume, 'c.drawImage(image, 2, 0)'],
        'another blue': [resume, `c.fillStyle = 'rgb(2,148,215)'; c.fillRect(${x + 8}, ${y + 8}, ${w - 16}, ${h - 16})`],
        'square corners': [resume, `c.fillStyle = 'rgb(2,132,199)'; c.fillRect(${x}, ${y}, ${w}, ${h})`],
        'no border': [restart, `c.strokeStyle = 'rgb(30,41,59)'; c.strokeRect(${x2 + 0.5}, ${y2 + 0.5}, ${w2 - 1}, ${h2 - 1})`],
        'no button': [restart, `c.fillStyle = 'rgb(15,23,42)'; c.fillRect(${x2}, ${y2}, ${w2}, ${h2})`],
      }
      for (const [name, [box, code]] of Object.entries(cases)) {
        const failed = await check(code)
        assert.ok(failed.includes(box), `${name}: ${failed}`)
        if (name !== 'moved by 2 pixels') assert.ok(!failed.includes(box === resume ? restart : resume), `${name}: only its own box`)
      }
    } finally { await chrome.close() }
  },
}
const asked = process.argv.slice(2)
for (const name of asked.length ? asked : Object.keys(tests)) {
  await tests[name]()
  console.log(`ok ${name}`)
}
