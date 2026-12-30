import {threaded} from './reference/threaded.mjs'
import {countAllocations} from "./math/allocations.mjs"
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync, readFileSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'

async function particles(golden,create=globalThis.create) {
    const e=await create()
    const failures=[]
    function compare(name,actual,expected) {
        assert.equal(actual.length,expected.length,name)
        const i=expected.findIndex((v,i)=>v==="NaN"?!Number.isNaN(actual[i]):!(Math.abs(actual[i]-v)<=1e-6+Math.abs(v)*1e-5))
        if(i>=0) failures.push({name,i,actual:actual.slice(i,i+6),expected:expected.slice(i,i+6)})
    }

    const at=Number(e.sample())
    const actual=new Float32Array(e.memory.buffer,at,3424)
    console.log('random',...actual.slice(3000,3004))
    assert.deepEqual([...actual.slice(3005,3214)],golden.enums)
    compare('curves',actual.slice(3214,3238),golden.curves.flat())
    compare('plane',actual.slice(3238,3418),golden.plane)
    assert.deepEqual([...actual.slice(3418)],[...golden.bursts,...golden.sub])
    compare('frames',actual.slice(0,3000),golden.frames)
    assert.equal(actual[3000],golden.random[0])
    golden.random.slice(1).forEach((v,i)=>assert.ok(Math.abs(actual[3001+i]/v-1)<=.02,`random ${i}: ${actual[3001+i]} vs ${v}`))
    assert.equal(actual[3004],golden.rate)
    function read(fn,n) {
        const ptr=Number(fn())
        return new Float32Array(e.memory.buffer,ptr,n)
    }
    compare('control',read(e.control,71),[...golden.state,...golden.overrides.flat(),...golden.set.flat()])
    compare('axes',read(e.axes,3900),golden.axes)
    compare('by speed',read(e.bySpeed,2400),golden.speedFrames)
    compare("custom",read(e.streams,20),[golden.custom,golden.customColor,golden.customSet].flat(Infinity))
    compare("world",read(e.worldCase,13),[golden.world,golden.inheritScale].flat(Infinity))
    const restored=read(e.restore,64)
    compare("restore",restored.slice(0,9),golden.restored.flat(Infinity))
    compare("trail texture",restored.slice(9),golden.stripPixels)
    compare("wind",read(e.wind,1209),[...golden.field,...golden.influences,golden.removed,...golden.influencePath])
    compare("trigger",read(e.gate,5),[...golden.trigger,golden.triggerRemoved])
    compare("ranges",read(e.ranges,33),golden.ranges.flat())
    compare("bake",read(e.bakeCase,26),[golden.baked,golden.pivot,golden.horizontal,golden.vertical].flat(Infinity))
    compare("sub events",read(e.subEvents,17),golden.subEvents)
    for(let i=0;i<golden.angles.length;i+=3) {
        const [dt,x,y]=golden.angles.slice(i)
        compare('orbit increment '+dt,read(()=>e.orbitCase(dt,0,1),3),[1,x,y])
    }
    // Reconstruct the penultimate position from Unity's last velocity.
    // Radial travel follows the rotated arm, including for a multi-step Simulate.
    for(let i=0;i<golden.orbitSteps.length;i+=5) {
        const [dt,x,y,vx,vy]=golden.orbitSteps.slice(i)
        const radial=i<golden.orbitSteps.length/2?0:.25
        const h=dt/Math.ceil(dt/.03)
        const radius=.5+radial*(dt-h)
        compare('orbit last step '+dt,[x-vx*h,y-vy*h],[.5+radius*Math.cos(dt-h),radius*Math.sin(dt-h)])
        compare('orbit order '+dt,read(()=>e.orbitCase(dt,radial,1),3),[1,x,y])
    }
    for(const [hz,expected] of [[60,golden.orbit],[64,golden.orbit64]]) {
        const actual=read(()=>e.orbitCase(1/hz,.25,300),900)
        const steps=xs=>xs.map((v,i)=>i<3||i%3===0?v:v-xs[i-3])
        compare('orbit displacement '+hz,steps(actual),steps(expected))
        const drift=expected.map((v,i)=>Math.abs(actual[i]-v))
        console.log('orbit positions',hz,'Hz, max error',Math.max(...drift))
        compare('orbit position '+hz,actual,expected)
    }
    compare('limited',read(e.limited,908),[...golden.limited,...golden.burstData])
    compare("overrides3d",read(e.overrides3d,52),[golden.emitParams,golden.emit3d,golden.reset].flat(Infinity))
    compare("combined",read(e.combined,2400),golden.combined)
    const shapes=read(e.shapes,19)
    compare("planes",shapes.slice(0,3),golden.planes)
    console.log("shapes",...shapes.slice(3))
    golden.shapes.forEach((v,i)=>{
        if(i%4===0) assert.equal(shapes[3+i],v)
        else assert.ok(Math.abs(shapes[3+i]-v)<=1e-6+.02*Math.abs(v),`shape ${i}: ${shapes[3+i]} vs ${v}`)
    })
    const effects=read(e.effects,120)
    compare("tiles",effects.slice(0,92),golden.tiles)
    compare("modes",effects.slice(92),golden.modes)
    compare("sort",read(e.sorted,28),golden.sortOrder)
    compare("noise",read(e.noiseCase,4504),[...golden.seedReplay,...golden.seed,...golden.noiseRemap,...golden.noiseSingle])
    compare("world collision",read(e.hits,140+golden.hit.length+4+golden.kill.length),[...golden.wall,...golden.hit,...golden.messages,...golden.kill])
    compare("vertex streams, attributes and delay",read(e.extra,60),[golden.streams,golden.attrs,golden.main3d,golden.delay].flat(Infinity))
    const solids=read(e.solids,48)
    compare("arc",solids.slice(0,24),golden.arc)
    golden.solids.forEach((v,i)=>{
        if(i%4===0) assert.equal(solids[24+i],v)
        else assert.ok(Math.abs(solids[24+i]-v)<=1e-6+.02*Math.abs(v),`solid ${i}: ${solids[24+i]} vs ${v}`)
    })
    function pixels(actual,expected) {
        assert.deepEqual(Array.from(actual,v=>Number.isNaN(v)?"NaN":v),expected)
    }
    pixels(read(()=>e.textures(2),71),golden.bakeTexture.slice(0,71))
    for(let i=0;i<golden.layouts.length;) {
        const [n,w,h,iw,ih]=golden.layouts.slice(i,i+5)
        const t=read(()=>e.textures(n/6),95)
        compare("texture layout "+n,[t[0],t[1],t[2],t[36],t[37]],[n,w,h,iw,ih])
        i+=5
        if(n===6) {
            pixels(t.slice(71),golden.layouts.slice(i,i+24))
            i+=24
        }
    }
    compare("trigger events",read(e.triggerEvents,golden.triggerEvents.length),golden.triggerEvents)
    compare("mesh choice",read(e.meshChoice,81),[...golden.meshChoice,...golden.meshEmit])
    const detail=read(e.details,512)
    for (const [name,offset] of [["trailDetails",0],["ring",64],["travel",192],["shapePixels",352]]) {
        compare(name,detail.slice(offset,offset+golden[name].length),golden[name])
    }
    const motion=read(e.motion,4843)
    compare("speed axes",motion.slice(0,3600),golden.speedAxes)
    compare("space and shape",motion.slice(3600,3685),golden.spaceAndShape)
    compare("drag",motion.slice(3685,3925),golden.dragSteps)
    const axes=motion.slice(3925,4825)
    const increments=path=>path.map((v,i)=>i<3?v:v-path[i-3])
    compare("axis changes per step",increments(axes),increments(golden.orbitAxes))
    compare("changing-axis positions",axes,golden.orbitAxes)
    compare("sprite tiles",motion.slice(4825),golden.spriteTiles)
    assert.deepEqual(failures,[])
    if(globalThis.create) {
        const id=e.populate()
        for(let i=0;i<70;i++) assert.equal(e.step(id),100000)
    }
}

const golden=JSON.parse(readFileSync('test/golden/particles/values.json'))
if(process.argv.includes('--threads')) {
    await threaded('particles',particles,golden)
} else {
    const dir=mkdtempSync(join(tmpdir(),'ua014-'))
    try {
        const file=join(dir,'particles.wasm')
        execFileSync('tools/runtime/build',['test/particles/app','game.root',file],{stdio:'inherit'})
        const e=new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
        const create=()=>e
        await particles(golden,create)
        const probe=new WebAssembly.Instance(countAllocations(readFileSync(file))).exports
        const id=probe.populate()
        for(let i=0;i<10;i++) assert.equal(probe.step(id),100000)
        const before=probe.allocations.value
        for(let i=0;i<60;i++) assert.equal(probe.step(id),100000)
        assert.equal(probe.allocations.value,before,"allocations after warm-up")
        console.log("100000 particles, 60 steps, zero allocations")
    } finally { rmSync(dir,{recursive:true,force:true}) }
}
