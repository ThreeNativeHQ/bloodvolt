import {components} from "./physics/components.mjs"
import {defaults} from "./physics/fields.mjs"
import {impacts} from "./physics/impacts.mjs"
import {chromium} from "playwright"
import assert from 'node:assert/strict'
import {build,golden,linux} from './physics/build.mjs'
import {readFileSync} from 'node:fs'
const bytes=build()
const module=new WebAssembly.Module(bytes)
assert.deepEqual(WebAssembly.Module.imports(module),[])
defaults(module,golden)
{ const e=new WebAssembly.Instance(module).exports; e.__wasm_call_ctors(); e.callbacks() }
const mesh=JSON.parse(readFileSync('test/golden/physics/mesh/values.json'))
for(const [i,key] of ['triangles','convex','height field'].entries()){
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  const ptr=e.blood_alloc(64,16)
  e.cooking(i,ptr,16)
  const row=new Float32Array(e.memory.buffer,ptr,13)
  if(i===2){
    assert.ok(Math.abs(row[6]-1)<=.02,'sphere on a flat 0.5 m height field')
    continue
  }
  assert.deepEqual([...row.slice(0,6)],[...mesh.defaults,...mesh[key].slice(0,3)].map(Number))
  assert.ok(Math.abs(row[6]-mesh[key][3])<=.02,key+' rest height')
  assert.deepEqual([...row.slice(7)],[Number(mesh.constructor),...mesh.flags])
  console.log(key,'rest height',row[6])
}
components(module,{...golden,...JSON.parse(readFileSync('test/golden/physics/forms/values.json'))})
{
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  const at=e.blood_alloc(64,16)
  e.run(-1,0,0,0,0,at,16)
  const failures=[]
  for(let i=0;i<1000;i++){
    const [[kind,p,r],id,d,n]=golden['q'+i]
    const got=e.run(kind,...p,r,at,16)
    const [distance,...normal]=new Float32Array(e.memory.buffer,at,4)
    if(got!==id || n && !(Math.abs(d-distance)<=.001 && normal.reduce((sum,x,j)=>sum+x*n[j],0)>=Math.cos(Math.PI/180)))
      failures.push({i,kind,id,got,d,distance,n,normal})
  }
  if(failures.length) console.log(failures.slice(0,4))
  assert.equal(failures.length,0)
  console.log('1000 Unity queries passed')
}

function motion(){
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  const at=e.blood_alloc(69*16,16)
  e.setup(0)
  const history=[]
  for(let i=1;i<=2000;i++){
    e.step()
    if(i<=250 || i>=500){
      e.sample(at,276)
      history[i]=new Float32Array(e.memory.buffer,at,276).slice()
    }
  }
  return history
}
// Run independent replay checks even when the engines differ on an impact.
const differences=[]
const ramp=[]
const awake=new Uint16Array(500)
try { impacts(module,golden,ramp) } catch(err) {
  if(!(err instanceof assert.AssertionError))throw err
  differences.push(err.actual)
}
{
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  e.setup(1)
  for(let i=0;i<awake.length;i++){e.step(); awake[i]=1000-e.sleeping()}
  const work=counts=>counts.reduce((sum,n)=>sum+n,0)
  const settled=counts=>counts.findIndex(n=>n<500)+1
  console.log({awake:awake.filter((_,i)=>i%50===49),work:work(awake),settled:settled(awake)})
  // Different contact islands settle together. Compare total work and the main
  // island's transition within one measured wake interval.
  const interval=golden.sleepStep[0]
  assert.ok(Math.abs(settled(awake)-settled(golden.awake))<=interval,'pile sleep time')
  assert.ok(Math.abs(work(awake)-work(golden.awake))<=1000*interval,'awake body-steps')
  assert.equal(awake.at(-1),golden.awake.at(-1))
}
{
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  const n=golden.sleepStep.length, ptr=e.blood_alloc(n*4,16)
  e.sleepSteps(ptr,n)
  assert.deepEqual([...new Int32Array(e.memory.buffer,ptr,n)],golden.sleepStep)
}
const history=motion()
assert.deepEqual(history,motion())
const distance=[0,0,0,0], error=[0,0,0,0]
let prev=[10,0,0,4]
for(let i=1;i<=250;i++){
  const expected=golden['motion'+i], row=history[i]
  for(const [j,k] of [1,4,8,13].entries()){
    distance[j]+=Math.abs(expected[j]-prev[j])
    error[j]=Math.max(error[j],Math.abs(row[k]-expected[j]))
  }
  prev=expected
}
console.log({distance,error})
const stack=golden.stack2000.map((p,i)=>Math.hypot(...p.map((v,j)=>v-history[2000][16+i*4+j])))
console.log({stack,awake:history[2000].filter((v,i)=>i>=16 && i%4===3 && !v).length})
if(!error.every((e,i)=>e<=distance[i]*.01))differences.push({motion:error})
if(!stack.every(d=>d<=.02))differences.push({stack})
for(let i=500;i<=2000;i++){
  assert.deepEqual(history[i].subarray(16),history[500].subarray(16))
  for(let j=19;j<276;j+=4) assert.equal(history[i][j],1,`step ${i} body ${(j-3)/4}`)
}

const expected=Buffer.concat([Buffer.from(awake.buffer),...ramp,...history.filter(Boolean).map(row=>Buffer.from(row.buffer))])
for(let run=0;run<2;run++) assert.ok((await linux()).equals(expected),'native replay differs from Wasm')
console.log('Linux replay matched twice')
const chrome=await chromium.launch()
try {
  const page=await chrome.newPage()
  for(let run=0;run<2;run++){
    const encoded=await page.evaluate(async code=>{
      const module=await WebAssembly.compile(Uint8Array.from(atob(code),c=>c.charCodeAt(0)))
      const pile=new WebAssembly.Instance(module).exports
      pile.__wasm_call_ctors()
      pile.setup(1)
      const awake=new Uint16Array(500)
      for(let i=0;i<awake.length;i++){pile.step(); awake[i]=1000-pile.sleeping()}
      const rows=[String.fromCharCode(...new Uint8Array(awake.buffer))]
      const impact=new WebAssembly.Instance(module).exports
      impact.__wasm_call_ctors()
      const ptr=impact.blood_alloc(319*4,16)
      impact.impacts()
      for(let i=1;i<=500;i++){
        impact.step()
        if(i<=20 || i===250 || i===500){
          impact.poses(ptr,319)
          rows.push(String.fromCharCode(...new Uint8Array(impact.memory.buffer,ptr+22*4,11*4)))
        }
      }
      const e=new WebAssembly.Instance(module).exports
      e.__wasm_call_ctors()
      const at=e.blood_alloc(69*16,16)
      e.setup(0)
      for(let i=1;i<=2000;i++){
        e.step()
        if(i<=250 || i>=500){
          e.sample(at,276)
          rows.push(String.fromCharCode(...new Uint8Array(e.memory.buffer,at,1104)))
        }
      }
      return btoa(rows.join(''))
    },bytes.toString('base64'))
    assert.ok(Buffer.from(encoded,'base64').equals(expected),'browser replay differs from Node')
  }
  console.log('Chromium replay matched twice')
} finally {await chrome.close()}

assert.deepEqual(differences,[],'Unity physics limits')
