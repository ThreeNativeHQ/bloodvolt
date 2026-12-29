import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { once } from 'node:events'
import { loadavg } from 'node:os'
import { build, golden } from './physics/build.mjs'
import { countAllocations } from './math/allocations.mjs'

const code=build()
const module=new WebAssembly.Module(code)
// Run the allocator probe in a separate module to keep it out of the timings.
{
  const e=new WebAssembly.Instance(countAllocations(code)).exports
  e.__wasm_call_ctors()
  e.setup(1)
  const before=e.allocations.value
  assert.ok(before>0)
  for(let i=0;i<500;i++)e.step()
  const allocations=e.allocations.value-before
  console.log({allocations})
  assert.equal(allocations,0)
}
const lock=spawn('flock',['/tmp/threeblood-gpu.lock','sh','-c','echo ready; cat >/dev/null'])
await once(lock.stdout,'data')
try {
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
    assert.equal(result.growth,0)
    assert.ok(Number.isFinite(result.top))
    return result
  }
  measure(1)
  const falling=measure(1), sleeping=measure(2)
  console.log({falling,unityTop:golden.top,sleeping})
  // Measured with bench/physics/player, Unity 6000.7.0f1 release Linux IL2CPP.
  console.log({boxes:5000,wasm:measure(5),unity:{load:[12.32,12.72,17.94],median:6.2147,p95:8.0417,top:9.584206}})
  assert.ok(Math.abs(falling.top-golden.top)<=.02,'rest height')
  assert.ok(sleeping.p95<=.02,'sleep budget')
  assert.ok(falling.median<=.972 && falling.p95<=1.153,'Unity IL2CPP player budget')
} finally {lock.stdin.end()}
