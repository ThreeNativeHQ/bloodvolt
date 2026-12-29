import assert from 'node:assert/strict'
import { execFileSync, spawn } from 'node:child_process'
import { once } from 'node:events'
import { loadavg } from 'node:os'
import { build, golden, linux } from './physics/build.mjs'
import { countAllocations } from './math/allocations.mjs'

const code=build()
const module=new WebAssembly.Module(code)
let warmAllocations, warmGrowth
// Run the allocator probe in a separate module to keep it out of the timings.
{
  const e=new WebAssembly.Instance(countAllocations(code)).exports
  e.__wasm_call_ctors()
  e.setup(1)
  for(let i=0;i<100;i++)e.step()
  const before=e.allocations.value, bytes=e.memory.buffer.byteLength
  assert.ok(before>0)
  for(let i=0;i<500;i++)e.step()
  warmAllocations=e.allocations.value-before
  warmGrowth=e.memory.buffer.byteLength-bytes
  console.log({warmAllocations,warmGrowth})
}
await linux(async work=>{
const lock=spawn('tools/gpu-lock',['sh','-c','echo ready; cat >/dev/null'])
await once(lock.stdout,'data')
try {
  function nativeRun(){return JSON.parse(execFileSync('python3',['-c',`
import ctypes, json, os, time
lib=ctypes.CDLL('./physics.so')
lib.top.restype=ctypes.c_float
lib.setup(1)
load=os.getloadavg()
samples=[]
for i in range(500):
    start=time.perf_counter_ns()
    lib.step()
    samples.append((time.perf_counter_ns()-start)/1e6)
samples.sort()
print(json.dumps(dict(load=load,median=samples[250],p95=samples[475],top=lib.top())))
`],{cwd:work}))}
  const player=process.env.PILE_PLAYER
  const pairs=[]
  for(let i=0;player && i<3;i++){
    const load=loadavg()
    const output=execFileSync(player,['-batchmode','-nographics','-job-worker-count','1','-logFile','-'],{encoding:'utf8'})
    const [median,p95,top]=output.match(/^PILE (.+)$/m)[1].trim().split(/ +/).map(Number)
    const unity={load,median,p95,top}
    const linux=nativeRun()
    console.log({unity,linux})
    pairs.push({unity,linux})
  }
  function middle(engine){
    const value=key=>pairs.map(p=>p[engine][key]).sort((a,b)=>a-b)[1]
    return {median:value('median'),p95:value('p95'),top:value('top')}
  }
  const native=player?middle('linux'):nativeRun()
  const unity=player?middle('unity'):null
  console.log({native,unity,limits:{linuxMedian:.972,linuxP95:1.153,wasmMedian:1.9,top:golden.top}})
  function measure(scene){
    const e=new WebAssembly.Instance(module).exports
    e.__wasm_call_ctors()
    e.setup(scene)
    if(scene===2){
      e.step()
      assert.equal(e.sleeping(),1000)
    }
    const samples=new Float64Array(500), bytes=e.memory.buffer.byteLength, load=loadavg()
    for(let i=0;i<samples.length;i++){
      const start=performance.now()
      e.step()
      samples[i]=performance.now()-start
    }
    samples.sort()
    if(scene===2)assert.equal(e.sleeping(),1000)
    const result={load,median:samples[250],p95:samples[475],growth:e.memory.buffer.byteLength-bytes,top:e.top()}

    assert.ok(Number.isFinite(result.top))
    return result
  }
  measure(1)
  const falling=measure(1), sleeping=measure(2)
  console.log({falling,unityMedian:unity?.median??.972,unityTop:golden.top,sleeping})
  // Measured with bench/physics/player, Unity 6000.7.0f1 release Linux IL2CPP.
  console.log({boxes:5000,wasm:measure(5),unity:{load:[12.32,12.72,17.94],median:6.2147,p95:8.0417,top:9.584206}})
  assert.ok(Math.abs(falling.top-golden.top)<=.02,'rest height')
  assert.ok(sleeping.p95<=.02,'sleep budget')
  assert.ok(Math.abs(native.top-golden.top)<=.02,'Linux rest height')
  assert.equal(warmGrowth,0,'memory growth after warm-up')
  assert.equal(warmAllocations,0,'allocations after warm-up')
  assert.deepEqual({linux:native.median<=.972 && native.p95<=1.153,wasm:falling.median<=1.9},{linux:true,wasm:true},'step budgets')
} finally {lock.stdin.end()}
})
