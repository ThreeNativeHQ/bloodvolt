import assert from 'node:assert/strict'
import {execFileSync,spawn} from 'node:child_process'
import {once} from 'node:events'
import {existsSync,readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {join,resolve} from 'node:path'
import {loadavg,tmpdir} from 'node:os'

if(!process.env.DISPLAY){
  execFileSync('xvfb-run',['-a',process.execPath,process.argv[1]],{stdio:'inherit'})
  process.exit(0)
}

const dir=mkdtempSync(join(tmpdir(),'ua006-speed-'))
const run=(bin,args,env={})=>execFileSync(bin,args,{env:{...process.env,...env},stdio:'inherit',timeout:120000})
const player=resolve('.blood/ua006/out/cubes')
function stats(label,x) {
  assert.ok(x.length>=100 && x.every(v=>Number.isFinite(v)&&v>0))
  x.sort((a,b)=>a-b)
  const median=x[Math.floor(x.length/2)]
  console.log({label,frames:x.length,median,p95:x[Math.floor(x.length*.95)]})
  return median
}
let lock
try {
  if(!existsSync(player))run('sh',['test/render/speed/build'])
  run('tools/native/build',['test/render/moving',dir])
  const host=join(dir,'threeblood-host')
  lock=spawn('flock',['/tmp/threeblood-gpu.lock','sh','-c','echo ready; cat >/dev/null'])
  await once(lock.stdout,'data')
  const csv=join(dir,'host.csv'),out=join(dir,'unity.txt')
  console.log({load:loadavg()})
  run(host,[join(dir,'app.so')],
    {STRESS_MODE:'measure',STRESS_SETTLE:'2',STRESS_PROFILE:'5',STRESS_OUT:csv,STRESS_UNCAPPED:'1'})
  const native=stats('native CPU ms',readFileSync(csv,'utf8').trim().split('\n').slice(1).map(row=>Number(row.split(',')[1])))
  console.log({load:loadavg()})
  run(player,['-force-vulkan','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',join(dir,'unity.log')],{UA006_OUT:out})
  const unity=stats('Unity Mono release main thread CPU ms',readFileSync(out,'utf8').trim().split('\n').map(Number))
  assert.ok(native<=unity/2,`native ${native} ms exceeds half of Unity ${unity/2} ms`)
} finally {lock?.stdin.end();rmSync(dir,{recursive:true,force:true})}
