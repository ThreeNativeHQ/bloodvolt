// node web.mjs <dist> <case number> <out.json> [seconds] [picture.png]   Runs one case of main.blood in Chromium
// from the build of tools/web/build, with no vsync and no frame limit, and writes its times. `main` is the time of
// the page's frame callback: the step, the app's frame and the GPU command submission. `script` is the step.
import { chromium } from 'playwright'
import { createServer } from 'node:http'
import { readFile, writeFile } from 'node:fs/promises'
import { resolve, sep } from 'node:path'
import { once } from 'node:events'

const [dist, kind, out, seconds = '5', picture] = process.argv.slice(2)
const types = { wasm: 'application/wasm', html: 'text/html', js: 'text/javascript' }
// Cross-origin isolation gives performance.now() its 5 µs steps.
const server = createServer(async (request, response) => {
  response.setHeader('Cross-Origin-Opener-Policy', 'same-origin')
  response.setHeader('Cross-Origin-Embedder-Policy', 'require-corp')
  const path = request.url.split('?')[0]
  const file = resolve(dist, '.' + (path === '/' ? '/index.html' : path))
  try {
    if (!file.startsWith(resolve(dist) + sep)) throw Error()
    const data = await readFile(file)
    response.writeHead(200, { 'Content-Type': types[file.split('.').pop()] ?? 'application/octet-stream' }).end(data)
  } catch {
    response.writeHead(404).end()
  }
}).listen(0, '127.0.0.1')
await once(server, 'listening')

let chrome
try {
  chrome = await chromium.launch({ args: ['--enable-unsafe-webgpu', '--use-angle=vulkan', '--enable-features=Vulkan',
    '--disable-gpu-vsync', '--disable-frame-rate-limit'] })
  const page = await chrome.newPage({ viewport: { width: 1280, height: 720 } })
  const errors = []
  page.on('pageerror', error => errors.push(error.message))
  await page.addInitScript(({ kind, seconds, still }) => {
    const BOXES = 4, STEPS = 500
    let wasm, measuring = false, count = 0, start = 0, last = 0
    const frames = [], script = [], main = []
    const stat = values => {
      if (!values.length) return null
      values.sort((a, b) => a - b)
      return { p50: values[Math.floor(values.length * 0.5)], p95: values[Math.floor(values.length * 0.95)] }
    }
    const instantiate = WebAssembly.instantiate
    WebAssembly.instantiate = async (...args) => {
      const instance = await instantiate(...args)
      wasm = instance.exports ?? instance.instance.exports
      const wrapped = { ...wasm }
      // A picture is at 10 s: that time goes into start and into each frame.
      wrapped.start = (width, height, time, scale) => {
        const app = wasm.start(width, height, still ? 10000 : time, scale)
        wasm.bench_build(kind)
        return app
      }
      if (still) wrapped.frame = (app, time, ...rest) => wasm.frame(app, 10000, ...rest)
      return instance.exports ? { exports: wrapped } : { ...instance, instance: { exports: wrapped } }
    }
    const request = window.requestAnimationFrame.bind(window)
    window.requestAnimationFrame = callback => {
      if (callback.name !== 'tick' || still) return request(callback)
      return request(async function tick(time) {
        if (window.row) return
        const now = performance.now(), delta = now - last
        last = now
        // Warm up: pipelines, caches and the first frames of the scene are not measured.
        if (!measuring && now >= 3000 && count >= 100) { measuring = true; start = now }
        else if (measuring) frames.push(delta)
        if (measuring && (kind === BOXES ? script.length >= STEPS : now - start >= seconds * 1000 && frames.length >= 300)) {
          const elapsed = now - start
          window.row = { frames: frames.length, fps: 1000 * frames.length / elapsed, frame: stat(frames), script: stat(script),
            main: stat(main), render: null, gpu: null, screen: innerWidth + 'x' + innerHeight,
            values: [0, 1, 2, 3, 4, 5].map(i => wasm.bench_value(i)) }
          return
        }
        const stepped = wasm && (measuring || kind !== BOXES)
        const before = performance.now()
        if (stepped) wasm.bench_step()
        const between = performance.now()
        await callback(time)
        count++
        if (measuring) {
          if (stepped) script.push(between - before)
          main.push(performance.now() - before)
        }
      })
    }
  }, { kind: Number(kind), seconds: Number(seconds), still: Boolean(picture) })
  await page.goto(`http://127.0.0.1:${server.address().port}/`)
  const failed = async () => errors[0] ?? await page.locator('p').textContent()
  if (picture) {
    await page.waitForTimeout(3000)
    if (await failed()) throw Error(await failed())
    await page.locator('canvas').screenshot({ path: picture })
    await writeFile(out, '{}')
  } else {
    await page.waitForFunction(() => window.row || document.querySelector('p').textContent, null, { polling: 100, timeout: 90000 })
    if (await failed()) throw Error(await failed())
    const row = await page.evaluate(() => window.row)
    row.graphics = await page.evaluate(async () => {
      const { info } = await navigator.gpu.requestAdapter()
      return `Chromium ${info.vendor} ${info.architecture}`
    })
    await writeFile(out, JSON.stringify(row))
  }
} finally {
  await chrome?.close()
  server.close()
}
