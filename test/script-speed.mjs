import assert from 'node:assert/strict'
import {execFileSync,spawn} from 'node:child_process'
import {once} from 'node:events'
import {mkdirSync,mkdtempSync,readFileSync,rmSync} from 'node:fs'
import {loadavg} from 'node:os'
import {resolve} from 'node:path'

mkdirSync('.blood',{recursive:true})
const dir=mkdtempSync('.blood/ua021-')
const failures=[]
try {
  const file=dir+'/game.wasm'
  execFileSync('tools/runtime/build',['bench/scripts','game.root',file],{stdio:'inherit'})
  const mod=new WebAssembly.Module(readFileSync(file))
  assert.deepEqual(WebAssembly.Module.imports(mod),[])
  assert.equal(new WebAssembly.Instance(mod).exports.mutation(),66)
  execFileSync('sh',['test/scripts/build-speed',resolve(dir),'bench/scripts/Driver.cs'],{stdio:'inherit'})
  const lock=spawn('flock',['/tmp/threeblood-gpu.lock','sh','-c','echo ready; cat >/dev/null'])
  await once(lock.stdout,'data')
  try {
    execFileSync('taskset',['-apc','0-5,12-17',String(process.pid)])
    for(const [kind,name] of ['Mover','Chaser','Spinner','Bullet','PathSum'].entries()){
      const output=resolve(dir,name+'.bin')
      execFileSync(dir+'/Build/bench',['-batchmode','-nographics','-logFile',resolve(dir,name+'.log')],{
        timeout:60000,env:{...process.env,SCRIPT_KIND:kind,SCRIPT_OUT:output}
      })
      const data=readFileSync(output)
      assert.equal(data.length,160016)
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
      let error=0
      for(let i=0;i<40000;i++) error=Math.max(error,Math.abs(e.result(i)-data.readFloatLE(16+4*i)))
      console.log(name,{unity,wasm,error,allocs,growth,load:loadavg()})
      if(!(error<=1e-3)) failures.push(name+' pose')
      if(allocs || growth) failures.push(name+' allocations')
      if(!wasm.every((ms,i)=>ms<=unity[i]/2)) failures.push(name+' speed')
    }
  } finally {lock.stdin.end()}
} finally {rmSync(dir,{recursive:true,force:true})}
assert.deepEqual(failures,[])
