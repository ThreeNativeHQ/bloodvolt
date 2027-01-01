// The dependency on ThreeBlood works: the smallest app builds for the browser and for Linux, and both draw the background.
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from './reference/browser.mjs'
import { hook, ready } from './reference/gpu.mjs'

const root = mkdtempSync(join(tmpdir(), 'unity-build-')), png = join(root, 'linux.png')
try {
  // Exercise physics in both players without changing the reference image.
  const app=join(root,'hello'), main=join(app,'main.blood')
  cpSync('examples/hello',app,{recursive:true})
  // The copy is outside the repository, so the build needs the files of the project.
  execFileSync(resolve('tools/cli/engine'),['init'],{cwd:app,stdio:'inherit'})
  writeFileSync(main,readFileSync(main,'utf8').replace('RuntimeInitializeOnLoadMethod() {}',`RuntimeInitializeOnLoadMethod() {
    RenderSettings.skybox = Material {}
    let g=GameObject.new()
    let _=g.AddComponent<BoxCollider>()
    let _=g.AddComponent<Rigidbody>()
}`))
  execFileSync(resolve('tools/web/build'), [app], { cwd: root, stdio: 'inherit' })
  const module=new WebAssembly.Module(readFileSync(join(root,'dist/app.wasm')))
  assert.deepEqual(WebAssembly.Module.imports(module),[{module:'env',name:'memory',kind:'memory'}])
  execFileSync('tools/native/build', [app, join(root, 'linux')], { stdio: 'inherit' })
  const run = spawnSync(join(root, 'linux/threeblood-host'), [], { encoding: 'utf8', timeout: 60000,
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
