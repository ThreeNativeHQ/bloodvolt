// PRD-044, phase 1. node test/single.mjs
// One HTML file of examples/game, opened from a file:// address, makes no network request, writes no error and
// draws the same picture as the folder at the same frame (AC-1). A key moves the player, a sound plays and a value
// of PlayerPrefs is there after a reload (AC-2). A text asset with </script>, <!-- and letters outside ASCII arrives
// byte for byte (AC-3). The file is at most 1.4 times the gzip size of its folder (AC-4).
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { cpSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, statSync, symlinkSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { pathToFileURL } from 'node:url'
import { gzipSync } from 'node:zlib'
import { chromium } from 'playwright'
import { browser, gpuArgs } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'

const root = resolve(import.meta.dirname, '..')
process.chdir(root)
const work = mkdtempSync(join(tmpdir(), 'single-'))
const pictures = process.env.SINGLE_PICTURES
if (pictures) mkdirSync(pictures, { recursive: true })
const walk = dir => readdirSync(dir, { withFileTypes: true })
  .flatMap(entry => entry.isDirectory() ? walk(join(dir, entry.name)) : [join(dir, entry.name)])

// The clock and the random seed are the same in both pages, so that the same frame draws the same picture.
// A file request in flight keeps window.pending above zero until the app read its bytes.
function fixed(page) {
  return page.addInitScript(() => {
    performance.now = () => 0
    crypto.getRandomValues = array => { for (let i = 0; i < array.length; i++) array[i] = i + 1; return array }
    window.played = 0
    if (globalThis.AudioBufferSourceNode) {
      const start = AudioBufferSourceNode.prototype.start
      AudioBufferSourceNode.prototype.start = function (...args) { window.played++; return start.apply(this, args) }
    }
    window.pending = 0
    const fetch = window.fetch
    window.fetch = (...args) => {
      window.pending++
      return fetch(...args).then(response => {
        let done = false
        const finish = () => { if (!done) { done = true; window.pending-- } }
        // compileStreaming reads the body itself, and the app waits for the module before its first frame.
        if (!response.ok || String(args[0]?.url ?? args[0]).endsWith('.wasm')) { finish(); return response }
        for (const name of ['arrayBuffer', 'blob', 'text', 'json']) {
          const read = response[name]
          if (typeof read === 'function') response[name] = async (...rest) => { try { return await read.apply(response, rest) } finally { finish() } }
        }
        return response
      }, error => { window.pending--; throw error })
    }
  })
}

const settle = page => page.waitForFunction(() => window.pending === 0, null, { timeout: 30000 })
async function tick(page, time) {
  await page.evaluate(t => window.tick(t), time)
  // A task turn lets the body of a Response of the one page finish before the next frame.
  await page.evaluate(() => new Promise(done => setTimeout(done, 10)))
  await settle(page)
}
// Two animation frames carry the last drawn frame to the compositor, as the picture tests wait.
const carry = page => page.evaluate(() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done))))

// The frame of the picture: the same 12 frames of 16 ms in both pages. A file that arrives before the next frame
// is in the same frame in the folder and in the one file.
async function draw(page) {
  await settle(page)
  let time = 0
  for (let i = 0; i < 12; i++) await tick(page, time += 16)
  await carry(page)
  return page.locator('canvas').screenshot()
}

