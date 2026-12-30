// ReflectionProbe.BlendCubemap, RenderProbe into a texture and realtimeTexture, compared with Unity 6000.7.
// test/probes/unity/ makes the calls in Unity and test/probes/app/ in a browser. A colour byte may differ by 2.
//   node test/probes.mjs
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'

process.chdir(new URL('..', import.meta.url).pathname)
const unity = Object.entries(JSON.parse(readFileSync('test/golden/probes/values.json')))
// A number for each boolean and three for each colour.
const want = unity.flatMap(([key, value]) => (typeof value === 'boolean' ? [+value] : value.split(' ').map(Number)).map(v => [key, v]))
const root = mkdtempSync(join(tmpdir(), 'ua007-probes-'))
let ours
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/probes/app')], { cwd: root, stdio: 'inherit' })
  await browser(join(root, 'dist'), async page => {
    await ready(page)
    for (let i = 0; i < 60; i++) await page.evaluate(time => window.tick(time), i * 16)
    ours = await page.evaluate(n => {
      const memory = new Float32Array(window.wasm.memory.buffer)
      const mark = memory.findIndex((v, i) => v === -1234567.5 && memory[i + 1] === 7654321)
      return mark < 0 ? [] : Array.from(memory.subarray(mark + 2, mark + 2 + n))
    }, want.length)
  }, hook)
} finally { rmSync(root, { recursive: true, force: true }) }

assert.deepEqual(want.flatMap(([key, v], i) => (typeof unity.find(e => e[0] === key)[1] === 'boolean' ? ours[i] === v : Math.abs(ours[i] - v) <= 2) ? [] : [`${key} (number ${i}): ${ours[i]}, Unity ${v}`]), [])
assert.equal(want.length, 18)
console.log(`Unity matched ${unity.length} results`)
