import assert from 'node:assert/strict'
import { execFileSync, spawnSync, spawn } from 'node:child_process'
import { copyFileSync,mkdirSync,mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

import {once} from "node:events"
let lock
const shipped='test/animation/pictures/assets'
const root = mkdtempSync(join(tmpdir(), 'ua011-rig-')), png = join(root, 'linux.png')
try {
  // The character ships as in a game: from the assets folder, with its clips packed. The crowd size of 1 in
  // threeblood.json makes this one character draw from them.
  mkdirSync(shipped,{recursive:true})
  copyFileSync('.tools/threeblood/examples/stress/assets/mannequin.glb',join(shipped,'mannequin.glb'))
  execFileSync(resolve('tools/web/build'), [resolve('test/animation/pictures')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['test/animation/pictures', join(root, 'linux')], { stdio: 'inherit' })
  for(const file of ['dist/assets/mannequin.glb','linux/assets/mannequin.glb'])
    assert(readFileSync(join(root,file)).includes('THREEBLOOD_packed_animation'),file+' has no packed clips')
  lock=spawn("tools/gpu-lock",["-s","sh","-c","echo ready; cat >/dev/null"])
  await once(lock.stdout,"data")
  console.log({load:loadavg()})
  let minimum=1
  await browser(join(root, 'dist'), async page => {
    for(let i=0;i<7;i++){
      if(i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const run = spawnSync(join(root, 'linux/threeblood-host'), [join(root, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_FRAMES: '12', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      for(let frame=0;frame<12;frame++) {
        await page.evaluate(t=>window.tick(t),i*1000+frame*16)
        if(frame<4) await page.waitForTimeout(40)
      }
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      const reference=readFileSync('test/golden/animation/visual/rig'+i+'.png').toString('base64')
      for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]){
        const match=await page.evaluate(async ([a,b])=>{
          async function pixels(s){
            const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob())
            const ctx=new OffscreenCanvas(640,360).getContext('2d')
            const width=bitmap.height*640/360
            ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,640,360)
            return ctx.getImageData(0,0,640,360).data
          }
          const x=await pixels(a),y=await pixels(b)
          let same=0
          for(let i=0;i<x.length;i+=4)if([0,1,2].every(j=>Math.abs(x[i+j]-y[i+j])<=8))same++
          return same/(640*360)
        },[reference,image])
        console.log(i,name,match)
        minimum=Math.min(minimum,match)
      }
    }
  },async page=>{
    await hook(page)
    await page.addInitScript(()=>{
      const i=Number(sessionStorage.scene||0)
      const instantiate=WebAssembly.instantiate
      WebAssembly.instantiate=async (...args)=>{
        const result=await instantiate(...args)
        const start=result.exports.start
        result.exports.start=(w,h,t,s)=>start(w,h,i*1000,s)
        return result
      }
    })
  })
  assert.ok(minimum>=.99)
}finally{lock?.stdin.end();rmSync(shipped,{recursive:true,force:true});rmSync(root,{recursive:true,force:true})}
