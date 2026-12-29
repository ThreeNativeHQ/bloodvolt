// Same localPosition writes and position reads as PRD-018 transforms1 and transforms8.
import {build} from './objects.mjs'
import {spawn,execFileSync} from 'node:child_process'
import {loadavg,availableParallelism} from 'node:os'
import assert from 'node:assert/strict'
import {once} from 'node:events'

// Unity 6000.7 Mono release on this desktop, microseconds. See PRD-003 for loads and revision.
const unity=new Map([[1,457.2],[8,600.8]])
function checksum(depth,frame){
  const f=Math.fround
  let x=0,y=0,z=0,sx=0,sy=0,sz=0
  for(let i=0;i<10000;i++){
    if(i%depth===0)x=y=z=0
    x=f(x+(i%depth===0?i%100:f(.1)))
    y=f(y+f(frame%60*f(.01)))
    z=f(z+f(i%97*f(.01)))
    sx=f(sx+x)
    sy=f(sy+y)
    sz=f(sz+z)
  }
  return f(f(sx+sy)+sz)
}
const app=build()
for(const [depth,baseline] of unity){
  const d=BigInt(depth),ptr=app.setup(10000n,d)
  for(let f=0;f<100;f++){
    const result=app.step(ptr,10000n,d,BigInt(f))
    if(f%33===0)assert.equal(result,checksum(depth,f))
  }
  const lock=spawn('flock',['/tmp/threeblood-gpu.lock','sh','-c','echo ready; cat >/dev/null'])
  await once(lock.stdout,'data')
  try{
    const gpu=Number(execFileSync('nvidia-smi',['--query-gpu=utilization.gpu','--format=csv,noheader,nounits'],{encoding:'utf8'}))
    const load=loadavg(), bytes=app.memory.buffer.byteLength
    assert.ok(load[0]<8 && gpu<15,`Busy host, load ${load}, GPU ${gpu}%`)
    const times=new Float64Array(10000)
    const deadline=performance.now()+100000
    for(let f=0;f<times.length;f++){
      const start=performance.now()
      if(start>deadline)throw Error('Run reached 100 seconds')
      app.step(ptr,10000n,d,BigInt(f))
      times[f]=(performance.now()-start)*1000
    }
    times.sort()
    console.log({depth,load,gpu,threads:availableParallelism(),median_us:times[5000],p95_us:times[9500],bytes,growth:app.memory.buffer.byteLength-bytes,limit_us:baseline/2})
    assert.equal(app.memory.buffer.byteLength,bytes)
    assert.ok(times[5000]<=baseline/2)
  }finally{lock.stdin.end()}
}
