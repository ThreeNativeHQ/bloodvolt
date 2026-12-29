import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {join} from 'node:path'
import {performance} from 'node:perf_hooks'
const dir=process.argv[2]
const load=name=>{
  const module=new WebAssembly.Module(readFileSync(join(dir,name+'.wasm')))
  assert.deepEqual(WebAssembly.Module.imports(module),[])
  const a=new WebAssembly.Instance(module).exports
  a.__wasm_call_ctors?.()
  return a
}
const app=load('speed'),acl=load('acl')
const model=readFileSync('.tools/threeblood/examples/stress/assets/mannequin.glb')
const n=BigInt(model.length),addr=app.allocate(n)
new Uint8Array(app.memory.buffer,Number(addr),model.length).set(model)
const id=app.start(addr,n)
assert(id)
const clip=readFileSync(join(dir,'clip.bin'))
new Uint8Array(acl.memory.buffer,acl.input_ptr(),clip.length).set(clip)
const expected=new Float64Array(app.memory.buffer,Number(app.data(id)),65*12)
const actual=new Float32Array(acl.memory.buffer,acl.output_ptr(),65*12)
let worst=0
for(let j=0;j<=160;j++){
  app.sample(id,j/120,1n)
  acl.decompress(j/120,1)
  for(let i=0;i<expected.length;i+=12){
    let dot=0
    for(let k=0;k<4;k++) dot+=expected[i+k]*actual[i+k]
    for(let k=0;k<12;k++){
      if(k===7||k===11) continue
      worst=Math.max(worst,Math.abs(actual[i+k]-(dot<0&&k<4?-1:1)*expected[i+k]))
    }
  }
}
assert(Number.isFinite(worst))
console.log('Wasm ThreeBlood bytes',Number(app.bytes(id)),'ACL bytes',clip.length,'maximum local TRS error',worst)
function bench(label,call){
  for(let j=0;j<80;j++) call(j)
  const size=app.memory.buffer.byteLength,ms=[]
  for(let j=0;j<360;j++){
    const start=performance.now()
    call(j)
    ms.push(performance.now()-start)
  }
  assert.equal(app.memory.buffer.byteLength,size)
  ms.sort((a,b)=>a-b)
  console.log(label,'ms median',(ms[179]+ms[180])/2,'p95',ms[341])
}
bench('Wasm bare mixers',()=>app.direct(id))
app.offsets(id)
bench('Wasm staggered mixers',()=>app.direct(id))
bench('Wasm Animator only',()=>app.advance(id))
bench('Wasm fused update + render commands',()=>app.frame(id))
bench('Wasm ThreeBlood sampler',j=>app.sample(id,j/80,120n))
bench('Wasm ACL',j=>acl.decompress(j/80,120))
