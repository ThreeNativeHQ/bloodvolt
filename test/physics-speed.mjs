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
  const samples=new Float64Array(500)
  for(let run=0;run<2;run++){
    const e=new WebAssembly.Instance(module).exports
    e.__wasm_call_ctors()
    e.setup(1)
    const bytes=e.memory.buffer.byteLength
    const load=loadavg()
    for(let i=0;i<500;i++){
      const start=performance.now()
      e.step()
      samples[i]=performance.now()-start
    }
    samples.sort()
    const top=e.top(), growth=e.memory.buffer.byteLength-bytes
    console.log({run,load,median:samples[250],p95:samples[475],growth,top,unityTop:golden.top})
    if(run===1){
      assert.ok(samples[250]<=.972 && samples[475]<=1.153,'Unity IL2CPP player budget')
      assert.ok(Math.abs(top-golden.top)<=.02,'rest height')
      assert.equal(growth,0)
    }
  }
} finally {lock.stdin.end()}
