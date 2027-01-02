// The game UI: UI Toolkit elements with Tailwind classes (PRD-037).
//   node test/ui.mjs [name of a test]
//   UI_SHEETS=<folder> node test/ui.mjs pictures   keeps one sheet for each picture: reference, ours, difference
import assert from 'node:assert/strict'
import { execFileSync, spawn, spawnSync } from 'node:child_process'
import { once } from 'node:events'
import { cpSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { chromium } from 'playwright'
import { browser } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'
import { compare, golden, goldenBoxes, ink } from './ui/compare.mjs'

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
      'start D;lambda D;', '0.0 to 0.5 D;half 0.25 D;on D;', 'lambda D;', '', 'start F;', 'start E;',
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
    // With stdio, the order of the link decides if a web build gets the files of the C library, which it cannot link.
    const objects = 'tools/yoga/.cache/wasm'
    for (const file of readdirSync(objects)) if (file.endsWith('.o')) assert.doesNotMatch(readFileSync(join(objects, file), 'latin1'), /printf|stderr/, file)
  },
  // Each class of the collected screens has rules, and a wrong class gets the nearest correct one.
  classes() {
    const app = build('classes'), names = new Set()
    for (const file of [...readdirSync('test/ui/screens').map(name => `screens/${name}`), 'effects/effects.uxml']) {
      const source = readFileSync(`test/ui/${file}`, 'utf8')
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
      '-p-4 ? p-4', 'columns-3 ?', 'grid-cols-3 58.0=3.0u1c0s0f0.0r0 0.0=2.0u1c0s0f0.0r0 5.0=1.0u1c0s0f0.0r0', 'grid-rows-2 ? grid-cols-2',
    ]
    const bytes = Buffer.from([...names, ...expected.map(line => line.split(' ')[0])].join('\n'))
    const lines = answers(app, bytes)
    assert.deepEqual(lines.slice(0, names.size).filter(line => line.includes(' ?')), [])
    assert.deepEqual(lines.slice(names.size), expected)
  },
  // Each element of the collected screens has the box that real Tailwind gives it in Chromium.
  tailwind() {
    const module = compile('boxes'), all = Object.assign({}, ...['tailwind', 'grid', 'effects'].map(name => JSON.parse(readFileSync(`test/golden/ui/${name}.json`, 'utf8')))), wrong = []
    let count = 0
    for (const [screen, sizes] of Object.entries(all)) for (const [size, boxes] of Object.entries(sizes)) {
      const app = new WebAssembly.Instance(module).exports
      const lines = answers(app, Buffer.from(`${size.replace('x', '|')}|${readFileSync(`test/ui/${screen === 'grid' || screen === 'effects' ? screen : 'screens'}/${screen}.uxml`, 'utf8')}`))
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
  // A page on a phone draws each pixel of its screen, and a click stays where the finger is.
  async dense() {
    const dir = mkdtempSync(join(tmpdir(), 'ua037-dense-')), lines = []
    try {
      execFileSync(resolve('tools/web/build'), [resolve('test/ui/dense')], { cwd: dir, stdio: 'inherit' })
      await browser(join(dir, 'dist'), async page => {
        await ready(page)
        const frames = async n => { for (let i = 0; i < n; i++) { await page.evaluate(() => window.tick(window.now = (window.now ?? 0) + 16)); await page.waitForTimeout(20) } }
        await frames(14)
        await page.mouse.click(100, 200)
        await frames(3)
        const canvas = () => page.evaluate(() => { const c = document.querySelector('canvas'), r = c.getBoundingClientRect(); return [c.width, c.height, r.left, r.top, r.width, r.height] })
        assert.deepEqual(await canvas(), [1170, 2532, 0, 0, 390, 844])
        // The phone turns.
        await page.sizeTo(844, 390)
        // A software driver needs more than a few frames until the page has its new size.
        for (let i = 0; i < 100 && (await canvas())[0] !== 2532; i++) await frames(1)
        await frames(4)
        assert.deepEqual(await canvas(), [2532, 1170, 0, 0, 844, 390])
      }, async page => {
        page.on('console', m => lines.push(m.text()))
        const cdp = await page.context().newCDPSession(page)
        page.sizeTo = (width, height) => cdp.send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 3, mobile: false })
        await page.sizeTo(390, 844)
        await hook(page)
      })
      // Without WebGPU the message is above the canvas.
      await browser(join(dir, 'dist'), async page => {
        await page.waitForFunction(() => document.querySelector('p').textContent)
        assert.equal(await page.evaluate(() => { const r = document.querySelector('p').getBoundingClientRect(); return document.elementFromPoint(r.left + 2, r.top + 2).tagName }), 'P')
        await page.screenshot({ path: process.env.UI_ERROR ?? join(dir, 'error.png') })
      }, page => page.addInitScript(() => Object.defineProperty(Navigator.prototype, 'gpu', { get: () => undefined })))
      // Unity counts the pixels from the bottom: 2532 - 1 - 200 * 3.
      assert.deepEqual(lines.filter(line => line.startsWith('screen')).map(line => line.replace(/\.0\b/g, '')),
        ['screen 1170 2532 panel 390 844 pointer 0 0', 'screen 1170 2532 panel 390 844 pointer 300 1931'])
    } finally { rmSync(dir, { recursive: true }) }
  },
  // A screen that does not change builds nothing and uploads nothing. One that changes does both.
  async still() {
    const dir = mkdtempSync(join(tmpdir(), 'ua037-still-')), lines = []
    try {
      execFileSync(resolve('tools/web/build'), [resolve('test/ui/dense')], { cwd: dir, stdio: 'inherit' })
      await browser(join(dir, 'dist'), async page => {
        await ready(page)
        const frames = async n => { for (let i = 0; i < n; i++) { await page.evaluate(() => window.tick(window.now = (window.now ?? 0) + 16)); await page.waitForTimeout(20) } }
        const key = async k => { await page.keyboard.press(k); await frames(2) }
        const bytes = () => page.evaluate(() => window.stats.uploadBytes)
        await frames(20)
        await key('b')
        const before = await bytes()
        await frames(60)
        const after = await bytes()
        await key('b')
        await key('t')
        const changed = await bytes()
        await key('b')
        const builds = lines.filter(l => l.startsWith('builds')).map(l => Number(l.slice(7)))
        console.log(`60 still frames: ${after - before} bytes, ${builds[1] - builds[0]} builds. One changed text: ${changed - after} bytes, ${builds[2] - builds[1]} builds`)
        assert.equal(after - before, 0)
        assert.equal(builds[1] - builds[0], 0)
        // Only the new letters go to the graphics card. The whole atlas is 4 MB.
        assert.ok(changed > after && changed - after < 20000 && builds[2] - builds[1] === 1)
        // A page that has the new text from its first frame sends the whole atlas. Its picture is the same.
        const part = await page.locator('canvas').screenshot()
        await page.reload()
        await ready(page)
        await page.keyboard.press('t')
        await frames(4)
        assert.ok(await bytes() > 4e6 && part.equals(await page.locator('canvas').screenshot()))
      }, async page => { page.on('console', m => lines.push(m.text())); await hook(page) })
    } finally { rmSync(dir, { recursive: true }) }
  },
  // Changes, one after the other, draw only the changed elements. The picture is the same as with all of them at once.
  async changes() {
    const dir = mkdtempSync(join(tmpdir(), 'ua037-changes-')), shots = [], wrong = [], moved = []
    try {
      execFileSync(resolve('tools/web/build'), [resolve('test/ui/changes')], { cwd: dir, stdio: 'inherit' })
      await browser(join(dir, 'dist'), async page => {
        const open = async start => { await page.evaluate(n => sessionStorage.scene = n, start / 1000); await page.reload(); await ready(page) }
        const frame = async time => { await page.evaluate(time => window.tick(time), time); await page.waitForTimeout(10) }
        const shot = async () => shots.push(await page.locator('canvas').screenshot())
        await open(0)
        // Step n is in frame 4 * n + 4, and frame 0 waits for the files.
        for (let k = 0; k < 114; k++) { await frame(k * 16); if (k >= 6 && k % 4 === 2 && shots.length < 26) await shot() }
        for (let n = 1; n <= 26; n++) { await open(n * 100000); for (let k = 0; k < 6; k++) await frame(n * 100000 + k * 16); await shot() }
        // The pixels that differ by more than one level. One level is rounding: a glyph can have another place in the
        // atlas, and the software driver of CI then rounds an edge pixel the other way.
        const far = (a, b) => page.evaluate(async pictures => {
          const [x, y] = await Promise.all(pictures.map(async data => {
            const image = await createImageBitmap(await (await fetch('data:image/png;base64,' + data)).blob(), { colorSpaceConversion: 'none' })
            const ctx = new OffscreenCanvas(image.width, image.height).getContext('2d')
            ctx.drawImage(image, 0, 0)
            return ctx.getImageData(0, 0, image.width, image.height).data
          }))
          return x.length === y.length ? x.reduce((n, v, i) => n + (Math.abs(v - y[i]) > 1), 0) : Infinity
        }, [a.toString('base64'), b.toString('base64')])
        for (let n = 0; n < 26; n++) {
          if (await far(shots[n], shots[26 + n])) wrong.push(n)
          if (n && await far(shots[n], shots[n - 1])) moved.push(n)
        }
      }, async page => {
        await hook(page)
        await startAt(page)
      })
      if (process.env.UI_SHEETS) for (const n of wrong) for (const i of [0, 21]) writeFileSync(join(process.env.UI_SHEETS, `changes-${n}-${i ? 'once' : 'steps'}.png`), shots[i + n])
      assert.equal(moved.length, 25, 'a step changed nothing')
      assert.deepEqual(wrong, [], 'steps with another picture')
    } finally { rmSync(dir, { recursive: true }) }
  },
  // examples/ui: the keyboard goes from the menu to the HUD and to the end in the browser, and Linux draws each screen.
  async example() {
    const dir = mkdtempSync(join(tmpdir(), 'ua037-example-')), sheets = resolve(process.env.UI_SHEETS ?? dir), shots = {}
    try {
      execFileSync(resolve('tools/web/build'), [resolve('examples/ui')], { cwd: dir, stdio: 'inherit' })
      await browser(join(dir, 'dist'), async page => {
        await ready(page)
        let time = 0
        const frames = async (n, step = 16) => { for (let i = 0; i < n; i++) { await page.evaluate(time => window.tick(time), time += step); await page.waitForTimeout(15) } }
        const shot = async name => { shots[name] = await page.locator('canvas').screenshot(); writeFileSync(join(sheets, `example-${name}-browser.png`), shots[name]) }
        await frames(20)
        await shot('menu')
        await page.keyboard.press('Enter')
        await frames(40, 100)
        await shot('hud')
        await frames(70, 100)
        await shot('over')
      }, async page => { await page.setViewportSize({ width: 1280, height: 720 }); await hook(page) })
      assert.ok(!shots.menu.equals(shots.hud) && !shots.hud.equals(shots.over) && !shots.menu.equals(shots.over))
      for (const name of ['menu', 'hud', 'over']) {
        const app = join(dir, name)
        mkdirSync(app)
        cpSync('examples/ui', app, { recursive: true })
        for (const [file, value] of [['project.json', '{ "scaffold": 1 }\n'], ['AGENTS.md', ''], ['CLAUDE.md', '']]) writeFileSync(join(app, file), value)
        const script = join(app, 'scripts/screens.blood'), source = readFileSync(script, 'utf8'), start = '{ this.Show("menu") }'
        assert.ok(source.includes(start))
        writeFileSync(script, source.replace(start, `{ this.Show("${name}") }`))
        execFileSync('tools/native/build', [app, join(dir, 'linux-' + name)], { stdio: 'inherit' })
        const png = join(sheets, `example-${name}-linux.png`)
        const run = spawnSync('tools/gpu-lock', ['-s', join(dir, `linux-${name}/threeblood-host`)], { encoding: 'utf8', timeout: 300000,
          env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: '1', STRESS_FRAMES: '12', STRESS_OUT: png } })
        assert.equal(run.status, 0, run.stderr)
        assert.ok(readFileSync(png).length > 20000)
      }
    } finally { rmSync(dir, { recursive: true }) }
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
  // Each collected screen in the browser and on Linux has the pixels of the real API (PRD-037, AC-7). Chromium with Tailwind
  // decides shapes, shadows, gradients and text over opaque colors. UI Toolkit in the Unity Editor decides translucent ones.
  async pictures() {
    const dir = mkdtempSync(join(tmpdir(), 'ua037-pictures-')), app = join(dir, 'pictures'), sheets = resolve(process.env.UI_SHEETS ?? join(dir, 'sheets'))
    const names = readdirSync('test/ui/screens').filter(f => f.endsWith('.uxml')).map(f => f.slice(0, -5)).sort(), failed = [], looks = [0, 1, 2, 3]
    const numbers = [...names.flatMap((_, i) => looks.map(look => look * 100 + i)), 111, 211, 311, 411, 12, 13], taken = { browser: {}, linux: {} }
    try {
      mkdirSync(sheets, { recursive: true })
      cpSync('test/ui/pictures', app, { recursive: true })
      // A build outside of this repository needs the files that `engine init` writes.
      for (const [file, value] of [['project.json', '{ "scaffold": 1 }\n'], ['AGENTS.md', ''], ['CLAUDE.md', '']]) writeFileSync(join(app, file), value)
      cpSync('test/ui/screens3x', join(app, 'assets/Resources'), { recursive: true })
      for (const name of names) cpSync(`test/ui/screens/${name}.uxml`, join(app, `assets/Resources/${name}.uxml`))
      cpSync('test/ui/effects/effects.uxml', join(app, 'assets/Resources/effects.uxml'))
      execFileSync(resolve('tools/web/build'), [app], { cwd: dir, stdio: 'inherit' })
      execFileSync('tools/native/build', [app, join(dir, 'linux')], { stdio: 'inherit' })
      const lock = spawn('tools/gpu-lock', ['-s', 'sh', '-c', 'echo ready; cat >/dev/null'])
      try {
        await once(lock.stdout, 'data')
        for (const n of numbers) {
          const png = join(dir, `${n}.png`)
          const run = spawnSync(join(dir, 'linux/threeblood-host'), [], { encoding: 'utf8', timeout: 60000,
            env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(n), STRESS_FRAMES: '12', STRESS_OUT: png } })
          assert.equal(run.status, 0, run.stderr)
          taken.linux[n] = readFileSync(png)
        }
        await browser(join(dir, 'dist'), async page => {
          for (const n of numbers) {
            await page.evaluate(n => sessionStorage.scene = n, n)
            await page.reload()
            await ready(page)
            for (let k = 0; k < 12; k++) { await page.evaluate(time => window.tick(time), n * 1000 + k * 16); await page.waitForTimeout(20) }
            taken.browser[n] = await page.locator('canvas').screenshot()
          }
          const inks = JSON.parse(readFileSync('test/golden/ui/ink.json', 'utf8')), file = name => readFileSync(`test/golden/ui/${name}.png`)
          for (const [where, ours] of Object.entries(taken)) for (const [i, name] of names.entries()) {
            const boxes = goldenBoxes(name, '1280x720')
            for (const [look, reference] of [[1, golden(name)], [3, file(name + '-unity')], [0, file(name + '-text')]]) {
              const result = await compare(page, reference, ours[look * 100 + i], boxes, look === 1), kind = ['screen', 'opaque', '', 'translucent'][look]
              writeFileSync(join(sheets, `${name}-${kind}-${where}.png`), result.sheet)
              // The real screen is for a person: its references mix colors in another way.
              if (look) for (const path of result.failed) failed.push(`${where} ${name} ${kind} box ${path || 'root'}: ${(result.boxes[path].near * 100).toFixed(2)}%, ${result.boxes[path].wrong} wrong`)
            }
            await letters(where, name, golden(name), file(name + '-ink'), ours[100 + i], ours[200 + i], boxes, inks[name])
          }
          // Each size of text on a screen with 3 pixels for each point and with 1 (AC-3). A soft text has the same ink with fewer
          // full pixels, which counts at 3: at 1 the small sizes are soft in Chromium too.
          for (const [name, first] of [['letters', 111], ['letters-1x', 311]]) {
            const sizes = JSON.parse(readFileSync(`test/golden/ui/${name}.json`, 'utf8'))
            for (const [where, ours] of Object.entries(taken)) await letters(where, name, golden(name), file(name + '-ink'), ours[first], ours[first + 100], sizes.boxes, sizes.ink)
          }
          // The classes of shadows, filters and texts (PRD-038), against Chromium.
          const parts = JSON.parse(readFileSync('test/golden/ui/effects.json', 'utf8')).effects['1280x720']
          for (const [where, ours] of Object.entries(taken)) {
            const result = await compare(page, golden('effects'), ours[12], parts, true)
            writeFileSync(join(sheets, `effects-${where}.png`), result.sheet)
            for (const [path, box] of Object.entries(result.boxes)) if (box.near < 0.95) failed.push(`${where} effects box ${path || 'root'}: ${(box.near * 100).toFixed(2)}%, ${box.wrong} wrong`)
          }
          // A text that is longer than its box with overflow-hidden stays inside it, as in Chromium: nothing is right of the box.
          const { boxes: clip } = JSON.parse(readFileSync('test/golden/ui/clip.json', 'utf8'))
          for (const [where, ours] of Object.entries(taken)) {
            const result = await compare(page, file('clip-ink'), ours[13], { '0.0.1': clip['0.0.1'] })
            writeFileSync(join(sheets, `clip-${where}.png`), result.sheet)
            if (result.failed.length) failed.push(`${where} clip: ${result.boxes['0.0.1'].wrong} wrong pixels right of the label`)
          }
          async function letters(where, name, plain, text, ourPlain, ourText, boxes, colors) {
            const a = await ink(page, plain, text, boxes, colors, false), b = await ink(page, ourPlain, ourText, boxes, colors, true)
            for (const path of Object.keys(a)) {
              if (a[path].amount < 0.5 && b[path].amount < 0.5) continue // hidden or empty
              const part = b[path].amount / a[path].amount, far = Math.max(...a[path].bounds.map((v, k) => Math.abs(v - b[path].bounds[k])))
              if (name === 'letters' && !(b[path].full > a[path].full * 0.9)) failed.push(`${where} ${name} text ${path}: ${b[path].full} full pixels, Chromium ${a[path].full}`)
              if (!(part > 0.9 && part < 1.1 && far <= 1)) failed.push(`${where} ${name} text ${path}: ${(part * 100).toFixed(0)}% of the ink, bounds ${a[path].bounds} and ours ${b[path].bounds}`)
            }
          }
        }, async page => {
          await page.setViewportSize({ width: 1280, height: 720 })
          await hook(page)
          await startAt(page)
        })
      } finally { lock.stdin.end() }
      console.log(`${names.length} screens, ${numbers.length * 2} pictures, ${failed.length} faults${process.env.UI_SHEETS ? `, sheets in ${sheets}` : ''}`)
      for (const line of failed) console.log('  ' + line)
      assert.equal(failed.length, 0)
    } finally { rmSync(dir, { recursive: true, force: true }) }
  },
  // The tree, `Q`, the class list, styles in code and values equal UI Toolkit in the Unity Editor (PRD-037, AC-4).
  unity() {
    const golden = JSON.parse(readFileSync('test/golden/ui/unity.json', 'utf8')), ours = {}, wrong = []
    const app = build('tree'), at = Number(app.blood_alloc(1, 1))
    app.run(at, 1)
    // Blood writes 3.0 for the number that C# writes as 3.
    for (const line of text(app).trimEnd().split('\n')) { const [name, ...values] = line.split('|'); ours[name] = name === 'numbers' ? values : values.map(v => v.replace(/(\d)\.0(?!\d)/g, '$1')) }
    assert.deepEqual(Object.keys(ours).sort(), Object.keys(golden).sort())
    for (const [name, value] of Object.entries(golden)) {
      const values = Array.isArray(value) ? value : [value]
      const same = values.length === ours[name].length && values.every((v, i) => typeof v === 'number' ? Math.abs(v - Number(ours[name][i])) <= 0.5 : String(v).toLowerCase() === ours[name][i].toLowerCase())
      if (!same) wrong.push(`${name}: ours ${ours[name]} Unity ${values}`)
    }
    for (const line of wrong) console.log('  ' + line)
    assert.equal(wrong.length, 0, `${wrong.length} of ${Object.keys(golden).length} lines`)
    const file = Buffer.from('<ui:UXML xmlns:ui="UnityEngine.UIElements"><Style src="a.uss" /><engine:Style src="b.uss" /><ui:Label name="points" text="Style Points" /><ui:Label name="last" /></ui:UXML>')
    const place = Number(app.blood_alloc(file.length, 1))
    new Uint8Array(app.memory.buffer).set(file, place)
    app.more(place, file.length)
    const more = text(app).trimEnd().split('\n')
    app.swap(place, file.length)
    const [after10, after200, held, listeners, stale, later] = text(app).trimEnd().split('\n')
    assert.equal(after200, after10, 'a screen that is replaced stays in memory')
    assert.equal(held, 'held||0|true|4', 'a write to an element of an old screen does nothing')
    assert.equal(stale, 'stale|New|4|true|||0|||0|0.0|1.0', 'an old handle reaches nothing of the new screen')
    assert.equal(later.split(', ')[2], listeners.split(', ')[2], 'an old handle takes no listener')
    const lists = Buffer.from('<ui:UXML xmlns:ui="UnityEngine.UIElements"><ui:VisualElement name="one" class="w-24 h-10 self-start" /><ui:VisualElement name="two" class="w-24\n\th-10\r\nself-start" /></ui:UXML>')
    const listsAt = Number(app.blood_alloc(lists.length, 1))
    new Uint8Array(app.memory.buffer).set(lists, listsAt)
    app.wrapped(listsAt, lists.length)
    const [oneLine, twoLines] = text(app).trim().split('|')
    assert.equal(twoLines, oneLine, 'a class list over two lines loses no class')
    app.teardown(place, file.length, 20)
    const warm = app.memory.buffer.byteLength
    app.teardown(place, file.length, 200)
    assert.equal(app.memory.buffer.byteLength, warm, 'an old handle allocates nothing')
    // Each public function that changes an element has a line in the idle test, so that a new one cannot be forgotten.
    const family = readFileSync('test/ui/tree/main.blood', 'utf8').split('@export("idle")')[1]
    const changers = ['elements', 'style', 'listeners'].flatMap(file => [...readFileSync(`src/ui/${file}.blood`, 'utf8').matchAll(/^pub fn (VisualElement|TextElement|Label|Button|Toggle|Slider|SliderInt|ProgressBar|ScrollView|Image|VisualTreeAsset|IStyle|IVisualElementScheduler)\.((?:set|add|remove|hear|Add|Insert|Remove|Clear|Set|Enable|Toggle|Bring|Send|Mark|Register|CloneTree|Focus\b|Blur|Capture|Release|ScrollTo)\w*)\(/gm)])
    const missing = changers.filter(([, , name]) => name !== 'CloneTree__New').map(([, type, name]) => `${type === 'IStyle' ? 'iStyle' : type[0].toLowerCase() + type.slice(1)}.${name}(`).filter(call => !family.includes(call))
    // CloneTree__New changes no element: it makes one.
    assert.ok(changers.length > 100, 'the public setters are found')
    assert.deepEqual(missing, [], 'a public setter has no line in the idle test')
    app.idle(place, file.length, 60)
    const [before, after, now] = text(app).trimEnd().split('\n')
    assert.equal(after, before, 'an old element changes nothing in 60 idle frames')
    const size = app.memory.buffer.byteLength
    app.idle(place, file.length, 60)
    app.idle(place, file.length, 600)
    assert.equal(app.memory.buffer.byteLength, size, 'an old handle allocates nothing in idle frames')
    for (const [state, where] of ['on the screen', 'with a child', 'hidden'].entries()) {
      app.same(place, file.length, 60, state)
      assert.deepEqual(text(app).trimEnd().split('\n'), ['end'], `a function that gets the value that an element ${where} has already makes no build`)
    }
    app.resized(place, file.length, 60)
    assert.deepEqual(text(app).trimEnd().split('\n'), ['40.0x20.0', '20.0x60.0', '0'], 'a texture that changed its size is measured again, and then costs nothing')
    assert.deepEqual(more, ['texts|points,last|Style Points|2|72.0', 'end|400.0', 'kept|400.0|0.0|true', 'shorter|0.0|0.0'])
  },
  // A wrong element or a wrong class in a .uxml file and in Blood code stops the build, with the place and the correct class (PRD-037, AC-6).
  check() {
    const dir = mkdtempSync(join(tmpdir(), 'ua037-check-')), app = join(dir, 'pictures'), file = join(app, 'assets/Resources/hud.uxml')
    const made = () => spawnSync(resolve('tools/runtime/build'), [app, 'pictures.root', join(dir, 'app.wasm')], { encoding: 'utf8' })
    try {
      cpSync('test/ui/pictures', app, { recursive: true })
      mkdirSync(join(app, 'assets/Resources'), { recursive: true })
      const uxml = '<ui:UXML xmlns:ui="UnityEngine.UIElements">\n  <ui:Label class="text-lg CLASS hover:bg-black/50" />\n  <!-- <ui:Nothing /> -->\n  <ui:ELEMENT name="list" />\n</ui:UXML>\n'
      writeFileSync(file, uxml.replace('CLASS', 'text-slate-20').replace('ELEMENT', 'ListView style="width: 50%"'))
      const code = readFileSync(join(app, 'main.blood'), 'utf8')
      writeFileSync(join(app, 'main.blood'), code.replace('RemoveFromClassList("hidden")', 'EnableInClassList(enable: "inventory" == "x", className: "hiden")'))
      const bad = made(), line = code.split('\n').findIndex(l => l.includes('("hidden")')) + 1
      assert.notEqual(bad.status, 0, 'the build stops')
      const said = bad.stdout + bad.stderr
      assert.match(said, /unknown class `text-slate-20`, did you mean `text-slate-\d+`\? at app\/assets\/Resources\/hud\.uxml:2:28/)
      assert.doesNotMatch(said, /unknown class `inventory`/)
      assert.match(said, new RegExp('unknown class `hiden`, did you mean `hidden`\\? at app/main\\.blood:' + line + ':\\d+'))
      assert.match(said, /unknown element `ListView`\. The elements are: VisualElement .* at app\/assets\/Resources\/hud\.uxml:4:4/)
      assert.match(said, /the attribute `style` has no effect\. .* at app\/assets\/Resources\/hud\.uxml:4:16/)
      assert.doesNotMatch(said, /Nothing/)
      writeFileSync(file, uxml.replace('CLASS', 'text-slate-200').replace('ELEMENT', 'ScrollView'))
      writeFileSync(file, uxml.replace('CLASS', "text-slate-200").replace('ELEMENT', 'ScrollView').replace('</ui:UXML>', "  <ui:Label class = 'shadw' />\n</ui:UXML>"))
      const quoted = made()
      assert.match(quoted.stdout + quoted.stderr, /unknown class `shadw`, did you mean `shadow`\? at app\/assets\/Resources\/hud\.uxml:5:/, 'single quotes and spaces')
      // A class in a comment is not read.
      writeFileSync(file, uxml.replace('CLASS', 'text-slate-200').replace('ELEMENT', 'ScrollView').replace('</ui:UXML>', '  <!-- don\'t é: <ui:Label class="nope-1" /> -->\n  <ui:Label text="Olá ção ✓" class="text-lg" />\n</ui:UXML>'))
      // Not a class of an element: a comment, and a function of the game with a similar name.
      writeFileSync(join(app, 'main.blood'), code + '\nstruct Door { open: i32 = 0 }\nfn Door.ToggleInClassList(d: Door, name: str) {}\nfn knock() { Door {}.ToggleInClassList("ajar") }\n// root.AddToClassList("old")\n// é ção ✓\npub fn ola(v: VisualElement) { let said = "é"; v.AddToClassList("hidden") }\npub fn mode(v: VisualElement, m: str) { v.EnableInClassList("hidden", "inventory" == m) }\npub fn said() -> str { "x.AddToClassList(\\"nope\\")" }\nfn SetClassList(name: str) -> str { name }\npub fn hero() -> str { SetClassList("warrior") }\n')
      const good = made()
      assert.equal(good.status, 0, good.stderr)
    } finally { rmSync(dir, { recursive: true, force: true }) }
  },
  // A game without UI carries nothing of it: the colors of Tailwind are not in its file.
  unused() {
    const dir = mkdtempSync(join(tmpdir(), 'ua037-unused-')), file = join(dir, 'app.wasm')
    const has = (app, root) => { execFileSync('tools/runtime/build', [app, root, file], { stdio: 'inherit' }); return readFileSync(file).includes('slate f8fafc') }
    try {
      assert.equal(has('test/ui/boxes', 'boxes.root'), true, 'a game with UI')
      assert.equal(has('test/forms/app', 'forms.root'), false, 'a game without UI')
    } finally { rmSync(dir, { recursive: true, force: true }) }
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
      const check = async code => {
        const picture = await damaged(code), plain = await compare(page, reference, picture, boxes)
        assert.deepEqual((await compare(page, reference, picture, boxes, true)).failed, plain.failed)
        return plain.failed
      }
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
// sessionStorage.scene is the time in seconds when the app starts.
function startAt(page) {
  return page.addInitScript(() => {
    const n = Number(sessionStorage.scene || 0), instantiate = WebAssembly.instantiate
    WebAssembly.instantiate = async (...args) => {
      const result = await instantiate(...args), start = result.exports.start
      result.exports.start = (w, h, t, s) => start(w, h, n * 1000, s)
      return result
    }
  })
}
const asked = process.argv.slice(2)
for (const name of asked.length ? asked : Object.keys(tests)) {
  await tests[name]()
  console.log(`ok ${name}`)
}
