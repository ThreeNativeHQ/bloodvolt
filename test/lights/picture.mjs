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
  let minimum=1, textures25=0, web25='', pipelines25=0
  await browser(join(root, 'dist'), async page => {
    for(const i of [...Array.from({length:25},(_,k)=>k),25,37,38,39,40,48,49,50,63,64,65]){
      if(i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const run = spawnSync(join(root, 'linux/threeblood-host'), [], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_FRAMES: '3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      const frames=[]
      // Scene 48 turns the sun one time for each frame, 100 times, and comes back to the sun of scene 25.
      for (const time of (i===48||i===50?Array.from({length:103},(_,k)=>k*16):[0,16,32])) frames.push(await page.evaluate(async time=>{
        window.stats.draws=0
        await window.tick(time)
        return window.stats.draws
      },time))
      const shadow=(i>=8&&i<=10)||i===16
      // Two of the four cascades have a visible surface. The others are not drawn (ThreeBlood 1.5).
      if(shadow&&i!==16)assert.deepEqual(frames,[8,2,2],'Two casters and two surfaces, then only the surfaces')
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      const textures=await page.evaluate(()=>window.stats.textures)
      const pipelines=await page.evaluate(()=>window.stats.pipelines)
      if(i===25||i===49) {
        // PRD-031 round 2: the ball pictures 25 to 36 and 41 to 47 left the test (Unity's reflection of a
        // player or editor is a fixed default cubemap, not the sky); scene 25 is only the start of scene 48.
        textures25=textures; web25=web; pipelines25=pipelines
        console.log(i,'browser',{textures})
        continue
      }
      if(i===48||i===50) {
        // PRD-031 review 1: the sun turned 100 times with a render each time. One cubemap, the picture of scene 25.
        assert.equal(textures,textures25,'100 sun turns of scene '+i+' made more textures than the still sun')
        assert.equal(pipelines,pipelines25,'100 sun turns of scene '+i+' made more pipelines than the still sun')
        const differ=await page.evaluate(async ([a,b,w,h])=>{
          async function pixels(s){
            const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob())
            const ctx=new OffscreenCanvas(w,h).getContext('2d')
            const width=bitmap.height*w/h
            ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,w,h)
            return ctx.getImageData(0,0,w,h).data
          }
          const x=await pixels(a),y=await pixels(b)
          let worst=0
          for(let k=0;k<x.length;k+=4)for(let j=0;j<3;j++)worst=Math.max(worst,Math.abs(x[k+j]-y[k+j]))
          return worst
        },[web25,web,640,360])
        assert.ok(differ<=2,'scene '+i+' after 100 sun turns differs from the still sun by '+differ+' levels')
        console.log(i,'browser',{textures,pipelines,differ})
        continue
      }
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
          const level=(at,data)=>[data[at],data[at+1],data[at+2]]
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
          // PRD-031 AC-1: the near floor at (640,650) of the 1280x720 picture.
          let floor=0
          if(scene===24){
            const at=4*(325*w+320)
            for(let j=0;j<3;j++)floor=Math.max(floor,Math.abs(x[at+j]-y[at+j]))
          }
          // PRD-031 AC-3 probe: four quads in mode 2 and 3 over a background of 0.5.
          let quads=0
          if(scene===40){
            for(const [px,py] of [[104,180],[248,180],[392,180],[536,180],[320,180]])for(let j=0;j<3;j++)quads=Math.max(quads,Math.abs(x[4*(py*w+px)+j]-y[4*(py*w+px)+j]))
          }
          // PRD-031 AC-3: the glass at (380,330) of the 1280x720 picture.
          let point=null
          if(scene===37){
            const at=4*(165*w+190)
            point={golden:level(at,x),capture:level(at,y)}
          }
          return {fraction:same/(w*h),displacement,peak,floor,point,quads}
        },[reference,image,640,360,shadow,i])
        console.log(i,name,match)
        assert.ok(match.displacement<=2)
        assert.ok(match.peak<=2)
        if(i===24)assert.ok(match.floor<=2,'AC-1 near floor differs '+match.floor+' levels')
        if(i===37)assert.ok([0,1,2].every(j=>Math.abs(match.point.golden[j]-match.point.capture[j])<=8),'AC-3 glass '+match.point.capture+' against '+match.point.golden)
        if(i===40)assert.ok(match.quads<=8,'AC-3 premultiplied quads differ '+match.quads+' levels')
        minimum=Math.min(minimum,match.fraction)
        // PRD-031 AC-2: 2% of the 5,501 pixels of the ball.
        if(i===63)assert.ok((1-match.fraction)*640*360<=110,'AC-2 ball without a sky differs on '+Math.round((1-match.fraction)*640*360)+' pixels')
        if(i===38||i===39)assert.ok(match.fraction>=.998,'AC-4 picture differs on '+((1-match.fraction)*100).toFixed(3)+'%')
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
