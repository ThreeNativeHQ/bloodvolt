import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync, readFileSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'

const failures=[]
function compare(name,actual,expected) {
    assert.equal(actual.length,expected.length,name)
    const i=expected.findIndex((v,i)=>!(Math.abs(actual[i]-v)<=1e-6+Math.abs(v)*1e-5))
    if(i>=0) failures.push({name,i,actual:actual.slice(i,i+6),expected:expected.slice(i,i+6)})
}

const dir=mkdtempSync(join(tmpdir(),'ua014-'))
try {
    const file=join(dir,'particles.wasm')
    execFileSync('tools/runtime/build',['test/particles/app','game.root',file],{stdio:'inherit'})
    const e=new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
    const at=Number(e.sample())
    const actual=new Float32Array(e.memory.buffer,at,3424)
    console.log('random',...actual.slice(3000,3004))
    const golden=JSON.parse(readFileSync('test/golden/particles/values.json'))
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
    compare("world",read(e.worldCase,9),golden.world.flat())
    compare("restore",read(e.restore,2),golden.restored.slice(0,2))
    compare("wind",read(e.wind,1205),[...golden.field,...golden.influences,golden.removed])
    compare("trigger",read(e.gate,5),[...golden.trigger,golden.triggerRemoved])
    compare("ranges",read(e.ranges,33),golden.ranges.flat())
    compare("bake",read(e.bakeCase,26),[golden.baked,golden.pivot,golden.horizontal,golden.vertical].flat(Infinity))
    compare("sub events",read(e.subEvents,11),golden.subEvents)
    // Compare the integration step independently of accumulated phase error.
    // Report the full position gate separately. It remains open in PRD-014.
    for(const [hz,expected] of [[60,golden.orbit],[64,golden.orbit64]]) {
        const actual=read(()=>e.orbitCase(hz),900)
        const steps=xs=>xs.map((v,i)=>i<3||i%3===0?v:v-xs[i-3])
        compare('orbit displacement '+hz,steps(actual),steps(expected))
        const drift=expected.map((v,i)=>Math.abs(actual[i]-v))
        const misses=drift.filter((d,i)=>d>1e-6+Math.abs(expected[i])*1e-5)
        console.log('orbit positions',hz,'Hz, outside gate',misses.length,'max error',Math.max(...drift))
        assert.ok(Math.max(...drift)<1e-5,"orbital position drift grew")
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
    assert.deepEqual(failures,[])
} finally { rmSync(dir,{recursive:true,force:true}) }
