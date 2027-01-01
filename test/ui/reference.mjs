// The Tailwind reference for the UI tests (PRD-037, AC-5): real Tailwind CSS 3.4 in Chromium.
//   node test/ui/reference.mjs
//   node test/ui/reference.mjs grid    only the boxes of test/ui/grid/grid.uxml, in test/golden/ui/grid.json
//   node test/ui/reference.mjs effects only test/ui/effects/effects.uxml: its boxes and its picture, effects.json and effects.png
// Writes test/ui/classes.txt, test/golden/ui/tailwind.json, test/golden/ui/text.json and these pictures of each screen:
//   <screen>-text.png    the real screen, for a person.
//   <screen>.png         no text, and each translucent color made opaque (bg-black/50 is bg-black): Unity and this engine blend
//                        linear colors, a browser does not.
//   <screen>-ink.png     the same with text.
//   <screen>-unity.png   the real translucent colors, drawn by UI Toolkit in the Unity Editor: no text, shadow or gradient.
// geometricPrecision gives the true width of a text. Without it, Chromium on Linux rounds each letter to a whole pixel,
// which macOS, phones and sharp screens do not do.
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {cpSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
import {chromium} from 'playwright'

const root = resolve(import.meta.dirname, '../..')
const only = ['grid', 'effects'].find(name => name === process.argv[2])
const screensDir = join(root, only ? `test/ui/${only}` : 'test/ui/screens')
const goldenDir = join(root, 'test/golden/ui')
const fontsDir = join(root, 'src/ui/fonts')
const sizes = [[1280, 720], [1920, 1080], [390, 844]]
const textSizes = ['xs', 'sm', 'base', 'lg', 'xl', '2xl', '3xl', '4xl', '5xl', '6xl', '7xl', '8xl', '9xl']
const textStrings = ['Gems: 12', 'Play again', 'Wavy AVATAR', 'The quick brown fox jumps', '100% — ready?']
const pageBackground = 'rgb(64,96,128)'

// ---- UXML to HTML ----

const decode = s => s.replace(/&(amp|lt|gt|quot|apos);/g, (_, e) => ({amp: '&', lt: '<', gt: '>', quot: '"', apos: "'"})[e])
const escapeHtml = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

function parseUxml(source) {
  const top = {children: []}, stack = [top]
  let i = 0
  while (i < source.length) {
    const lt = source.indexOf('<', i)
    if (lt < 0) break
    if (source.startsWith('<!--', lt)) { i = source.indexOf('-->', lt) + 3; continue }
    let gt = lt + 1
    while (gt < source.length && source[gt] !== '>') gt = source[gt] === '"' ? source.indexOf('"', gt + 1) + 1 : gt + 1
    const raw = source.slice(lt + 1, gt).trim()
    i = gt + 1
    if (!raw || raw.startsWith('?') || raw.startsWith('!')) continue
    if (raw.startsWith('/')) { stack.pop(); continue }
    const closed = raw.endsWith('/')
    const body = closed ? raw.slice(0, -1) : raw
    const name = /^[^\s/>]+/.exec(body)[0]
    const node = {tag: name, attrs: {}, children: []}
    for (const a of body.slice(name.length).matchAll(/([\w:.-]+)\s*=\s*"([^"]*)"/g)) node.attrs[a[1]] = decode(a[2])
    stack.at(-1).children.push(node)
    if (!closed) stack.push(node)
  }
  const uxml = top.children.find(e => e.tag === 'ui:UXML')
  assert.ok(uxml, 'ui:UXML root')
  return uxml
}

const htmlTags = {VisualElement: 'div', ScrollView: 'div', Toggle: 'div', Slider: 'div', Label: 'div', Button: 'button'}

// The screen element under UXML can start hidden (pause, game over): the reference shows the screen.
function toHtml(node, path, top) {
  const local = node.tag.replace(/^ui:/, '')
  const tag = htmlTags[local] ?? 'div'
  let cls = node.attrs.class ?? ''
  if (top) cls = cls.split(/\s+/).filter(c => c && c !== 'hidden').join(' ')
  const attrs = [`data-path="${path}"`]
  if (cls) attrs.push(`class="${escapeHtml(cls)}"`)
  if (node.attrs.name != null) attrs.push(`data-name="${escapeHtml(node.attrs.name)}"`)
  if (local === 'UXML') attrs.push('style="display:flex;flex-direction:column;position:relative;width:100%;height:100%"')
  // A toggle is its label and a box of 16 pixels. A slider is 20 pixels high. Tailwind has neither: these are our sizes.
  if (local === 'Toggle' || local === 'Slider') attrs.push(`data-${local.toLowerCase()}`)
  const text = local === 'Label' || local === 'Button' ? escapeHtml(node.attrs.text ?? '')
    : local === 'Toggle' ? `<span>${escapeHtml(node.attrs.label ?? '')}</span><i></i>` : ''
  const children = node.children.map((child, i) => toHtml(child, path ? `${path}.${i}` : String(i), local === 'UXML')).join('')
  return `<${tag} ${attrs.join(' ')}>${text}${children}</${tag}>`
}

// ---- The screens ----

const screens = readdirSync(screensDir).filter(f => f.endsWith('.uxml')).sort().map(file => {
  const source = readFileSync(join(screensDir, file), 'utf8')
  const html = toHtml(parseUxml(source), '', false)
  return {name: file.slice(0, -5), source, html, opaque: html.replace(/(class=")([^"]*)/g, (_, a, b) => a + b.replace(/\/\d+(?=\s|$)/g, ''))}
})
assert.equal(screens.length, only ? 1 : 11, 'ten screens of games and the shapes')

