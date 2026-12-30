import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

const root = mkdtempSync(join(tmpdir(), 'ua014-scenes-')), png = join(root, 'linux.png')
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/particles/scenes')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['test/particles/scenes', join(root, 'linux')], { stdio: 'inherit' })
  console.log({load:loadavg()})
  const failures=[]
  await browser(join(root, 'dist'), async page => {
    for (const [i,scene] of ['quads','trail'].entries()) {
      if (i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const run = spawnSync(join(root, 'linux/threeblood-host'), [join(root, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_FRAMES: '3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      const frames=[]
      for (const time of [0,16,32]) frames.push(await page.evaluate(async time=>{
        window.stats.draws=0
        await window.tick(time)
        return window.stats.draws
      },time))
      if(frames.at(-1)!==1) failures.push({scene,draws:frames})
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      const reference=readFileSync('test/golden/particles/'+scene+'.png').toString('base64')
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
        console.log(scene,name,match)
        if(match<.99) failures.push({scene,name,match})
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
  assert.deepEqual(failures,[])
} finally { rmSync(root,{recursive:true,force:true}) }
