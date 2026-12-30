// Audio against values that Unity mixed and reported (PRD-013).
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {join} from 'node:path'
import {tmpdir} from 'node:os'

const golden=JSON.parse(readFileSync('test/golden/audio/values.json'))
const dir=mkdtempSync(join(tmpdir(),'ua013-'))
let module
try {
    const file=join(dir,'audio.wasm')
    execFileSync('tools/runtime/build',['test/audio/app','audiocase.root',file],{stdio:'inherit'})
    module=new WebAssembly.Module(readFileSync(file))
} finally { rmSync(dir,{recursive:true,force:true}) }
function app() {
    const e=new WebAssembly.Instance(module).exports
    const text=address=>{
        const at=Number(address), length=new DataView(e.memory.buffer).getUint32(at,true)
        return new TextDecoder().decode(new Uint8Array(e.memory.buffer,at+4,length))
    }
    return {e,read:address=>JSON.parse(text(address))}
}
const near=(got,want,allow)=>Math.abs(got-want)<=allow
// Numbers within float precision, everything else equal.
function differences(want,got,path,out) {
    if(Array.isArray(want)) {
        if(!Array.isArray(got)||got.length!==want.length) return out.push(`${path}: got ${JSON.stringify(got)?.slice(0,200)} want ${JSON.stringify(want).slice(0,200)}`)
        want.forEach((v,i)=>differences(v,got[i],`${path}[${i}]`,out))
    } else if(typeof want==='number') {
        if(!near(got,want,1e-6+1e-5*Math.abs(want))) out.push(`${path}: got ${got} want ${want}`)
    } else if(got!==want) out.push(`${path}: got ${got} want ${want}`)
}
const none=out=>assert.equal(out.length,0,`${out.length} differences\n`+out.slice(0,60).join('\n'))

test('values, defaults, clamps, clips, settings and voices equal Unity',()=>{
    const {e,read}=app()
    const actual=read(e.values()), out=[]
    for(const [key,got] of Object.entries(actual)) {
        // A level of Unity is rounded to 16 bits.
        if(key==='atPointLevel') got.forEach((v,i)=>{ if(!near(v,golden[key][i],1e-4)) out.push(`${key}: got ${got} want ${golden[key]}`) })
        else differences(golden[key],got,key,out)
    }
    assert.ok(Object.keys(actual).length>30)
    none(out)
})

// AC-2. Unity wrote 16-bit samples, so a very quiet channel may differ by one step.
const level=(got,want,path,out)=>got.forEach((v,i)=>{ if(!near(v,want[i],Math.max(0.01*Math.abs(want[i]),1e-4))) out.push(`${path}: got ${got} want ${want}`) })
test('rolloff, pan, spread and spatial blend at 100 positions are within 1% of Unity',()=>{
    const {e,read}=app()
    e.positionsSetup()
    const out=[]
    assert.equal(golden.positions.length,100)
    golden.positions.forEach((row,i)=>level(read(e.factor(...row.slice(0,16))),row.slice(16),`position ${i} ${row.slice(0,16)}`,out))
    golden.stereo.forEach(row=>level(read(e.stereo(...row.slice(0,3))),row.slice(3),`stereo ${row.slice(0,3)}`,out))
    golden.curves.forEach(row=>{
        const got=read(e.curves(...row.slice(0,3)))
        level(got.slice(0,2),row.slice(3,5),`curve ${row.slice(0,3)}`,out)
        differences(row.slice(5),got.slice(2),`curve ${row.slice(0,3)}`,out)
    })
    none(out)
})
test('Doppler pitch is within 1% of Unity',()=>{
    const {e}=app()
    e.positionsSetup()
    const out=[]
    for(const row of golden.doppler) {
        const got=e.doppler(...row.slice(0,12))
        if(!near(got,row[12],0.01*row[12])) out.push(`doppler ${row.slice(0,12)}: got ${got} want ${row[12]}`)
    }
    none(out)
})