const classes = new Set()
for (const screen of screens)
  for (const m of screen.source.matchAll(/class="([^"]*)"/g))
    for (const c of m[1].split(/\s+/)) if (c) classes.add(c)
if (!only) writeFileSync(join(root, 'test/ui/classes.txt'), [...classes].sort().join('\n') + '\n')

// One line for each element, for test/ui/unity/Screens.cs: the parent, the box in the padding box of the parent, the borders,
// the corners, the clip and five colors. Runs in the page.
function unityLines() {
  const all = [...document.querySelectorAll('[data-path]')], round = v => Math.round(v * 1000) / 1000
  const hex = c => { const v = c.match(/[\d.]+/g).map(Number); return [v[0], v[1], v[2], Math.round((v[3] ?? 1) * 255)].map(n => Math.round(n).toString(16).padStart(2, '0')).join('') }
  return all.map(el => {
    const s = getComputedStyle(el), up = el.parentElement.closest('[data-path]'), b = el.getBoundingClientRect()
    const p = up?.getBoundingClientRect() ?? {left: 0, top: 0}, sides = ['Left', 'Top', 'Right', 'Bottom']
    // Unity draws the border of an element without a size.
    const own = side => b.width ? parseFloat(s['border' + side + 'Width']) : 0, most = Math.min(b.width, b.height) / 2
    return [all.indexOf(up), round(b.left - p.left - (up ? up.clientLeft : 0)), round(b.top - p.top - (up ? up.clientTop : 0)), round(b.width), round(b.height),
      ...sides.map(own), ...['TopLeft', 'TopRight', 'BottomRight', 'BottomLeft'].map(c => round(Math.min(parseFloat(s['border' + c + 'Radius']), most))),
      s.overflowX === 'visible' ? 0 : 1, hex(s.backgroundColor), ...sides.map(side => hex(s['border' + side + 'Color']))].join(' ')
  })
}

const [letters, clipped] = ['letters', 'clip'].map(name => toHtml(parseUxml(readFileSync(join(root, `test/ui/screens3x/${name}.uxml`), 'utf8')), '', false))

// ---- Tailwind CSS 3.4 in a temp folder ----

