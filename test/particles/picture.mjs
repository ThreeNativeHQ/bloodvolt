import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { loadavg, tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

// Compares the buffer of the card with the same system on the CPU, for 540 frames of 1/60 s. A checkpoint comes
// back from the card at step 512. Then a script reads both systems.
async function flight(page) {
  const near=(name,a,b)=>{
    let worst=0,miss=0
    a.forEach((v,i)=>{ const e=Math.abs(v-b[i])/(1e-6+Math.abs(b[i])*1e-5); if(!(e<=1)) miss++; worst=Math.max(worst,Number.isNaN(e)?Infinity:e) })
    console.log('flight',name,{values:a.length,miss,worst})
    return miss
  }
  await page.evaluate(()=>{
    const map=GPUBuffer.prototype.mapAsync
    window.reads=0
    GPUBuffer.prototype.mapAsync=function(...args){ if(this.size>=5000*48) window.reads++; return map.apply(this,args) }
  })
  let missed=0
  for(const until of [2,60,300,540]) {
    const {count,actual,expected,indirect}=await page.evaluate(async until=>{
      for(window.flown??=0;window.flown<until;window.flown++) await window.tick(window.flown*1000/60)
      const at=Number(window.app.flightRows())
      const count=new Float32Array(window.app.memory.buffer,at,1)[0]
      const expected=Array.from(new Float32Array(window.app.memory.buffer,at+4,count*8))
      const dest=device.createBuffer({size:count*32,usage:GPUBufferUsage.COPY_DST|GPUBufferUsage.MAP_READ})
      const encoder=device.createCommandEncoder()
      encoder.copyBufferToBuffer(window.rows,0,dest,0,count*32)
      device.queue.submit([encoder.finish()])
      await dest.mapAsync(GPUMapMode.READ)
      return {count,expected,actual:Array.from(new Float32Array(dest.getMappedRange())),indirect:!!window.indirect}
    },until)
    assert.ok(indirect,'missing indirect particle draw')
    assert.ok(count>=30)
    missed+=near('step '+until+', '+count+' particles',actual,expected)
  }
  const read=await page.evaluate(()=>{
    const at=Number(window.app.flightRead())
    const count=new Float32Array(window.app.memory.buffer,at,1)[0]
    return Array.from(new Float32Array(window.app.memory.buffer,at+4,count*18))
  })
  const side=k=>read.filter((v,i)=>Math.floor(i/9)%2===k)
  assert.equal(await page.evaluate(()=>window.reads),1,'one checkpoint')
  missed+=near('script read',side(0),side(1))
  assert.equal(missed,0)
}
const root = mkdtempSync(join(tmpdir(), 'ua014-scenes-')), png = join(root, 'linux.png')
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/particles/scenes')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['test/particles/scenes', join(root, 'linux')], { stdio: 'inherit' })
  console.log({load:loadavg()})
  const failures=[]
  await browser(join(root, 'dist'), async page => {
    const controls=new Map()
    for (const [i,scene] of ['quads','trail','sheet','Stretch','HorizontalBillboard','VerticalBillboard','Mesh','twoMaterials','lamps','meshChoice','lampScale','more/activeSpace','more/rawSpace','more/insideMask','more/outsideMask','finish/near','finish/far','finish/still','finish/moving','finish/ordinary','finish/instanced','finish/groupsTrue','probe/quad-1','probe/quad0','probe/quad0.5','probe/quad1','probe/quad5','flight','turned/instances','turned/card'].entries()) {
      if(process.argv.length>2 && !process.argv.slice(2).includes(scene) && !(i===22 && process.argv.some(arg=>arg.startsWith('probe/'))) && !(i===28 && process.argv.includes('turned/card'))) continue
      if (i) {
        await page.evaluate(i=>sessionStorage.scene=i,i)
        await page.reload()
      }
      const run = scene==='flight'?{status:0}:spawnSync(join(root, 'linux/threeblood-host'), [join(root, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
        env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: String(i), STRESS_STEP: i>=17?'16':'0', STRESS_FRAMES: '3', STRESS_OUT: png } })
      assert.equal(run.status, 0, run.stderr)
      await ready(page)
      if(scene==='quads'||scene==='flight'||scene==='turned/card') await page.evaluate(()=>{
        const draw=GPURenderPassEncoder.prototype.drawIndexedIndirect
        const create=GPUDevice.prototype.createBuffer
        GPUDevice.prototype.createBuffer=function(desc){
          const b=create.call(this,desc)
          if(desc.size===5000*32 && (desc.usage & GPUBufferUsage.STORAGE)) window.rows=b
          if(desc.size===5000*48 && (desc.usage & GPUBufferUsage.STORAGE)) window.state=b
          window.device=this
          return b
        }
        GPURenderPassEncoder.prototype.drawIndexedIndirect=function(...args){
          window.indirect=args[0]
          window.stats.draws++
          return draw.apply(this,args)
        }
      })
      if(scene==='flight') { await flight(page); continue }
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
      if(scene==='quads'){
        const {args,rows,state}=await page.evaluate(async()=>{
          async function read(buffer,length,Type){
            const size=length*4
            const dest=device.createBuffer({size,usage:GPUBufferUsage.COPY_DST|GPUBufferUsage.MAP_READ})
            const encoder=device.createCommandEncoder()
            encoder.copyBufferToBuffer(buffer,0,dest,0,size)
            device.queue.submit([encoder.finish()])
            await dest.mapAsync(GPUMapMode.READ)
            const values=Array.from(new Type(dest.getMappedRange()))
            dest.unmap()
            dest.destroy()
            return values
          }
          if(!window.indirect) throw Error('missing indirect particle draw')
          return {args:await read(indirect,5,Uint32Array),rows:await read(rows,24,Float32Array),state:await read(state,36,Float32Array)}
        })
        assert.deepEqual(args,[6,3,0,0,0])
        for(let i=0;i<3;i++){
          const position=[(i-1)*1.5,(i-1)*0.5,0]
          for(const [actual,expected] of [[rows.slice(i*8,i*8+8),[...position,1,1,1,1,0]],
            [state.slice(i*12,i*12+4),[...position,9.99]]]){
            expected.forEach((v,j)=>assert.ok(Math.abs(actual[j]-v)<=1e-6+Math.abs(v)*1e-5,JSON.stringify({actual,expected})))
          }
        }
      }
      if(scene==='turned/card') assert.ok(await page.evaluate(()=>!!window.indirect),'missing indirect particle draw')
      const web = (await page.locator('canvas').screenshot()).toString('base64')
      if(process.env.SAVE) writeFileSync(join(process.env.SAVE,scene.replace('/','-')+'.png'),Buffer.from(web,'base64'))
      const golden=i>=28?null:readFileSync('test/golden/particles/'+scene+'.png').toString('base64')
      for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]){
        // The instances of the CPU, which the Unity scenes check, are the reference of the same picture from the card.
        if(i===28) { controls.set('turned'+name,image);continue }
        const reference=golden??controls.get('turned'+name)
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
        },[reference,image,1280,720,i<28?controls.get(name):null])
        console.log(scene,name,match)
        if(i>22 && i<28) {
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
        window.app=result.exports
        const start=result.exports.start
        result.exports.start=(w,h,t,s)=>start(w,h,i*1000,s)
        return result
      }
    })
  })
  assert.deepEqual(failures,[])
} finally { rmSync(root,{recursive:true,force:true}) }
