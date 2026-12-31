import { chromium } from 'playwright'
import { createServer } from 'node:http'
import { readFile } from 'node:fs/promises'
import { resolve, sep } from 'node:path'
import { once } from 'node:events'

export async function browser(root, run, before) {
  const server = createServer(async (req, res) => {
    res.setHeader("Cross-Origin-Opener-Policy", "same-origin")
    res.setHeader("Cross-Origin-Embedder-Policy", "require-corp")
    if (req.url === '/') return res.writeHead(200, {'Content-Type':'text/html'}).end('<!doctype html>')
    const file = resolve(root, '.' + req.url.split('?')[0])
    try {
      if (!file.startsWith(resolve(root) + sep)) throw Error()
      const data = await readFile(file)
      res.setHeader('Content-Type', file.endsWith('.wasm') ? 'application/wasm' :
        file.endsWith('.html') ? 'text/html' : 'text/javascript')
      res.end(data)
    } catch {
      res.writeHead(404).end()
    }
  }).listen(0, '127.0.0.1')
  await once(server, 'listening')
  let chrome
  try {
    // A machine without a graphics card, such as the CI runner, draws with SwiftShader.
    const soft = !!process.env.STRESS_CPU_ADAPTER
    const args = ['--enable-unsafe-webgpu','--use-angle=' + (soft ? 'swiftshader' : 'vulkan'),'--enable-features=Vulkan']
    const launch = {args}
    if (soft) {
      args.push('--use-webgpu-adapter=swiftshader')
      // The Vulkan driver file of the Linux host loses the canvas of the browser.
      launch.env = Object.fromEntries(Object.entries(process.env).filter(([name]) => name !== 'VK_DRIVER_FILES'))
    }
    chrome = await chromium.launch(launch)
    const page = await chrome.newPage()
    page.on("pageerror", e => console.error(e))
    page.on("console", m => { if (m.type() === "error") console.error(m.text()) })
    await before?.(page)
    await page.goto('http://127.0.0.1:' + server.address().port + (before ? '/index.html' : '/'))
    await run(page)
  } finally {
    await chrome?.close()
    server.close()
  }
}
