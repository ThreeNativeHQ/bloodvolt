import assert from 'node:assert/strict'
import { execFileSync, spawnSync, spawn } from 'node:child_process'
import { copyFileSync, mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

import {once} from "node:events"
let lock
const root = mkdtempSync(join(tmpdir(), 'ua006-scenes-')), png = join(root, 'linux.png')
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/render/scenes')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['test/render/scenes', join(root, 'linux')], { stdio: 'inherit' })
  lock=spawn("tools/gpu-lock",["-s","sh","-c","echo ready; cat >/dev/null"])
  await once(lock.stdout,"data")
  console.log({load:loadavg()})
  let minimum=1, worst=''
  await browser(join(root, 'dist'), async page => {
    // SCENES=59,60 draws only those, for work on one part.
    const only=process.env.SCENES?.split(',').map(Number)
    for(let i=0;i<=118;i++){
      if((i>=103 && i<=105) || (i>=110 && i<=115)) continue // Unity-only near plane and particle probes.
      if(only && !only.includes(i)) continue
      {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const readback=i===45||i===52||i===53||i===108
      // The changes of scenes 78 and 81 are in frames 3 and 4.
      const late=i===78 || i===81
      const run = spawnSync(join(root, 'linux/threeblood-host'), [], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_FRAMES: readback?'16':late?'6':'3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      for(const time of (readback?Array.from({length:16},(_,j)=>16*j):late?[0,16,32,48,64,80]:[0,16,32])) {
        await page.evaluate(async time=>{
          await window.tick(time)
          if(window.reads?.length) await Promise.all(window.reads.splice(0))
        },time)
      }
      assert.equal(await page.locator('p').textContent(),'')
      if(i===78) {
        // ThreeBlood also merges equal draws, so this count holds without instancing too. The gain of instancing is CPU time.
        const draws=await page.evaluate(async()=>{ window.draws=0; await window.tick(96); return window.draws })
        console.log(i,'draws',draws)
        assert.ok(draws>0 && draws<=20,'draws '+draws)
      }
      if((i>=54 && i<=58) || i===74) {
        const targets=await page.evaluate(()=>window.targets)
        // The three Unity shadows can look identical even with the wrong tile size.
        if(i<=56 || i===74) assert.ok(targets.some(([w,h])=>w===h && w===(i===54?1024:512)),JSON.stringify(targets))
        else assert.ok(targets.some(([w,h,samples])=>w!==h && samples===4),JSON.stringify(targets))
      }
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      // SHOTS=folder keeps the pictures of the native player, to look at a difference.
      if(process.env.SHOTS) copyFileSync(png,join(process.env.SHOTS,'scene'+i+'.png'))
      const reference=readFileSync('test/golden/render/'+(i===118?'projection/scene118':i>=116?'residency/scene'+i:i>=108?'randomWrite/scene'+i:i===107?'attachments/scene107':i===106?'slices/scene106':i>=90?'qualityEffects/scene'+i:i>=82?'primitives/scene'+i:late?'instancing/scene'+i:i>=79?'realtime/scene'+i:i===77?'qualityDraw/scene77':i>=59?'draw/scene'+i:i>=54?'batching/scene'+i:i===20?'chart':i===28?'viewport/scene28':i===53?'cubemap/scene53':i===52?'compute/scene52':i===47?'cubemap/scene47':i===46?'blit/scene46':i===45?'compute/scene45':i>=36?'immediate/scene'+i:i>=32?'commands/'+['both','one','early','empty'][i-32]:i===31?'submit/scene31':i>=29?'drawing/scene'+i:'scene'+i)+'.png').toString('base64')
      for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]){
        const match=await page.evaluate(async ([a,b,w,h,msaa,instancing])=>{
          async function pixels(s){
            const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob())
            const ctx=new OffscreenCanvas(w,h).getContext('2d')
            const width=bitmap.height*w/h
            ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,w,h)
            return ctx.getImageData(0,0,w,h).data
          }
          const x=await pixels(a),y=await pixels(b)
          if(instancing) {
            // The missing shadow of cube 11 covers less than 1% of the image.
            // Check its projected centre and the neighbouring caster separately.
            for(const xPos of [725,833]) {
              const p=4*(628*w+xPos)
              if(Math.abs(x[p]-y[p])>8) throw Error('Wall at '+xPos+' got '+y[p]+', Unity '+x[p])
            }
          }
          if(msaa) {
            // At 1280 x 720 the first bar begins at x=82.5. Both images must resolve partial coverage.
            const p=4*(360*w+82)
            if(![x[p],y[p]].every(v=>v>0&&v<255)) throw Error('Missing half-covered edge '+x[p]+' vs '+y[p])
          }
          let same=0
          for(let i=0;i<x.length;i+=4)if([0,1,2].every(j=>Math.abs(x[i+j]-y[i+j])<=8))same++
          return same/(w*h)
        },[reference,image,...((i===20||i===57||i===58||i>=59)?[1280,720]:[640,360]),i===57 || i===58,late])
        console.log(i,name,match)
        // SwiftShader resolves the 4x MSAA edges of the 16 bars differently: 0.9833 of the Unity picture for both scenes.
        if(process.env.STRESS_CPU_ADAPTER && name==='browser' && (i===57 || i===58)) { console.log(`skip scene ${i} browser: ${match} of Unity, SwiftShader resolves 4x MSAA in another way`); continue }
        // The two Unity stripe pictures differ on less than 1% of the frame.
        if(i===93 || i===94) assert.ok(match>=.998, "Grazing-angle filtering "+i+" "+name)
        if(match<minimum) worst='scene '+i+' '+name+' '+match
        minimum=Math.min(minimum,match)
      }
    }
  },async page=>{
    await hook(page)
    await page.addInitScript(()=>{
      const i=Number(sessionStorage.scene||0)
      if((i>=54 && i<=58) || i===74) {
        const create=GPUDevice.prototype.createTexture
        window.targets=[]
        GPUDevice.prototype.createTexture=function(...args){
          const t=create.apply(this,args)
          if(t.usage&GPUTextureUsage.RENDER_ATTACHMENT) window.targets.push([t.width,t.height,t.sampleCount])
          return t
        }
      }
      // Keep the next manual frame behind asynchronous WebGPU readbacks. Scene 108 reads a buffer back as well.
      if (i===45 || i===52 || i===53 || i===108) {
        const map=GPUBuffer.prototype.mapAsync
        window.reads=[]
        GPUBuffer.prototype.mapAsync=function(...args){
          const ready=map.apply(this,args)
          if(args[0]===GPUMapMode.READ) window.reads.push(ready)
          return ready
        }
      }
      if(i===78) {
        window.draws=0
        // A retained bundle draws its commands each time a pass executes it.
        const count=(type,name,each)=>{
          const real=type.prototype[name]
          type.prototype[name]=function(...args){ const result=real.apply(this,args); each(this,args,result); return result }
        }
        for(const name of ['draw','drawIndexed','drawIndirect','drawIndexedIndirect']) {
          count(GPURenderPassEncoder,name,()=>window.draws++)
          count(GPURenderBundleEncoder,name,encoder=>encoder.draws=(encoder.draws??0)+1)
        }
        count(GPURenderBundleEncoder,'finish',(encoder,args,bundle)=>bundle.draws=encoder.draws??0)
        count(GPURenderPassEncoder,'executeBundles',(pass,[bundles])=>{ for(const bundle of bundles) window.draws+=bundle.draws??0 })
      }
      const instantiate=WebAssembly.instantiate
      WebAssembly.instantiate=async (...args)=>{
        const result=await instantiate(...args)
        const start=result.exports.start
        result.exports.start=(w,h,t,s)=>start(w,h,i*1000,s)
        return result
      }
    })
  })
  assert.ok(minimum>=.99, 'worst picture '+worst)
}finally{lock?.stdin.end();rmSync(root,{recursive:true,force:true})}
