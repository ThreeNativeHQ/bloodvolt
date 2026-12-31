// node test/smoke.mjs picture|features   PRD-030: the smoke scene of test/smoke/app at 1280 x 720.
// `picture` compares the browser and Linux pictures with the Unity picture test/golden/smoke/smoke.png:
// 99% of the pixels within 8 levels. `features` removes each feature in turn and checks that the same check fails.
// test/smoke/unity/Smoke.cs draws the Unity picture: the same features, the same numbers, in the same order.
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
const limit = 0.99
const reference = readFileSync('test/golden/smoke/smoke.png').toString('base64')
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
      // The scene reads its mask from the time at its start: 0 draws all, 1 << k removes feature k.
      for (const frame of [0, 1, 2]) await page.evaluate(time => window.tick(time), mask * 1000 + frame * 16)
      // Let the compositor take the frame that the last tick submitted before the screenshot.
      await page.evaluate(() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done))))
      assert.equal(await page.locator('p').textContent(), '', 'the page reported an error')
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      for (const [name, image] of [['browser', web], ['Linux', readFileSync(png).toString('base64')]]) {
        const { fraction, difference } = await page.evaluate(async ([a, b, below]) => {
          async function pixels(s) {
            const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob())
            const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')
            context.drawImage(bitmap, 0, 0)
            return context.getImageData(0, 0, bitmap.width, bitmap.height)
          }
          const x = await pixels(a), y = await pixels(b)
          if (x.width !== y.width || x.height !== y.height) throw Error(`sizes differ: ${x.width}x${x.height} and ${y.width}x${y.height}`)
          let same = 0
          const deltas = new Uint8Array(x.width * x.height)
          for (let i = 0, p = 0; i < x.data.length; i += 4, p++) {
            const delta = deltas[p] = Math.max(Math.abs(x.data[i] - y.data[i]), Math.abs(x.data[i + 1] - y.data[i + 1]), Math.abs(x.data[i + 2] - y.data[i + 2]))
            if (delta <= 8) same++
          }
          const fraction = same / (x.width * x.height)
          // The difference picture marks each pixel that is more than 8 levels off.
          let difference = null
          if (below ? fraction < 0.99 : fraction >= 0.99) {
            const canvas = new OffscreenCanvas(x.width, x.height), context = canvas.getContext('2d'), out = context.createImageData(x.width, x.height)
            for (let p = 0; p < deltas.length; p++) {
              out.data[p * 4] = deltas[p] > 8 ? 255 : 30
              out.data[p * 4 + 1] = out.data[p * 4 + 2] = 30
              out.data[p * 4 + 3] = 255
            }
            context.putImageData(out, 0, 0)
            const bytes = new Uint8Array(await (await canvas.convertToBlob()).arrayBuffer())
            let binary = ''
            for (const byte of bytes) binary += String.fromCharCode(byte)
            difference = btoa(binary)
          }
          return { fraction, difference }
        }, [reference, image, command === 'picture'])
        console.log(label, name, fraction)
        if (difference === null) continue
        if (pictures) {
          mkdirSync(pictures, { recursive: true })
          writeFileSync(join(pictures, `${label}-unity.png`), Buffer.from(reference, 'base64'))
          writeFileSync(join(pictures, `${label}-${name}.png`), Buffer.from(image, 'base64'))
          writeFileSync(join(pictures, `${label}-${name}-difference.png`), Buffer.from(difference, 'base64'))
        }
        failures.push(`${label} ${name}: ${fraction} of the pixels match Unity within 8 levels, ${command === 'picture' ? 'less than' : 'at least'} ${limit}`)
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
        result.exports.start = (w, h, t, s) => start(w, h, mask * 1000, s)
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