// AC-3. One frame of the script takes the DSP time that the frame took in Unity.
function playback(name,want) {
    const {e,read}=app()
    const dts=want.flatMap((row,i)=>row[0].includes('+')?[row[4]-want[i-1][4]]:[])
    const at=Number(e.steps(dts.length))
    new Float32Array(e.memory.buffer,at,dts.length).set(dts)
    const got=read(e[name]()), out=[]
    assert.equal(got.length,want.length)
    want.forEach(([what,playing,time,samples],i)=>{
        const row=got[i]
        // Unity rounds a scheduled end down to the sample before.
        if(row[0]!==what||row[1]!==playing||!near(row[2],time,1.5/48000)||!near(row[3],samples,1))
            out.push(`${i} ${what}: isPlaying,time,timeSamples got ${row.slice(1,4)} want ${[playing,time,samples]}`)
    })
    none(out)
}
test('isPlaying, time and timeSamples follow Unity through a script of calls',()=>playback('script',golden.script))
test('a source starts and ends on its own as in Unity',()=>playback('awake',golden.awake))

test('listener flags, scheduling, spatializer calls and Reset equal Unity',()=>{
    const {e,read}=app()
    const actual=read(e.controls()), out=[]
    for(const [key,got] of Object.entries(actual)) {
        // Unity throws for a name that no plugin has. The app stops at that call.
        if(key==='pluginName') { assert.ok(golden.pluginName[0]); assert.throws(()=>app().e.badPlugin()); assert.equal(got,golden.pluginName[1]) }
        // The app writes a row of one value without brackets.
        else if(key==='mute') assert.equal(got,golden.mute[0])
        else if(key==='ignoreVolume') got.forEach((v,i)=>{ if(!near(v,golden[key][i],1e-4)) out.push(`${key}: got ${got} want ${golden[key]}`) })
        else differences(golden[key],got,key,out)
    }
    none(out)
})
test('SetScheduledStartTime moves the start as in Unity',()=>{
    const out=[]
    // The calls of Controls.cs: PlayScheduled, frames to wait, SetScheduledStartTime.
    for(const [key,first,second,wait] of [['scheduledStart',0.3,0.1,0],['scheduledLater',0.3,0.5,4],['scheduledEarlier',0.3,0.1,4],['scheduledSameLater',0.1,0.3,0]]) {
        const {e,read}=app()
        const want=golden[key]
        // Unity does not write the time of the waiting frames, so they end evenly before the first row.
        const times=[...Array.from({length:wait},(_,i)=>want[0][2]*(i+1)/(wait+1)),...want.map(row=>row[2])]
        const at=Number(e.steps(times.length))
        new Float32Array(e.memory.buffer,at,times.length).set(times.map((t,i)=>t-(i?times[i-1]:0)))
        read(e.scheduled(first,second,wait,want.length)).forEach((row,i)=>{ if(row[0]!==want[i][0]||!near(row[1],want[i][1],1)) out.push(`${key} ${i}: got ${row} want ${want[i]}`) })
    }
    none(out)
})
test('filter and reverb defaults, presets, cutoff curves and clip lengths equal Unity',()=>{
    const {e,read}=app()
    const actual=read(e.components()), out=[]
    for(const [key,got] of Object.entries(actual)) differences(golden[key],got,key,out)
    // Rows of Filters.cs: [curve value, distance, cutoff, gain], and -1/-2 for a curve over the distance.
    for(const [value,d,cutoff] of golden.customCutoff) {
        if(value===-2) continue
        const fresh=app()
        const got=fresh.read(fresh.e.cutoff(value<0?0:value,d,value<0?1:0))
        if(!near(got[0],cutoff,0.001*cutoff)||got[1]!==3000) out.push(`cutoff ${value} at ${d}: got ${got} want ${cutoff}`)
    }
    none(out)
})

test('fixed and dynamic listener and source Doppler follow Unity',()=>{
    const {pitch}=JSON.parse(readFileSync('test/golden/audio/capture/values.json'))
    // With one fixed step per frame the fixed sampler hears the same motion as Dynamic.
    for(const i of [0,1,2,3,4,6]) {
        const hz=pitch[i<4?i:i-3]
        const {e}=app()
        e.positionsSetup()
        const got=e.velocity(i)
        assert.ok(near(got,hz,0.01*hz),`mode ${i} got ${got} expected ${hz}`)
    }
})
