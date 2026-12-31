// node test/smoke.mjs picture|features   PRD-030: the smoke scene of test/smoke/app at 1280 x 720.
// `picture` compares the browser and Linux pictures with the Unity picture test/golden/smoke/smoke.png:
// 99% of the pixels within 8 levels. `features` removes each feature in turn: the same check must fail, and the
// fraction of the picture that still matches must be within 0.02 of the Unity value of test/golden/smoke/values.json.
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
if (!['picture', 'features'].includes(command)) {
  console.error('usage: node test/smoke.mjs picture|features')
  process.exit(2)
}

// The features of the scene, one bit each: the same list as Smoke.cs. The scene removes feature k with mask 1 << k.
const features = ['Floor', 'MetalBall', 'GlassBox', 'Board', 'Line', 'Sun', 'PointLamp', 'SpotLamp', 'Sky', 'Warden', 'Boxes', 'Particles']
const limit = 0.99, tolerance = 0.02
const reference = readFileSync('test/golden/smoke/smoke.png').toString('base64')
const without = JSON.parse(readFileSync('test/golden/smoke/values.json'))
const pictures = process.env.SMOKE_PICTURES
const failures = []
const dir = mkdtempSync(join(tmpdir(), 'ci030-smoke-')), png = join(dir, 'linux.png'), app = join(dir, 'app')
let lock
try {
  // The warden is the one of the sample game: the glb ships in the app and the fbx made from it is in the Unity case.
  cpSync('test/smoke/app', app, { recursive: true })
  mkdirSync(join(app, 'assets/Resources/models'), { recursive: true })
  cpSync('examples/game/assets/Resources/models/warden.glb', join(app, 'assets/Resources/models/warden.glb'))
  execFileSync(resolve('tools/web/build'), [app], { cwd: dir, stdio: 'inherit' })
  execFileSync('tools/native/build', [app, join(dir, 'linux')], { stdio: 'inherit' })
  lock = spawn('tools/gpu-lock', ['-s', 'sh', '-c', 'echo ready; cat >/dev/null'])
  await once(lock.stdout, 'data')
  console.log({ load: loadavg() })
  await browser(join(dir, 'dist'), async page => {
    for (const mask of command === 'picture' ? [0] : features.map((_, bit) => 1 << bit)) {
      const label = mask ? 'without-' + features[Math.log2(mask)] : 'smoke'
      await page.evaluate(mask => sessionStorage.mask = mask, mask)
      await page.reload()
      const run = spawnSync(join(dir, 'linux/threeblood-host'), [join(dir, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(mask), STRESS_FRAMES: '3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      // The warden model is a Resource: the app asks for it in its first frame, the host fetches it and pushes the
      // bytes into the next frame, which builds the scene and draws it. Wait for the body of the response, then
      // draw three frames; the scene reads its mask from the time at its start, so all three stay in its window.
      const model = page.waitForResponse(response => response.url().endsWith('/assets/Resources/models/warden.glb'))
      await page.evaluate(time => window.tick(time), mask * 1000)
      await (await model).finished()
      for (const frame of [1, 2, 3]) await page.evaluate(time => window.tick(time), mask * 1000 + frame * 16)
      // The tick returned after the GPU work of its frame; the app must have drawn the scene, not an empty canvas.
      assert.ok(await page.evaluate(() => window.objects) > 0, `${label}: the app drew nothing`)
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
        const unity = without['without' + mask]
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
  }, async page => {
    await hook(page)
    await page.addInitScript(() => {
      const mask = Number(sessionStorage.mask || 0)
      const instantiate = WebAssembly.instantiate
      WebAssembly.instantiate = async (...args) => {
        const result = await instantiate(...args)
        const start = result.exports.start
        result.exports.start = (w, h, t) => start(w, h, mask * 1000)
        return result
      }
    })
  })
} finally {
  lock?.stdin.end()
  rmSync(dir, { recursive: true, force: true })
}
if (failures.length) {
  if (pictures) console.log('pictures in', pictures)
  assert.fail(failures.join('\n'))
}
