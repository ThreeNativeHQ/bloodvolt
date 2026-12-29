import assert from 'node:assert/strict'
import {execFileSync,spawn} from 'node:child_process'
import {once} from 'node:events'
import {mkdtempSync,readFileSync,rmSync} from 'node:fs'
import {loadavg,tmpdir} from 'node:os'
import {join} from 'node:path'

// Unity 6000.7.0f1 Mono release, PRD-018 player 9981330. See PRD-020 for loads.
const unity={rotate:.3532,getc:.124,churn:.338,wipe:6.3368}
const dir=mkdtempSync(join(tmpdir(),'ua020-'))
let module
try {
  const file=join(dir,'objects.wasm')
  execFileSync('tools/runtime/build',['bench/objects','perf.root',file],{stdio:'inherit'})
  module=new WebAssembly.Module(readFileSync(file))
} finally {rmSync(dir,{recursive:true,force:true})}

function measure(name,n,run,prepare){
  const samples=new Float64Array(n)
  for(let i=0;i<n;i++){
    const p=prepare?.()
    const start=performance.now()
    run(i,p)
    samples[i]=performance.now()-start
  }
  samples.sort()
  const median=samples[n>>1]
  console.log({name,median,p95:samples[Math.floor(n*.95)],limit:unity[name]?unity[name]/2:"ratio"})
  return median
}
const lock=spawn('flock',['/tmp/threeblood-gpu.lock','sh','-c','echo ready; cat >/dev/null'])
await once(lock.stdout,'data')
try {
  console.log({load:loadavg()})
  const e=new WebAssembly.Instance(module).exports
  new WebAssembly.Instance(module).exports.check()
  const p=e.make(10000n)
  let sum=0
  for(let i=0;i<10000;i++)sum=Math.fround(sum+Math.fround(.6))
  for(let i=0;i<100;i++){
    assert.equal(e.rotate(p,i%2?-.6:.6),i%2?-sum:sum)
    assert.equal(e.getc(p),10000n)
    e.churn(200n)
  }
  const rotate=measure('rotate',1000,i=>e.rotate(p,i%2?-.6:.6))
  const getc=measure('getc',1000,()=>e.getc(p))
  const bytes=e.memory.buffer.byteLength
  const churn=measure('churn',10000,()=>e.churn(200n))
  assert.equal(e.memory.buffer.byteLength,bytes)
  assert.equal(e.count(),10000n)
  console.log({bytes,growth:e.memory.buffer.byteLength-bytes})
  e.wipe(p)
  function destroy(n){
    const app=new WebAssembly.Instance(module).exports
    const setup=()=>app.make(n)
    for(let i=0;i<5;i++)app.wipe(setup())
    const ms=measure(n===10000n?'wipe':'double',31,(_,list)=>app.wipe(list),setup)
    assert.equal(app.count(),0n)
    return ms
  }
  const wipe=destroy(10000n), ratio=destroy(20000n)/wipe
  console.log({ratio})
  assert.ok(ratio<=2.5)
  for(const [key,time] of Object.entries({rotate,getc,churn,wipe}))
    assert.ok(time<=unity[key]/2,key)
} finally {lock.stdin.end()}
