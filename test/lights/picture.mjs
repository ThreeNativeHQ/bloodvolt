import assert from 'node:assert/strict'
import { execFileSync, spawnSync, spawn } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

import {once} from "node:events"
let lock
const root = mkdtempSync(join(tmpdir(), 'ua007-scenes-')), png = join(root, 'linux.png')
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/lights/scenes')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['test/lights/scenes', join(root, 'linux')], { stdio: 'inherit' })
  lock=spawn("tools/gpu-lock",["-s","sh","-c","echo ready; cat >/dev/null"])
  await once(lock.stdout,"data")
  console.log({load:loadavg()})
  let minimum=1
  await browser(join(root, 'dist'), async page => {
    for(let i=0;i<24;i++){
      if(i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const run = spawnSync(join(root, 'linux/threeblood-host'), [], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_FRAMES: '3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      const frames=[]
      for (const time of [0,16,32]) frames.push(await page.evaluate(async time=>{
        window.stats.draws=0
        await window.tick(time)
        return window.stats.draws
      },time))
      const shadow=(i>=8&&i<=10)||i===16
      // Two of the four cascades have a visible surface. The others are not drawn (ThreeBlood 1.5).
      if(shadow&&i!==16)assert.deepEqual(frames,[8,2,2],'Two casters and two surfaces, then only the surfaces')
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      const reference=readFileSync('test/golden/lights/scene'+i+'.png').toString('base64')
      for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]){
        const match=await page.evaluate(async ([a,b,w,h,shadow,scene])=>{
          async function pixels(s){
            const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob())
            const ctx=new OffscreenCanvas(w,h).getContext('2d')
            const width=bitmap.height*w/h
            ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,w,h)
            return ctx.getImageData(0,0,w,h).data
          }
          const x=await pixels(a),y=await pixels(b)
          let same=0
          for(let i=0;i<x.length;i+=4)if([0,1,2].every(j=>Math.abs(x[i+j]-y[i+j])<=8))same++
          // Measure both boundaries across the shadow, including the half-strength case.
          function edges(data,horizontal){
            const pixels=[]
            for(let k=0;k<(horizontal?w:h);k++){
              const index=horizontal?180*w+k:k*w+380
              if(data[index*4]>30 && data[index*4]<120 && data[index*4+2]<80)pixels.push(k)
            }
            return [pixels[0],pixels.at(-1)]
          }
          let displacement=0
          if(shadow)for(const horizontal of [true,false]){
            const a=edges(x,horizontal),b=edges(y,horizontal)
            displacement=Math.max(displacement,Math.abs(a[0]-b[0]),Math.abs(a[1]-b[1]))
          }
          let peak=0
          if(scene===1||scene===2){
            for(let k=0;k<50;k++){
              const at=4*(180*w+320+3*k)
              peak=Math.max(peak,Math.abs(x[at]-y[at]))
            }
          }
          return {fraction:same/(w*h),displacement,peak}
        },[reference,image,640,360,shadow,i])
        console.log(i,name,match)
        assert.ok(match.displacement<=2)
        assert.ok(match.peak<=2)
        minimum=Math.min(minimum,match.fraction)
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
}finally{lock?.stdin.end();rmSync(root,{recursive:true,force:true})}
