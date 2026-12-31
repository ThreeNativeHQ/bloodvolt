// AC-3: pictures of canvases against Unity, 99% of the pixels within 8 levels.
// AC-4: a still canvas uploads nothing after its first frames (scene 8).
import assert from 'node:assert/strict'
import { execFileSync, spawnSync, spawn } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'
import {once} from 'node:events'

let lock
const root=mkdtempSync(join(tmpdir(),'ua016-scenes-'))
try {
  execFileSync(resolve('tools/web/build'),[resolve('test/canvas/scenes')],{cwd:root,stdio:'inherit'})
  execFileSync('tools/native/build',['test/canvas/scenes',join(root,'linux')],{stdio:'inherit'})
  lock=spawn('tools/gpu-lock',['-s','sh','-c','echo ready; cat >/dev/null'])
  await once(lock.stdout,'data')
  console.log({load:loadavg()})
  let minimum=1
  await browser(join(root,'dist'), async page => {
    for(let i=0;i<29;i++) {
      if(i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      if(i!==8) {
        const png=join(root,'linux'+i+'.png')
        const run=spawnSync(join(root,'linux/threeblood-host'),[],{encoding:'utf8',timeout:60000,
          env:{...process.env,STRESS_MODE:'capture',STRESS_FREEZE:String(i),STRESS_FRAMES:'3',STRESS_OUT:png}})
        assert.equal(run.status,0,run.stderr)
        await ready(page)
        for(const time of [0,16,32]) await page.evaluate(async time=>{await window.tick(time)},time)
        const web=(await page.locator('canvas').screenshot()).toString('base64')
        if(i===14) {
          // World to overlay between frames. An overlay canvas draws on the screen, not in a camera target, so
          // Unity cannot write this picture: the yellow piece lands at pixel (50..349, 470..669) (bottom left).
          for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]) {
            const box=await page.evaluate(async ([image,w,h])=>{
              const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+image)).blob())
              const ctx=new OffscreenCanvas(w,h).getContext('2d')
              const width=bitmap.height*w/h
              ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,w,h)
              const d=ctx.getImageData(0,0,w,h).data
              const bg=[d[0],d[1],d[2]]
              let count=0,minX=w,minY=h,maxX=-1,maxY=-1,yellow=0
              for(let y=0;y<h;y++) for(let x=0;x<w;x++) {
                const k=(y*w+x)*4
                if(Math.abs(d[k]-bg[0])>4||Math.abs(d[k+1]-bg[1])>4||Math.abs(d[k+2]-bg[2])>4) {
                  count++; if(x<minX)minX=x; if(y<minY)minY=y; if(x>maxX)maxX=x; if(y>maxY)maxY=y
                  if(Math.abs(d[k]-240)<=8&&Math.abs(d[k+1]-200)<=8&&Math.abs(d[k+2]-60)<=8) yellow++
                }
              }
              return [count,minX,minY,maxX,maxY,yellow]
            },[image,1280,720])
            console.log(14,name,box)
            assert.deepEqual(box,[60000,50,470,349,669,60000],'scene 14 '+name)
          }
        } else {
        const reference=readFileSync('test/golden/canvas/scene'+i+'.png').toString('base64')
        for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]) {
          const match=await page.evaluate(async ([a,b,w,h])=>{
            async function pixels(s) {
              const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob())
              const ctx=new OffscreenCanvas(w,h).getContext('2d')
              const width=bitmap.height*w/h
              ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,w,h)
              return ctx.getImageData(0,0,w,h).data
            }
            const x=await pixels(a),y=await pixels(b)
            let same=0
            for(let k=0;k<x.length;k+=4) if([0,1,2].every(j=>Math.abs(x[k+j]-y[k+j])<=8)) same++
            return same/(w*h)
          },[reference,image,1280,720])
          console.log(i,name,match)
          minimum=Math.min(minimum,match)
        }
        }
      } else {
        // Scene 8: a canvas that does not change. After the first frames, no buffer and no byte is uploaded again.
        await ready(page)
        // Five frames to draw and upload everything, then five frames with the canvas as it is.
        for(let k=0;k<5;k++) await page.evaluate(async time=>{await window.tick(time)},8000+k*16)
        const frames=[]
        for(let k=5;k<10;k++) {
          frames.push(await page.evaluate(async time=>{
            const before={bytes:window.stats.uploadBytes,buffers:window.stats.buffers}
            window.stats.draws=0
            await window.tick(time)
            return {bytes:window.stats.uploadBytes-before.bytes,buffers:window.stats.buffers-before.buffers,draws:window.stats.draws}
          },8000+k*16))
        }
        console.log('still canvas frames',frames)
        for(const frame of frames) {
          assert.equal(frame.bytes,0,'a still canvas uploads nothing')
          assert.equal(frame.buffers,0,'a still canvas makes no new buffer')
          assert.ok(frame.draws>0,'the canvas is drawn')
        }
      }
    }
    // Scene 29: 1000 sprites with 1000 orders and one texture draw as one sprite batch.
    await page.evaluate(()=>sessionStorage.scene=29)
    await page.reload()
    await ready(page)
    for(const time of [0,16,32]) await page.evaluate(async time=>{await window.tick(time)},time)
    const sprite=await page.evaluate(async time=>{
      const calls=[]
      const proto=GPURenderPassEncoder.prototype
      for(const name of ['draw','drawIndexed']) {
        const f=proto[name]
        if(f) proto[name]=function(...args){calls.push([name,args[0],args[1]]); return f.apply(this,args)}
      }
      window.stats.draws=0
      await window.tick(time)
      return {draws:window.stats.draws,calls}
    },48)
    const batches=sprite.calls.filter(c=>c[0]==='drawIndexed'&&c[1]>3).length
    console.log('1000 sprites',sprite.draws,'draws,',batches,'sprite batch')
    assert.equal(batches,1,'1000 sprites with 1000 orders and one texture give one sprite draw')
    // Scene 31: no sprite changes, but a quad with an order between them appears. The shared draw must split.
    await page.evaluate(()=>sessionStorage.scene=31)
    await page.reload()
    await ready(page)
    const split=await page.evaluate(async ()=>{
      const counts=[]
      const f=GPURenderPassEncoder.prototype.drawIndexed
      let calls=[]
      GPURenderPassEncoder.prototype.drawIndexed=function(...args){calls.push(args[0]); return f.apply(this,args)}
      for(let k=0;k<10;k++) { calls=[]; await window.tick(31000+k*16); counts.push(calls.filter(n=>n===12).length) }
      return counts
    })
    console.log('two sprites in one draw, for each frame',split)
    assert.equal(split[2],1,'two sprites of order 1 and 3 share one draw')
    assert.equal(split[9],0,'a quad of order 2 splits the draw')
    // Scene 30: moving a SpriteMask for 100 frames makes no new pipeline. (The material count is checked in review.blood.)
    await page.evaluate(()=>sessionStorage.scene=30)
    await page.reload()
    await ready(page)
    for(let k=0;k<5;k++) await page.evaluate(async time=>{await window.tick(time)},30000+k*16)
    const beforeMask=await page.evaluate(()=>window.stats.pipelines)
    for(let k=0;k<100;k++) await page.evaluate(async time=>{await window.tick(time)},30000+(5+k)*16)
    const afterMask=await page.evaluate(()=>window.stats.pipelines)
    console.log('moving mask pipelines',beforeMask,afterMask)
    assert.ok(beforeMask>0,'the masked sprite compiled a pipeline')
    assert.equal(afterMask,beforeMask,'a moving mask makes no new pipeline')
  }, async page => {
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
  assert.ok(minimum>=.99,'worst picture '+minimum)
} finally { lock?.stdin.end(); rmSync(root,{recursive:true,force:true}) }