const temp = mkdtempSync(join(tmpdir(), 'ua037-ui-'))
make: try {
  writeFileSync(join(temp, 'package.json'), '{"private":true}\n')
  execFileSync('npm', ['install', 'tailwindcss@3.4.17', '--no-save', '--no-package-lock', '--no-audit', '--no-fund'],
    {cwd: temp, stdio: 'pipe'})

  mkdirSync(join(temp, 'screens'))
  for (const screen of screens) writeFileSync(join(temp, 'screens', screen.name + '.html'), screen.html + screen.opaque)
  writeFileSync(join(temp, 'screens/letters.html'), letters + clipped)
  writeFileSync(join(temp, 'text.html'),
    textSizes.map(s => `<span class="text-${s} font-normal"></span><span class="text-${s} font-bold"></span>`).join('\n') +
    '\n<div class="p-safe pt-safe pb-safe pl-safe pr-safe"></div>\n')
  writeFileSync(join(temp, 'input.css'), '@tailwind base;\n@tailwind components;\n@tailwind utilities;\n')
  writeFileSync(join(temp, 'tailwind.config.js'), `module.exports = {
  content: ['./screens/*.html', './text.html'],
  plugins: [
    ({addUtilities}) => addUtilities({
      '.p-safe': {padding: '0'},
      '.pt-safe': {paddingTop: '0'},
      '.pb-safe': {paddingBottom: '0'},
      '.pl-safe': {paddingLeft: '0'},
      '.pr-safe': {paddingRight: '0'},
    }),
  ],
}
`)
  execFileSync(process.execPath, [join(temp, 'node_modules/tailwindcss/lib/cli.js'),
    '-c', join(temp, 'tailwind.config.js'), '-i', join(temp, 'input.css'), '-o', join(temp, 'output.css'), '--minify'],
    {cwd: temp, stdio: 'pipe'})
  const tailwind = readFileSync(join(temp, 'output.css'), 'utf8')

  // ---- Page with the test fonts and Tailwind's defaults ----
  // UI Toolkit elements are flex columns by default; Tailwind utilities on a class beat :where().
  const fontFace = (file, weight) =>
    `@font-face{font-family:Inter;font-style:normal;font-weight:${weight};src:url(data:font/ttf;base64,${readFileSync(join(fontsDir, file)).toString('base64')}) format('truetype')}`
  const rules = fontFace('Inter-Regular.ttf', '100 599') + fontFace('Inter-Bold.ttf', '600 900') + `
html,body{margin:0;width:100%;height:100%;overflow:hidden;background:${pageBackground};font-family:Inter}
*{font-kerning:none;font-feature-settings:normal;font-synthesis:none;text-rendering:geometricPrecision;transition:none!important;animation:none!important}
:where([data-path]){display:flex;flex-direction:column;position:relative}
:where([data-path].flex,[data-path].inline-flex){flex-direction:row}
[data-path].italic{font-synthesis:style}
:where(button[data-path]){justify-content:center}
:where([data-toggle]){flex-direction:row;align-items:center;gap:8px}
:where([data-toggle])>i{width:16px;height:16px}
:where([data-slider]){height:20px}
`
  const page = body => `<!doctype html><html><head><meta charset="utf-8"><style>${tailwind}</style><style>${rules}</style></head><body>${body}</body></html>`
  const loadFonts = p => p.evaluate(async () => {
    await Promise.all([document.fonts.load('400 16px Inter'), document.fonts.load('700 16px Inter')])
    await document.fonts.ready
  })

  mkdirSync(goldenDir, {recursive: true})
  const chrome = await chromium.launch()
  let boxes, text, inks
  const unity = {}
  try {
    const context = await chrome.newContext({viewport: {width: 1280, height: 720}, deviceScaleFactor: 1})
    const tab = await context.newPage()

    boxes = {}
    inks = {}
    for (const screen of screens) {
      boxes[screen.name] = {}
      for (const [width, height] of sizes) {
        await tab.setViewportSize({width, height})
        await tab.setContent(page(screen.html), {waitUntil: 'load'})
        await loadFonts(tab)
        if (only === 'effects' && width === 1280) await tab.screenshot({path: join(goldenDir, 'effects.png')})
        if (!only && width === 1280 && height === 720) {
          await tab.screenshot({path: join(goldenDir, screen.name + '-text.png')})
          unity[screen.name] = await tab.evaluate(unityLines)
          await tab.setContent(page(screen.opaque), {waitUntil: 'load'})
          await loadFonts(tab)
          await tab.screenshot({path: join(goldenDir, screen.name + '-ink.png')})
          inks[screen.name] = await tab.evaluate(() => Object.fromEntries([...document.querySelectorAll('[data-path]')]
            .filter(el => el.textContent && !el.children.length)
            .map(el => [el.dataset.path, getComputedStyle(el).color.match(/\d+/g).slice(0, 3).map(Number)])))
          await tab.addStyleTag({content: '*{color:transparent!important}'})
          await tab.screenshot({path: join(goldenDir, screen.name + '.png')})
          await tab.setContent(page(screen.html), {waitUntil: 'load'})
          await loadFonts(tab)
        }
        const found = await tab.evaluate(() => [...document.querySelectorAll('[data-path]')].map(el => {
          const r = el.getBoundingClientRect(), round = v => Math.round(v * 1000) / 1000
          return [el.dataset.path, [round(r.left), round(r.top), round(r.width), round(r.height)]]
        }))
        boxes[screen.name][`${width}x${height}`] = Object.fromEntries(found)
      }
    }

    if (only) { writeFileSync(join(goldenDir, only + '.json'), JSON.stringify(boxes) + '\n'); break make }

    // The letters at 3 pixels for each point and at 1: letters.png without them and letters-ink.png, and letters-1x.
    // clip: a text that is longer than its box with overflow-hidden.
    for (const [name, ratio, width, height, html] of [['letters', 3, 430, 240, letters], ['letters-1x', 1, 1280, 720, letters], ['clip', 1, 1280, 720, clipped]]) {
      const phone = await (await chrome.newContext({viewport: {width, height}, deviceScaleFactor: ratio})).newPage(), clip = {x: 0, y: 0, width: 1280 / ratio, height: 720 / ratio}
      await phone.setContent(page(html), {waitUntil: 'load'})
      await loadFonts(phone)
      const found = Object.fromEntries(await phone.evaluate(ratio => [...document.querySelectorAll('[data-path]')].map(el => {
        const r = el.getBoundingClientRect()
        return [el.dataset.path, [r.left, r.top, r.width, r.height].map(v => Math.round(v * ratio * 1000) / 1000)]
      }), ratio))
      const ink = Object.fromEntries(Object.keys(found).filter(path => path.split('.').length === 3 || path === '0.2' || path === '0.3').map(path => [path, [255, 255, 255]]))
      // With geometricPrecision, Chromium on Linux draws a text one point higher when the part below its baseline (494/2048 of
      // the size in Inter) rounds down. Other systems do not, so those letters go back.
      await phone.evaluate(() => { for (const el of document.querySelectorAll('[data-path]')) {
        const low = parseFloat(getComputedStyle(el).fontSize) * 494 / 2048
        if (!el.children.length && Math.round(low) < low) el.style.transform = 'translateY(1px)'
      } })
      await phone.screenshot({path: join(goldenDir, `${name}-ink.png`), clip})
      await phone.addStyleTag({content: '*{color:transparent!important}'})
      await phone.screenshot({path: join(goldenDir, `${name}.png`), clip})
      writeFileSync(join(goldenDir, `${name}.json`), JSON.stringify({boxes: found, ink}) + '\n')
    }

    await tab.setViewportSize({width: 1280, height: 720})
    await tab.setContent(page(textSizes.map(s => `<span class="text-${s} font-normal"></span><span class="text-${s} font-bold"></span>`).join('')), {waitUntil: 'load'})
    await loadFonts(tab)
    text = await tab.evaluate(({sizes, strings}) => {
      const out = {}
      for (const size of sizes) {
        const entry = {lineHeight: null, regular: {}, bold: {}}
        for (const [weight, font] of [['regular', 'font-normal'], ['bold', 'font-bold']]) {
          for (const string of strings) {
            const span = document.createElement('span')
            span.className = `text-${size} ${font}`
            span.style.whiteSpace = 'nowrap'
            span.style.display = 'inline-block'
            span.textContent = string
            document.body.appendChild(span)
            const r = span.getBoundingClientRect(), line = parseFloat(getComputedStyle(span).lineHeight)
            entry.lineHeight ??= line
            if (entry.lineHeight !== line) throw Error('line height of text-' + size)
            entry[weight][string] = Math.round(r.width * 1000) / 1000
            span.remove()
          }
        }
        out[`text-${size}`] = entry
      }
      return out
    }, {sizes: textSizes, strings: textStrings})
  } finally { await chrome.close() }

  // One screen per line.
  const lines = value => '{\n' + Object.entries(value).map(([k, v]) => `  ${JSON.stringify(k)}:${JSON.stringify(v)}`).join(',\n') + '\n}\n'
  writeFileSync(join(goldenDir, 'tailwind.json'), lines(boxes))
  writeFileSync(join(goldenDir, 'text.json'), lines(text))
  writeFileSync(join(goldenDir, 'ink.json'), lines(inks))

  // ---- The translucent colors in the Unity Editor ----
  mkdirSync(join(temp, 'unity'))
  for (const file of ['Screens.cs', 'Tree.cs']) cpSync(join(root, 'test/ui/unity', file), join(temp, 'unity', file))
  writeFileSync(join(temp, 'unity/Data.cs'), 'public static class Data { public static System.Collections.Generic.Dictionary<string, string> Screens = new() {\n'
    + Object.entries(unity).map(([name, rows]) => `{"${name}", @"${rows.join('\n')}"},`).join('\n') + '\n}; }\n')
  execFileSync(join(root, 'tools/oracle/run'), [join(temp, 'unity'), join(temp, 'out')], {stdio: 'inherit'})
  cpSync(join(temp, 'out/values.json'), join(goldenDir, 'unity.json'))
  for (const name of Object.keys(unity)) cpSync(join(temp, 'out', name + '-unity.png'), join(goldenDir, name + '-unity.png'))

  // ---- Proof: pause at 1280x720 ----
  console.log('pause 1280x720')
  for (const [path, box] of Object.entries(boxes.pause['1280x720'])) console.log(`  ${path || '(root)'} [${box.join(', ')}]`)
  console.log(`${screens.length} screens, ${textSizes.length} text sizes, ${classes.size} classes`)
} finally { rmSync(temp, {recursive: true, force: true}) }
