// Compares test/particles/more/app with what Unity wrote to test/golden/particles/more, one value at a time.
//   node test/particles/more.mjs [name ...]
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync, readFileSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'

const golden=Object.assign(...['more','finish'].map(dir=>JSON.parse(readFileSync('test/golden/particles/'+dir+'/values.json'))))
// The three reservations and two Unity pool controls leave the picture unchanged.
for(let i=1;i<6;i++) assert.deepEqual(readFileSync('test/golden/particles/finish/buffer'+i+'.png'),readFileSync('test/golden/particles/finish/buffer0.png'))
// Populations of two different random generators agree only in their statistics.
const statistics={vortex:.02,directions:.02,thickness:.02,randomForce:.02,flip:.02}
// The limit of the roadmap for every other value.
const exact=v=>1e-6+Math.abs(v)*1e-5
// Comparisons that miss it, reported and not hidden. The PRD gives the reason for each. One that starts to
// pass fails the run, so the list stays true.
const open=['stretchBasis']

const dir=mkdtempSync(join(tmpdir(),'ua014-more-')), failures=[]
try {
    const file=join(dir,'more.wasm')
    execFileSync('tools/runtime/build',['test/particles/more/app','game.root',file],{stdio:'inherit'})
    const module=new WebAssembly.Module(readFileSync(file))
    const names=process.argv.length>2?process.argv.slice(2):WebAssembly.Module.exports(module).filter(x=>x.kind==='function' && x.name in golden).map(x=>x.name)
    for(const name of names) {
        try {
            const e=new WebAssembly.Instance(module).exports
            const at=Number(e[name]())
            const count=new Float32Array(e.memory.buffer,at,1)[0]
            const actual=Array.from(new Float32Array(e.memory.buffer,at+4,count))
            const expected=[golden[name]].flat(Infinity)
            // A mean near zero has no share to compare with, so it has a floor.
            const allowed=v=>!statistics[name]?exact(v):Math.abs(v)<.05?.01:1e-6+statistics[name]*Math.abs(v)
            const near=(v,i)=>Math.abs(actual[i]-v)<=allowed(v)
            const misses=expected.map((v,i)=>near(v,i)?-1:i).filter(i=>i>=0)
            const missed=actual.length!==expected.length || misses.length>0
            if(missed) {
                const i=misses[0]??0
                const some=a=>Array.from(a.slice(i,i+8),v=>+v.toFixed(5)).join(' ')
                const worst=Math.max(0,...misses.map(i=>Math.abs(actual[i]-expected[i])))
                console.log(open.includes(name)?'OPEN':'FAIL',name,`${misses.length}/${expected.length} at ${i}, worst ${worst.toExponential(2)}`,actual.length===expected.length?'':`count ${actual.length}`,'\n  ours ',some(actual),'\n  unity',some(expected))
            } else console.log('pass',name,expected.length)
            if(missed!==open.includes(name)) failures.push(name)
        } catch(error) { failures.push(name); console.log('FAIL',name,String(error).slice(0,200)) }
    }
} finally { rmSync(dir,{recursive:true,force:true}) }
assert.deepEqual(failures,[])