// A copy of the game that logs the player, keeps a value in PlayerPrefs and checks a text asset byte for byte.
function probed(dir) {
  cpSync(join(root, 'examples/game'), dir, { recursive: true, filter: from => !from.endsWith('/unity') })
  const player = join(dir, 'playerController.blood'), head = /^fn PlayerController\.Update\(.*\{$/m
  const text = readFileSync(player, 'utf8')
  assert.match(text, head)
  writeFileSync(player, text.replace(head, line => `${line}\n    Debug.Log("at \${transform.position.x} \${transform.position.z}")`))
  const asset = 'héllo — 日本語 😀\n</script><script>alert(1)</script>\n<!-- comment\n--> end\n'
  mkdirSync(join(dir, 'assets/Resources'), { recursive: true })
  writeFileSync(join(dir, 'assets/Resources/weird.txt'), asset)
  const main = join(dir, 'main.blood'), start = 'pub fn RuntimeInitializeOnLoadMethod() {\n'
  const source = readFileSync(main, 'utf8')
  assert.ok(source.includes(start))
  writeFileSync(main, source.replace(start, start + `
    let runs = PlayerPrefs.GetInt("runs", 0)
    Debug.Log("runs \${runs}")
    PlayerPrefs.SetInt("runs", runs + 1)
    let data = Resources.Load<TextAsset>("weird").bytes
    let want: Vec<u8> = [${[...Buffer.from(asset)].join(', ')}]
    let same = data.len() == want.len()
    if same { for i: u64 in 0..want.len() { if data[i] != want[i] { same = false } } }
    let ok: i32 = 0
    if same { ok = 1 }
    let count = data.len()
    Debug.Log("weird \${ok} \${count}")
`))
  return asset
}

try {
  // AC-1 and AC-4: examples/game as a folder and as one file.
  execFileSync(resolve('tools/web/build'), [join(root, 'examples/game')], { cwd: work, stdio: 'inherit' })
  const folder = join(work, 'dist'), alone = join(work, 'alone')
  mkdirSync(alone)
  const file = join(alone, 'game.html')
  execFileSync(resolve('tools/web/single'), [folder, file], { stdio: 'inherit' })
  const url = pathToFileURL(file).href

  const gzipped = walk(folder).reduce((bytes, path) => bytes + gzipSync(readFileSync(path)).length, 0)
  const size = statSync(file).size
  assert.ok(size <= 1.4 * gzipped, `the file is ${size} bytes, more than 1.4 times the gzip size ${gzipped} of the folder`)

  let folderShot
  await browser(folder, async page => {
    await page.setViewportSize({ width: 1280, height: 720 })
    await ready(page)
    folderShot = await draw(page)
    if (pictures) writeFileSync(join(pictures, 'folder.png'), folderShot)
  }, async page => { await hook(page); await fixed(page) })

  let singleShot, firstFrame
  {
    const chrome = await chromium.launch({ args: gpuArgs })
    try {
      const page = await chrome.newPage({ viewport: { width: 1280, height: 720 } })
      const requests = [], errors = []
      page.on('request', request => requests.push(request.url()))
      page.on('pageerror', error => errors.push(error.message))
      page.on('console', message => { if (message.type() === 'error') errors.push(message.text()) })
      await hook(page); await fixed(page)
      const began = Date.now()
      await page.goto(url)
      await ready(page)
      await settle(page)
      let time = 0
      for (let i = 0; i < 12; i++) {
        await tick(page, time += 16)
        if (firstFrame === undefined && await page.evaluate(() => window.objects > 0)) firstFrame = Date.now() - began
      }
      await carry(page)
      singleShot = await page.locator('canvas').screenshot()
      if (pictures) writeFileSync(join(pictures, 'single.png'), singleShot)
      assert.ok(firstFrame > 0, 'the page drew no frame')
      assert.equal(await page.locator('p').textContent(), '', 'the page reported an error')
      assert.deepEqual(errors, [], 'the page wrote an error')
      // Counted by the browser protocol, not in the page: blob and data addresses are no network request.
      assert.deepEqual(requests.filter(address => address !== url && !/^(blob|data):/.test(address)), [], 'the page made a network request')
    } finally { await chrome.close() }
  }
  assert.ok(singleShot.equals(folderShot), 'the one file and the folder draw the same picture at the same frame')
  console.log(`AC-1 the one page makes no request, writes no error and draws the picture of the folder at the same frame`)
  console.log(`AC-4 the file is ${size} bytes, the folder gzip is ${gzipped} bytes, ratio ${(size / gzipped).toFixed(3)}, first frame after ${firstFrame} ms`)
  if (pictures) console.log('pictures in', pictures)

  // AC-2 and AC-3: the probed game in one file, opened from the disk.
  const app = join(work, 'app'), probedWork = join(work, 'probed'), probedAlone = join(work, 'alone2')
  const asset = probed(app)
  execFileSync(resolve('tools/cli/engine'), ['init'], { cwd: app, stdio: 'inherit' })
  mkdirSync(probedWork); mkdirSync(probedAlone)
  execFileSync(resolve('tools/web/build'), [app], { cwd: probedWork, stdio: 'inherit' })
  const probedFile = join(probedAlone, 'game.html')
  execFileSync(resolve('tools/web/single'), [join(probedWork, 'dist'), probedFile], { stdio: 'inherit' })

  const chrome = await chromium.launch({ args: gpuArgs })
  try {
    const page = await chrome.newPage({ viewport: { width: 1280, height: 720 } })
    const lines = [], errors = []
    page.on('console', message => { lines.push(message.text()); if (message.type() === 'error') errors.push(message.text()) })
    page.on('pageerror', error => errors.push(error.message))
    await hook(page); await fixed(page)
    await page.goto(pathToFileURL(probedFile).href)
    await ready(page)
    await settle(page)
    const has = text => lines.some(line => line.includes(text))
    let time = 0
    async function step(count = 1) {
      for (let i = 0; i < count; i++) await tick(page, time += 1000 / 60)
    }
    const positions = () => lines.map(line => /^at (-?[\d.eE+-]+) (-?[\d.eE+-]+)$/.exec(line)).filter(Boolean).map(m => [+m[1], +m[2]])
    for (let i = 0; i < 30 && !positions().length; i++) await step()
    assert.ok(positions().length > 0, 'the game did not start: ' + lines.join('\n'))
    assert.ok(has('runs 0'), 'PlayerPrefs has no runs value at the first start: ' + lines.join('\n'))
    assert.ok(has(`weird 1 ${Buffer.byteLength(asset)}`), 'the text asset did not arrive byte for byte: ' + lines.join('\n'))
    console.log('AC-3 the text asset with </script>, <!-- and letters outside ASCII arrived byte for byte')

    const before = positions().at(-1)
    await page.keyboard.down('w')
    await step(3)
    await page.keyboard.up('w')
    const after = positions().at(-1)
    assert.ok(after[1] > before[1] + 0.1, `a key moved the player: from ${before} to ${after}`)
    console.log(`AC-2 a key moved the player from z ${before[1]} to z ${after[1]}`)

    const silent = await page.evaluate(() => window.played)
    await page.keyboard.down(' ')
    await step(1)
    await page.keyboard.up(' ')
    await step(2)
    const played = await page.evaluate(() => window.played)
    assert.ok(played > silent, 'a sound played after the throw key')
    console.log('AC-2 a sound played:', played - silent, 'source(s) started')

    await page.reload()
    await ready(page)
    await settle(page)
    for (let i = 0; i < 30 && !has('runs 1'); i++) await step()
    assert.ok(has('runs 1'), 'PlayerPrefs did not keep its value over the reload: ' + lines.join('\n'))
    assert.equal(await page.locator('p').textContent(), '', 'the page reported an error')
    assert.deepEqual(errors, [], 'the page wrote an error')
    console.log('AC-2 PlayerPrefs kept its value over the reload')
  } finally { await chrome.close() }

  // A symlink inside the build could pull a file of outside the folder into the page: the tool refuses it.
  {
    const bad = join(work, 'symlink'), outside = join(work, 'outside.txt'), never = join(work, 'never.html')
    cpSync(folder, bad, { recursive: true })
    writeFileSync(outside, 'outside the build')
    symlinkSync(outside, join(bad, 'assets/outside.txt'))
    const run = spawnSync(resolve('tools/web/single'), [bad, never], { encoding: 'utf8' })
    assert.notEqual(run.status, 0, 'the tool accepted a symlink')
    assert.match(run.stderr, /assets\/outside\.txt/)
    assert.ok(!existsSync(never), 'the tool wrote a page before it refused the symlink')
    console.log('a symlink in the build is refused before any page is written')
  }
  console.log('PASS')
} finally { rmSync(work, { recursive: true, force: true }) }
