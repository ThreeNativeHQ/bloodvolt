import {build} from './scripts.mjs'
import {execFileSync,spawn} from 'node:child_process'
import {once} from 'node:events'
import {loadavg} from 'node:os'
import {existsSync,copyFileSync,mkdirSync} from 'node:fs'
import assert from 'node:assert/strict'

const player='.blood/scripts-speed/Build/bench'
if(!existsSync(player+'_Data/il2cpp_data/Metadata/global-metadata.dat'))
  execFileSync('sh',['test/scripts/build-speed'],{stdio:'inherit'})
const probeDir=".blood/ua004-probe"
mkdirSync(probeDir,{recursive:true})
if(!existsSync(probeDir+"/node_modules/wabt"))execFileSync("npm",["install","--prefix",probeDir,"--ignore-scripts","--no-audit","--no-fund","wabt@1.0.39"])
copyFileSync(".tools/threeblood/test/reference/instrument.mjs",probeDir+"/instrument.mjs")
const {instrument}=await import("../"+probeDir+"/instrument.mjs")
const create=build(true),app=create()
const instrumented=await instrument(create.bytes)
console.log("instrumented",create.bytes.length)
const probe=new WebAssembly.Instance(instrumented).exports
probe.setup()
for(let i=0;i<200;i++)probe.tick()
const before=probe.allocations.value
for(let i=0;i<600;i++)probe.tick()
assert.equal(probe.allocations.value,before)
console.log("600 warm frames, zero allocations")
app.setup()
const lock=spawn('flock',['/tmp/threeblood-gpu.lock','sh','-c','echo ready; cat >/dev/null'])
await once(lock.stdout,'data')
try {
  console.log('load',loadavg())
  const log=execFileSync(player,['-batchmode','-nographics','-logFile','-'],{encoding:'utf8',timeout:60000})
  const end=log.match(/SCRIPT_END (\d+) (True|False)/),next=log.match(/SCRIPT_YIELD (\d+)/)
  assert.ok(end && next)
  const sample=create(),ptr=Number(sample.endSteps())
  const isDebugBuild=Number(end[2]==="True")
  const [count,endFrame,debug,nextFrame]=new Int32Array(sample.memory.buffer,ptr,4)
  assert.equal(count,3)
  assert.equal(endFrame,Number(end[1]),"WaitForEndOfFrame resume")
  assert.equal(debug,isDebugBuild)
  assert.equal(nextFrame,Number(next[1]),"YieldInstruction resume")
  const match=log.match(/SCRIPT_RESULT (\d+) ([\d.]+) ([\d.]+)/)
  assert.ok(match,log.slice(-500))
  const [,sum,median,p95]=match.map(Number)
  assert.equal(sum,102000000)
  for(let i=0;i<200;i++)app.tick()
  const memory=app.memory.buffer
  const times=new Float64Array(10000)
  for(let i=0;i<times.length;i++){
    const start=performance.now()
    app.tick()
    times[i]=(performance.now()-start)*1000
  }
  times.sort()
  assert.equal(app.sum(),sum)
  assert.ok(app.memory.buffer===memory)
  console.log({median,p95,wasm:times[5000],wasm95:times[9500],bytes:memory.byteLength,sum})
  assert.ok(times[5000]<=median/2)
} finally {lock.stdin.end()}
