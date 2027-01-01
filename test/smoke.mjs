// node test/smoke.mjs picture|features|counts   PRD-030: the smoke scene of test/smoke/app at 1280 x 720.
// `picture` compares the browser and Linux pictures with the Unity picture test/golden/smoke/smoke.png:
// 99% of the pixels within 8 levels. `features` removes each feature in turn: the same check must fail, and the
// fraction of the picture that still matches must be within 0.02 of the Unity value of test/golden/smoke/values.json.
// `counts` runs the whole scene in the browser after a warm-up and counts for each frame the draw calls, the
// uploaded bytes, the new GPU buffers and the host calls, and the Wasm imports and the growth of the Wasm memory.
// test/smoke/unity/Smoke.cs draws the Unity pictures: the same features, the same numbers, in the same order.
import assert from 'node:assert/strict'
import { execFileSync, spawn, spawnSync } from 'node:child_process'
import { cpSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { once } from 'node:events'
import { browser } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'

if (!process.env.DISPLAY) {
  execFileSync('xvfb-run', ['-a', process.execPath, ...process.argv.slice(1)], { stdio: 'inherit' })
  process.exit(0)
}
process.chdir(new URL('..', import.meta.url).pathname)
const command = process.argv[2]
if (!['picture', 'features', 'counts'].includes(command)) {
  console.error('usage: node test/smoke.mjs picture|features|counts')
  process.exit(2)
}

// The features of the scene, one bit each: the same list as Smoke.cs. The scene removes feature k with mask 1 << k.
const features = ['Floor', 'MetalBall', 'GlassBox', 'Board', 'Line', 'Sun', 'PointLamp', 'SpotLamp', 'Sky', 'Warden', 'Boxes', 'Particles']
const limit = 0.99, tolerance = 0.02
const reference = command === 'counts' ? null : readFileSync('test/golden/smoke/smoke.png').toString('base64')
const without = command === 'features' ? JSON.parse(readFileSync('test/golden/smoke/values.json')) : null
const expectedCounts = command === 'counts' ? JSON.parse(readFileSync('test/golden/smoke/counts.json')) : null
const pictures = process.env.SMOKE_PICTURES
const failures = []
const dir = mkdtempSync(join(tmpdir(), 'ci030-smoke-')), png = join(dir, 'linux.png'), app = join(dir, 'app')
let lock

// The mask comes from the time at the start of the scene: the start is mask * 1000 ms.
async function prepare(page) {
  await hook(page)
  await page.addInitScript(() => {
    const { writeTexture } = GPUQueue.prototype
    GPUQueue.prototype.writeTexture = function (...args) {
      window.queue = this
      const [width, height] = [args[3].width ?? args[3][0], args[3].height ?? args[3][1]]
      if (width === 16 && height === 1) window.wardenPicture = true
      return writeTexture.apply(this, args)
    }
    const mask = Number(sessionStorage.mask || 0)
    const instantiate = WebAssembly.instantiate
    WebAssembly.instantiate = async (...args) => {
      const result = await instantiate(...args)
      const start = result.exports.start
      result.exports.start = (w, h, t) => start(w, h, mask * 1000)
      return result
    }
  })
}

// The scene reads its mask from the time at its start: 0 draws all, 1 << k removes feature k. The warden model is a
// Resource: the app asks for it in its first frame, the host fetches it and pushes the bytes into the next frame,
// which builds the scene and draws it. Wait for the body of the response, then draw three frames.
async function start(page, mask) {
  await page.evaluate(mask => sessionStorage.mask = mask, mask)
  await page.reload()
  await ready(page)
  const model = page.waitForResponse(response => response.url().endsWith('/assets/Resources/models/warden.glb'))
  await page.evaluate(time => window.tick(time), mask * 1000)
  await (await model).finished()
  for (const frame of [1, 2, 3]) await page.evaluate(time => window.tick(time), mask * 1000 + frame * 16)
  // The browser decodes the picture of the warden (16 x 1 pixels) beside the frames, and a later frame uploads it.
  if (mask !== 1 << features.indexOf('Warden')) {
    const end = Date.now() + 30000
    while (!await page.evaluate(() => window.wardenPicture)) {
      assert.ok(Date.now() < end, 'the picture of the warden did not arrive')
      // One frame at a time: without a graphics card, frames in a queue would delay the picture for minutes.
      await page.evaluate(async time => { window.tick(time); await window.queue.onSubmittedWorkDone() }, mask * 1000 + 48)
    }
  }
  // The tick returned after the GPU work of its frame; the app must have drawn the scene, not an empty canvas.
  assert.ok(await page.evaluate(() => window.objects) > 0, `${mask ? 'without-' + features[Math.log2(mask)] : 'smoke'}: the app drew nothing`)
}

try {
  // The warden is the one of the sample game: the glb ships in the app and the fbx made from it is in the Unity case.
  cpSync('test/smoke/app', app, { recursive: true })
  // The copy is outside the repository, so the build needs the files of the project.
  execFileSync(resolve('tools/cli/engine'), ['init'], { cwd: app, stdio: 'inherit' })
  mkdirSync(join(app, 'assets/Resources/models'), { recursive: true })
  cpSync('examples/game/assets/Resources/models/warden.glb', join(app, 'assets/Resources/models/warden.glb'))
  execFileSync(resolve('tools/web/build'), [app], { cwd: dir, stdio: 'inherit' })
  if (command !== 'counts') execFileSync('tools/native/build', [app, join(dir, 'linux')], { stdio: 'inherit' })
  lock = spawn('tools/gpu-lock', ['-s', 'sh', '-c', 'echo ready; cat >/dev/null'])
  await once(lock.stdout, 'data')
  console.log({ load: loadavg() })
  if (command === 'counts') {
    await browser(join(dir, 'dist'), async page => {
      await start(page, 0)
      // Warm up: the first frames of the built scene have allocated what they need.
      let time = 48
      const tick = () => page.evaluate(time => window.tick(time), time += 16)
      const sample = () => page.evaluate(() => ({ ...window.stats, memory: window.wasm.memory.buffer.byteLength }))
      for (let i = 0; i < 5; i++) await tick()
      const before = await sample()
      const rows = []
      for (let i = 0; i < 10; i++) {
        const a = await sample()
        await tick()
        const b = await sample()
        rows.push({ draws: b.draws - a.draws, uploadBytes: b.uploadBytes - a.uploadBytes, buffers: b.buffers - a.buffers, hostCalls: b.calls - a.calls })
      }
      const after = await sample()
      const measured = { ...rows[0], imports: after.imports, memoryGrowth: after.memory - before.memory }
      console.log('counts', measured)
      for (const [i, row] of rows.entries()) assert.deepEqual(row, rows[0], `frame ${i} of the 10 measured frames differs from the first`)
      assert.deepEqual(Object.keys(measured).sort(), Object.keys(expectedCounts).sort(), 'the names of test/golden/smoke/counts.json')
      for (const [name, expected] of Object.entries(expectedCounts)) {
        if (measured[name] > expected) failures.push(`${name}: expected ${expected}, measured ${measured[name]}`)
        else if (measured[name] < expected) console.log(`lower ${name}: ${measured[name]} < ${expected}, test/golden/smoke/counts.json can be lowered`)
      }
    }, prepare)
  } else {
    await browser(join(dir, 'dist'), async page => {
      for (const mask of command === 'picture' ? [0] : features.map((_, bit) => 1 << bit)) {
        const label = mask ? 'without-' + features[Math.log2(mask)] : 'smoke'
        await start(page, mask)
        const run = spawnSync(join(dir, 'linux/threeblood-host'), [], { encoding: 'utf8', timeout: 60000,
          env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(mask), STRESS_FRAMES: '3', STRESS_OUT: png } })
        assert.equal(run.status, 0, run.stderr)
        // The canvas shows a frame after the compositor took it: two animation frames carry it to the screen.
        await page.evaluate(() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done))))
        assert.equal(await page.locator('p').textContent(), '', 'the page reported an error')
        const web = (await page.locator('canvas').screenshot()).toString('base64')
        for (const [name, image] of [['browser', web], ['Linux', readFileSync(png).toString('base64')]]) {
          const fraction = await page.evaluate(async ([a, b]) => {
            async function pixels(s) {
              const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob())
              const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')
              context.drawImage(bitmap, 0, 0)
              return context.getImageData(0, 0, bitmap.width, bitmap.height)
            }
            const x = await pixels(a), y = await pixels(b)
            if (x.width !== y.width || x.height !== y.height) throw Error(`sizes differ: ${x.width}x${x.height} and ${y.width}x${y.height}`)
            let same = 0
            for (let i = 0; i < x.data.length; i += 4)
              if (Math.abs(x.data[i] - y.data[i]) <= 8 && Math.abs(x.data[i + 1] - y.data[i + 1]) <= 8 && Math.abs(x.data[i + 2] - y.data[i + 2]) <= 8) same++
            return same / (x.width * x.height)
          }, [reference, image])
          console.log(label, name, fraction)
          const unity = without?.['without' + mask]
          const good = command === 'picture' ? fraction >= limit : fraction < limit && Math.abs(fraction - unity) <= tolerance
          if (good) continue
          if (pictures) {
            mkdirSync(pictures, { recursive: true })
            writeFileSync(join(pictures, `${label}-unity.png`), Buffer.from(reference, 'base64'))
            writeFileSync(join(pictures, `${label}-${name}.png`), Buffer.from(image, 'base64'))
            // The difference picture marks each pixel that is more than 8 levels off.
            const difference = await page.evaluate(async ([a, b]) => {
              async function pixels(s) {
                const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob())
                const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')
                context.drawImage(bitmap, 0, 0)
                return context.getImageData(0, 0, bitmap.width, bitmap.height)
              }
              const x = await pixels(a), y = await pixels(b)
              const canvas = new OffscreenCanvas(x.width, x.height), context = canvas.getContext('2d'), out = context.createImageData(x.width, x.height)
              for (let i = 0, p = 0; i < x.data.length; i += 4, p++) {
                const off = Math.max(Math.abs(x.data[i] - y.data[i]), Math.abs(x.data[i + 1] - y.data[i + 1]), Math.abs(x.data[i + 2] - y.data[i + 2])) > 8
                out.data[p * 4] = off ? 255 : 30
                out.data[p * 4 + 1] = out.data[p * 4 + 2] = 30
                out.data[p * 4 + 3] = 255
              }
              context.putImageData(out, 0, 0)
              const bytes = new Uint8Array(await (await canvas.convertToBlob()).arrayBuffer())
              let binary = ''
              for (const byte of bytes) binary += String.fromCharCode(byte)
              return btoa(binary)
            }, [reference, image])
            writeFileSync(join(pictures, `${label}-${name}-difference.png`), Buffer.from(difference, 'base64'))
          }
          failures.push(command === 'picture'
            ? `${label} ${name}: ${fraction} of the pixels match Unity within 8 levels, less than ${limit}`
            : `${label} ${name}: ${fraction} of the pixels match Unity within 8 levels, the Unity value is ${unity} (below ${limit} and within ${tolerance} of it)`)
        }
      }
    }, prepare)
  }
} finally {
  lock?.stdin.end()
  rmSync(dir, { recursive: true, force: true })
}
if (failures.length) {
  if (pictures) console.log('pictures in', pictures)
  assert.fail(failures.join('\n'))
}
