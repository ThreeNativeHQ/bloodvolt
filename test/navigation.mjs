import {trafficCases} from './navigation/traffic.mjs'
import {detailCases} from './navigation/details.mjs'
import {optionCases} from './navigation/options.mjs'
import {buildCases} from './navigation/builds.mjs'
import {enemyCases} from './navigation/enemies.mjs'
import {memberCases} from './navigation/members.mjs'
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync} from 'node:fs'
import {loadavg,tmpdir} from 'node:os'
import {join} from 'node:path'
const dir=mkdtempSync(join(tmpdir(),'ua017-'))
try {
  const file=join(dir,'navigation.wasm')
  execFileSync('tools/runtime/build',['test/navigation','navigation.root',file],{stdio:'inherit'})
  const module=new WebAssembly.Module(readFileSync(file))
  assert.deepEqual(WebAssembly.Module.imports(module),[])
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  const game=e.game()
  const ptr=e.blood_alloc(4096,16)
  function path(){
    const status=e.path(ptr,1024)
    return [status!==2,status,new Float32Array(e.memory.buffer,ptr,1)[0]]
  }
  const levels=[],valid=[],unloaded=[]
  let instance
  for(let i=0;i<5;i++){
    instance=e.level(i)
    valid.push(!!e.valid(instance,0))
    levels.push(path())
    if(i!==4) unloaded.push(!!e.valid(instance,1))
  }
  console.log(levels)
  const handle=e.navLink(0,0n,ptr,1024)
  const read=n=>[...new Float32Array(e.memory.buffer,ptr,n)]
  const link=read(3).map(Boolean)
  const linked=path()
  e.cost(ptr,1024)
  const cost=read(7)
  console.log({cost})
  e.navLink(1,handle,ptr,1024)
  const disabled=path()
  console.log({linked,disabled})
  const removed=!!e.navLink(2,handle,ptr,1024)
  unloaded.push(!!e.valid(instance,1))
  e.meshCase(ptr,1024)
  const area=read(18)
  console.log({area})
  const sources=e.floorCase()
  e.settings(ptr,1024)
  const settings=read(15)
  e.queries(ptr,1024)
  const queries=[...new Float32Array(e.memory.buffer,ptr,11)]
  console.log(queries)
  e.start(0)
  const tick=()=>e.tick(game,ptr,1024)
  for(let i=0;i<5;i++) tick()
  const carved=path()
  e.start(-1)
  for(let i=0;i<5;i++) tick()
  const restored=path()
  console.log({carved,restored})
  e.probe(0,ptr,1024)
  const requested=read(2).map(Boolean)
  const probe=(stage,frames,n)=>{
    for(let i=0;i<frames;i++) tick()
    e.probe(stage,ptr,1024)
    return [...new Float32Array(e.memory.buffer,ptr,n)].map(Boolean)
  }
  const stopped=probe(1,15,6),detached=probe(2,45,5),moving=probe(3,60,11)
  const brake=[...probe(4,1,2),...probe(5,180,1)]
  const stopX=read(2)[1]
  console.log({stopX})
  console.log({stopped,detached,moving,brake})
  e.start(20)
  let gap=Infinity,frame=0
  for(frame=1;frame<=600;frame++){
    tick()
    const p=new Float32Array(e.memory.buffer,ptr,60)
    let done=true
    for(let i=0;i<60;i+=3){
      if(Math.hypot(p[i]-12,p[i+1],p[i+2]-(i/3*2-19))>.25) done=false
      for(let j=0;j<i;j+=3) gap=Math.min(gap,Math.hypot(p[i]-p[j],p[i+1]-p[j+1],p[i+2]-p[j+2]))
    }
    if(done) break
  }
  console.log({frame,gap})
  if(process.argv.includes('--native')){
    // A worker that got no processor time does not hold the caller (PRD-026).
    execFileSync('clang++',['-std=c++17','-O2','test/navigation/pool.cpp','-o',join(dir,'pool'),'-lpthread'],{stdio:'inherit'})
    const [threads,sleeps]=execFileSync(join(dir,'pool'),{encoding:'utf8'}).trim().split(' ').map(Number)
    console.log({threads,sleeps})
    assert.ok(sleeps<20,'the caller slept '+sleeps+' times in 100 loops')
    execFileSync('tools/workspace',[dir])
    cpSync('test/navigation',join(dir,'app'),{recursive:true})
    const config=join(dir,'workspace.blood')
    writeFileSync(config,readFileSync(config,'utf8').replace('] }',', "app"] }'))
    execFileSync('tools/lower/build',[dir,'app','navigation.root','--release','--emit','cdylib','-o','navigation.so'],{stdio:'inherit'})
    const native=execFileSync('python3',['-c',`
import ctypes as c,json
lib=c.CDLL('./navigation.so')
lib.game.restype=c.c_uint64
game=c.c_uint64(lib.game())
out=(c.c_float*1024)()
levels=[]
for i in range(5):
    lib.level(i)
    status=lib.path(out,c.c_uint64(1024))
    levels.append([status!=2,status,out[0]])
lib.floorCase()
lib.start(20)
for i in range(120):
    lib.tick(game,out,c.c_uint64(1024))
assert all(out[j*3]>-10 for j in range(20))
lib.members(7,out,c.c_uint64(1024))
assert out[0]==1 and out[1]>0, ('maxJobWorkers 1',out[0],out[1])
lib.members(8,out,c.c_uint64(1024))
assert 1<=out[0]<=4 and out[1]>0, ('maxJobWorkers 4',out[0],out[1])
print(json.dumps(levels))
`],{cwd:dir})
    assert.deepEqual(JSON.parse(native),levels)
    console.log('Linux player moved 20 transforms and matched five Wasm paths')
    // The crowd runs on worker threads on Linux (tools/recast/parallel.h) and on one thread in Wasm: 300 agents
    // must stand at the same places, bit for bit.
    const crowd=new WebAssembly.Instance(module).exports
    crowd.__wasm_call_ctors()
    const app=crowd.game(), buffer=crowd.blood_alloc(4096,16)
    crowd.level(0)
    crowd.start(300)
    for(let i=0;i<120;i++) crowd.tick(app,buffer,1024)
    const places=execFileSync('python3',['-c',`
import ctypes as c,os,sys
lib=c.CDLL('./navigation.so')
lib.game.restype=c.c_uint64
game=c.c_uint64(lib.game())
out=(c.c_float*1024)()
lib.level(0)
lib.start(300)
threads=len(os.listdir("/proc/self/task"))
for i in range(120):
    lib.tick(game,out,c.c_uint64(1024))
# Allow one pool for all four crowd loops and one for Box3D in the player loop.
cpus=len(os.sched_getaffinity(0))
box=max(1,min(8,cpus//2))
crowd=min(12,cpus)
assert len(os.listdir("/proc/self/task")) <= threads+(box-1)+(crowd-1)
sys.stdout.buffer.write(bytes(out)[:3600])
`],{cwd:dir})
    assert.ok(places.equals(Buffer.from(crowd.memory.buffer,buffer,3600)),'the Linux crowd differs from the Wasm crowd')
    console.log('300 agents at the same places after 120 frames, bit for bit')
  }
  buildCases(module)
  memberCases(module)
  enemyCases(module)
  trafficCases(module)
  optionCases(module)
  detailCases(module)
  const unity=JSON.parse(readFileSync('test/golden/navigation/values.json'))
  function check(key,got){
    const expected=unity[key]
    assert.deepEqual(got.slice(0,2),expected.slice(0,2),key)
    assert.ok(Math.abs(got[2]-expected[2])<=expected[2]*.03,key+' '+got+' vs '+expected)
  }
  levels.forEach((value,i)=>{
    check('level'+i,value)
    assert.equal(valid[i],unity['valid'+i])
    assert.equal(unloaded[i],unity['removed'+i])
  })
  assert.deepEqual(settings.slice(0,11),unity.settings.map(Math.fround))
  assert.deepEqual(settings.slice(11),unity.triangles.map(Number))
  assert.deepEqual(link,unity.link)
  assert.deepEqual(queries,unity.queries.map(Number))
  assert.deepEqual([...requested,...stopped],unity.stopped)
  assert.deepEqual(detached,unity.detached)
  assert.deepEqual(moving,[...unity.moving,unity.reset,...unity.route])
  assert.deepEqual(brake,unity.brake)
  assert.ok(Math.abs(stopX-unity.stopX)<=1e-6+1e-5*Math.abs(unity.stopX))
  check("linked",linked)
  check("expensive",[cost[1]!==2,cost[1],cost[0]])
  assert.deepEqual(cost.slice(2,4),unity.cost.map(Number))
  assert.deepEqual(cost.slice(4),unity.agentCost.map(Number))
  check("disabled",disabled)
  check("mesh",[area[6]!==2,area[6],area[5]])
  assert.deepEqual(area.slice(0,5),unity.area.map(Number))
  assert.equal(!!area[7],unity.unloaded)
  assert.deepEqual(area.slice(8).map(Boolean),[...unity.pair,...unity.single,unity.empty])
  assert.equal(removed,unity.linkRemoved)
  assert.deepEqual([sources,true],unity.sources)
  check('carved',carved)
  check('restored',restored)
  assert.ok(carved[2]>restored[2])
  assert.ok(frame<=600 && Math.abs(frame/unity.arrival[0]-1)<=.1)
  assert.ok(gap>=.95)
  if(process.argv.includes('--speed')){
    const summary=samples=>{
      assert.ok(samples.length===180 && samples.every(x=>x>0))
      samples.sort((a,b)=>a-b)
      return {median:samples[90],p95:samples[171]}
    }
    const speed=new WebAssembly.Instance(module).exports
    speed.__wasm_call_ctors()
    const app=speed.game(), buffer=speed.blood_alloc(4096,16)
    speed.level(0)
    speed.start(300)
    for(let i=0;i<60;i++) speed.tick(app,buffer,1024)
    const samples=[]
    console.log('INVALID AC-4, shared desktop, process CPU ms/frame, 300 agents',loadavg())
    for(let i=0;i<180;i++){
      const start=process.cpuUsage()
      speed.tick(app,buffer,1024)
      const {user,system}=process.cpuUsage(start)
      samples.push((user+system)/1000)
    }
    assert.ok(new Float32Array(speed.memory.buffer,buffer,1)[0]>-12)
    console.log('Wasm',summary(samples))
    const project=join(dir,'unity')
    execFileSync('sh',['test/navigation/speed/build',project],{stdio:'inherit'})
    const file=join(dir,'cpu.txt')
    console.log('Unity load',loadavg())
    execFileSync(join(project,'out/Crowd'),['-batchmode','-nographics','-logFile',join(dir,'player.log')],{
      env:{...process.env,UA017_OUT:file},timeout:60000
    })
    console.log('Unity Mono release',summary(readFileSync(file,'utf8').trim().split('\n').map(Number)))
  }
} finally {rmSync(dir,{recursive:true,force:true})}
