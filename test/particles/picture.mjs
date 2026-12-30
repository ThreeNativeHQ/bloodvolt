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
    const controls=new Map()
    for (const [i,scene] of ['quads','trail','sheet','Stretch','HorizontalBillboard','VerticalBillboard','Mesh','twoMaterials','lamps','meshChoice','lampScale','more/activeSpace','more/rawSpace','more/insideMask','more/outsideMask','finish/near','finish/far','finish/still','finish/moving','finish/ordinary','finish/instanced','finish/groupsTrue','probe/quad-1','probe/quad0','probe/quad0.5','probe/quad1','probe/quad5'].entries()) {
      if(process.argv.length>2 && !process.argv.slice(2).includes(scene) && !(i===22 && process.argv.some(arg=>arg.startsWith('probe/')))) continue
      if (i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const run = spawnSync(join(root, 'linux/threeblood-host'), [join(root, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_STEP: i>=17?'16':'0', STRESS_FRAMES: '3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      // Transparent sprites also use a full-screen compositing pass. Count the indexed quads separately.
      if(i>=11) await page.evaluate(()=>{
        const draw=GPURenderPassEncoder.prototype.drawIndexed
        GPURenderPassEncoder.prototype.drawIndexed=function(...args){
          if(args[0]===6) window.stats.quads++
          if(args[0]===36 && args[1]===2) window.stats.cubes++
          return draw.apply(this,args)
        }
      })
      const frames=[]
      for (const time of [0,16,32]) frames.push(await page.evaluate(async time=>{
        window.stats.draws=0
        window.stats.quads=0
        window.stats.cubes=0
        await window.tick(time)
        return [window.stats.draws,window.stats.quads,window.stats.cubes]
      },time))
      // scenes/main.blood sets maskInteraction on the same red quad. With no SpriteMask, only Outside draws it.
      const draws=i===15||i===16||i===21?2:scene==='more/insideMask'?0:(scene==='twoMaterials'||scene==='meshChoice')?2:1
      if(i<22 && frames.at(-1)[i===19||i===20?2:i>=11?1:0]!==draws) failures.push({scene,draws:frames})
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      const reference=readFileSync('test/golden/particles/'+scene+'.png').toString('base64')
      for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]){
        if(i===22) { controls.set(name,[reference,image]);continue }
        const [match,green,samples]=await page.evaluate(async ([a,b,w,h,control])=>{
          async function pixels(s){
            const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob())
            const ctx=new OffscreenCanvas(w,h).getContext('2d')
            const width=bitmap.height*w/h
            ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,w,h)
            return ctx.getImageData(0,0,w,h).data
          }
          const x=await pixels(a),y=await pixels(b)
          // Compare shadow coverage against the same scene with casting disabled.
          if(control) {
            const [u,v]=await Promise.all(control.map(pixels))
            let same=0,unity=0,player=0
            for(let i=0;i<x.length;i+=4) {
              const a=u[i]-x[i]>8,b=v[i]-y[i]>8
              if(a===b) same++
              if(a) unity++
              if(b) player++
            }
            return [same/(w*h),0,[unity,player]]
          }
          let same=0,green=0
          for(let i=0;i<x.length;i+=4)if([0,1,2].every(j=>Math.abs(x[i+j]-y[i+j])<=8))same++
          for(let i=0;i<y.length;i+=4) if(y[i+1]>240 && y[i]<12 && y[i+2]<12) green++
          return [same/(w*h),green,[x,y].map(data=>[380,640,820].map(col=>Array.from(data.slice((360*w+col)*4,(360*w+col)*4+3))))]
        },[reference,image,1280,720,controls.get(name)])
        console.log(scene,name,match)
        if(i>22) {
          console.log('shadow pixels',samples)
          assert.equal(samples[0]>0,i===23)
          assert.equal(samples[1]>0,i===23,name+' ParticleSystemRenderer.shadowBias '+scene)
        }
        if(scene==='lamps'||scene==='lampScale') {
          // scenes/main.blood sets lights.enabled with ratio 1. Three particles share
          // one point light template, capped at two by maxLights. The wall measures
          // range with sizeAffectsRange, intensity with alphaAffectsIntensity,
          // and the orange tint from useParticleColor.
          const [unity,actual]=samples
          // lampScale halves ratio with useRandomDistribution disabled and changes
          // rangeMultiplier and intensityMultiplier. Four particles light two points.
          if(scene==='lamps') assert.ok(unity[2][0]>240 && unity[2][1]>120 && unity[2][2]===0)
          else assert.ok(unity[2][0]>10 && unity[2][0]<240 && unity[2][2]===0)
          for (const [i,rgb] of actual.entries()) {
            assert.ok(rgb.every((v,j)=>Math.abs(v-unity[i][j])<=8),name+' particle light falloff and tint')
          }
        }
        if(scene==='finish/near'||scene==='finish/far') assert.deepEqual(samples[1][1],samples[0][1],name+' sortingFudge front color')
        if(scene==='finish/moving') assert.ok(match>=.99,name+' cameraVelocityScale with upward camera motion')
        if(scene==='finish/instanced') assert.equal(frames.at(-1)[2],1,name+' enableGPUInstancing draws two cubes together')
        if(match<.99) failures.push({scene,name,match})
        if(scene==='twoMaterials') assert.ok(green>20000,name+' ParticleSystemRenderer.trailMaterial must produce a green trail')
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
