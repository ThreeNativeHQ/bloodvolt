import assert from 'node:assert/strict'
import { execFileSync, spawnSync, spawn } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

import {once} from "node:events"
let lock
const root = mkdtempSync(join(tmpdir(), 'ua009-scenes-')), png = join(root, 'linux.png')
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/textures/scenes')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['test/textures/scenes', join(root, 'linux')], { stdio: 'inherit' })
  lock=spawn("tools/gpu-lock",["-s","sh","-c","echo ready; cat >/dev/null"])
  await once(lock.stdout,"data")
  console.log({load:loadavg()})
  let minimum=1, worst=''
  await browser(join(root, 'dist'), async page => {
    for(let i=0;i<=13;i++){
      if(i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const run = spawnSync(join(root, 'linux/threeblood-host'), [join(root, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_FRAMES: i===12 ? '8' : '3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      const frames=[]
      // Scene 12 waits for the GPU to give pixels back, some frames after it asks.
      for (const time of i===12?[0,16,32,48,64,80,96,112]:[0,16,32]) frames.push(await page.evaluate(async time=>{
        window.stats.draws=0
        await window.tick(time)
        if(window.reads?.length) await Promise.all(window.reads.splice(0))
        return window.stats.draws
      },time))
      // Scene 13: 1,000 sprites of one texture.
      if(i===13) {
        console.log(i,'draw calls of 1,000 sprites',frames)
        assert.ok(frames.every(draws=>draws>0&&draws<=4),'at most 4 draw calls')
        continue
      }
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      const reference=readFileSync('test/golden/textures/scene'+i+'.png').toString('base64')
      for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]){
        const match=await page.evaluate(async ([a,b,w,h])=>{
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
          return same/(w*h)
        },[reference,image,1280,720])
        console.log(i,name,match)
        if(match<minimum) worst='scene '+i+' '+name+' '+match
        minimum=Math.min(minimum,match)
      }
    }
  },async page=>{
    await hook(page)
    await page.addInitScript(()=>{
      // Keep the next manual frame behind asynchronous WebGPU readbacks. Scene 12 reads pixels back.
      const map=GPUBuffer.prototype.mapAsync
      window.reads=[]
      GPUBuffer.prototype.mapAsync=function(...args){
        const ready=map.apply(this,args)
        if(args[0]===GPUMapMode.READ) window.reads.push(ready)
        return ready
      }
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
  assert.ok(minimum>=.99,'worst picture '+worst)
}finally{lock?.stdin.end();rmSync(root,{recursive:true,force:true})}
