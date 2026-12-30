// The command buffers of a light, compared with Unity 6000.7: the list, and the pixel of a floor inside a shadow that a
// clear removes. test/light-events/unity/ makes the calls in Unity and test/light-events/app/ in a browser.
// A color byte may differ by 4.
//   node test/light-events.mjs
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'

process.chdir(new URL('..', import.meta.url).pathname)
const unity = JSON.parse(readFileSync('test/golden/light-events/values.json'))
// The 15 pictures in the order of the Unity case: its keys before "names", then the one of the async form.
const looks = [...Object.keys(unity).slice(0, Object.keys(unity).indexOf('names')), 'async.look']
const pixels = looks.flatMap(key => unity[key].split(' ').map(Number))
const list = [...unity.names.map((n, i) => +(n === ['other', 'clear'][i])), ...unity.counts, unity['async.clear'], ...unity.values]

const root = mkdtempSync(join(tmpdir(), 'ua008b-light-events-'))
let ours, listed
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/light-events/app')], { cwd: root, stdio: 'inherit' })
  await browser(join(root, 'dist'), async page => {
    await ready(page)
    ours = []
    let time = 0
    for (const key of looks) {
      for (let i = 0; i < 6; i++) await page.evaluate(time => window.tick(time), time += 16)
      // The places (44, 32) and (8, 8) of the 64 by 64 picture of Unity, which counts from the bottom.
      const picture = (await page.locator('canvas').screenshot()).toString('base64')
      ours.push(...await page.evaluate(async picture => {
        const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + picture)).blob())
        const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')
        context.drawImage(bitmap, 0, 0)
        return [[44, 32], [8, 8]].map(([x, y]) => context.getImageData(Math.floor((x + 0.5) / 64 * bitmap.width), Math.floor((63.5 - y) / 64 * bitmap.height), 1, 1).data[0])
      }, picture))
    }
    listed = await page.evaluate(() => {
      const memory = new Float32Array(window.wasm.memory.buffer)
      const mark = memory.findIndex((v, i) => v === -1234567.5 && memory[i + 1] === 7654321)
      return mark < 0 ? [] : Array.from(memory.subarray(mark + 2, mark + 68))
    })
  }, async page => {
    await page.setViewportSize({ width: 256, height: 256 })
    await hook(page)
  })
} finally { rmSync(root, { recursive: true, force: true }) }

assert.equal(pixels.length, 30)
assert.deepEqual(list.flatMap((v, i) => listed[30 + i] === v ? [] : [`list number ${i}: ${listed[30 + i]}, Unity ${v}`]), [])
assert.deepEqual(pixels.flatMap((v, i) => Math.abs(ours[i] - v) <= 4 ? [] : [`${looks[i >> 1]} ${i % 2 ? 'beside' : 'in the shadow'}: ${ours[i]}, Unity ${v}`]), [])
console.log(`Unity matched ${list.length} list values and ${pixels.length} pixels`)
