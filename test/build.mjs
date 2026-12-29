// The dependency on ThreeBlood works: the smallest app builds for the browser and for Linux, and both draw the background.
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'

const root = mkdtempSync(join(tmpdir(), 'unity-build-')), png = join(root, 'linux.png')
try {
  execFileSync(resolve('tools/web/build'), [resolve('examples/hello')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['examples/hello', join(root, 'linux')], { stdio: 'inherit' })
  const run = spawnSync(join(root, 'linux/threeblood-host'), [join(root, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
    env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: '1', STRESS_FRAMES: '3', STRESS_OUT: png } })
  assert.equal(run.status, 0, run.stderr)
  await browser(join(root, 'dist'), async page => {
    await ready(page)
    for (const time of [0, 16, 32]) await page.evaluate(time => window.tick(time), time)
    const web = (await page.locator('canvas').screenshot()).toString('base64')
    for (const [name, image] of [['browser', web], ['Linux', readFileSync(png).toString('base64')]]) {
      const pixel = await page.evaluate(async image => {
        const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + image)).blob())
        const context = new OffscreenCanvas(1, 1).getContext('2d')
        context.drawImage(bitmap, 0, 0)
        return [...context.getImageData(0, 0, 1, 1).data]
      }, image)
      assert.deepEqual(pixel, [0x31, 0x4d, 0x79, 255], name)
    }
  }, hook)
  console.log('The browser and Linux draw the background color of a Unity camera')
} finally { rmSync(root, { recursive: true, force: true }) }
