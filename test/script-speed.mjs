import assert from 'node:assert/strict'
import {execFileSync,spawn} from 'node:child_process'
import {once} from 'node:events'
import {mkdirSync,mkdtempSync,readFileSync,rmSync} from 'node:fs'
// PLAYER=<Build/bench of test/scripts/build-speed> runs on a machine without the Unity Editor.
import {cpus,loadavg} from 'node:os'
import {resolve} from 'node:path'

mkdirSync('.blood',{recursive:true})
const dir=mkdtempSync('.blood/ua021-')
const failures=[]
try {
  const file=dir+'/game.wasm'
  execFileSync('tools/runtime/build',['bench/scripts','game.root',file],{stdio:'inherit'})
  const mod=new WebAssembly.Module(readFileSync(file))
  assert.deepEqual(WebAssembly.Module.imports(mod),[])
  assert.equal(new WebAssembly.Instance(mod).exports.mutation(),67)
  const player=process.env.PLAYER??dir+'/Build/bench'
  if(!process.env.PLAYER) execFileSync('sh',['test/scripts/build-speed',resolve(dir),'bench/scripts/Driver.cs'],{stdio:'inherit'})
  const lock=spawn('tools/gpu-lock',['sh','-c','echo ready; cat >/dev/null'])
  await once(lock.stdout,'data')
  try {
    if(cpus().length>=24) execFileSync('taskset',['-apc','0-5,12-17',String(process.pid)])
    for(const [kind,name] of ['Mover','Chaser','Spinner','Bullet','PathSum','Runner','Carousel'].entries()){
      const output=resolve(dir,name+'.bin')
      execFileSync(player,['-batchmode','-nographics','-logFile',resolve(dir,name+'.log')],{
        timeout:60000,env:{...process.env,SCRIPT_KIND:kind,SCRIPT_OUT:output}
      })
      const data=readFileSync(output)
      const floats=name==="Carousel"?120000:40000
      assert.equal(data.length,20+4*floats)
      const unity=[data.readDoubleLE(),data.readDoubleLE(8)]
      const e=new WebAssembly.Instance(mod).exports
      e.setup(kind)
      for(let i=0;i<200;i++) e.tick()
      const bytes=e.memory.buffer.byteLength, count=e.allocs()
      const times=new Float64Array(400)
      for(let i=0;i<400;i++){
        const start=performance.now()
        e.tick()
        times[i]=performance.now()-start
      }
      const allocs=e.allocs()-count, growth=e.memory.buffer.byteLength-bytes
      times.sort()
      const wasm=[times[200],times[380]]
      let position=0,forward=0
      for(let i=0;i<floats;i++){
        const error=Math.abs(e.result(i)-data.readFloatLE(20+4*i))
        if(i%4===3) forward=Math.max(forward,error)
        else position=Math.max(position,error)
      }
      assert.equal(e.score(),data.readInt32LE(16),name+" manager score")
      console.log(name,{unity,wasm,position,forward,allocs,growth,load:loadavg()})
      if(!(Math.max(position,forward)<=1e-3)) failures.push(name+' pose')
      if(allocs || growth) failures.push(name+' allocations')
      if(!wasm.every((ms,i)=>ms<=unity[i]/2)) failures.push(name+' speed')
    }
  } finally {lock.stdin.end()}
} finally {rmSync(dir,{recursive:true,force:true})}
assert.deepEqual(failures,[])
