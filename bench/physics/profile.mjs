// Expose each stage separately in a disposable build. The shipped step has no clock imports.
import {execFileSync,spawn} from 'node:child_process'
import {once} from 'node:events'
import {cpSync,mkdtempSync,readFileSync,rmSync,writeFileSync,appendFileSync} from 'node:fs'
import {loadavg,tmpdir} from 'node:os'
import {join} from 'node:path'
process.chdir(new URL('../..',import.meta.url).pathname)
const dir=mkdtempSync(join(tmpdir(),'ua022-profile-'))
const phases=['prepare','broad','narrow','solveStep','finish']
try {
  execFileSync('tools/workspace',[dir])
  cpSync('test/physics',join(dir,'app'),{recursive:true})
  const edit=(file,f)=>writeFileSync(join(dir,file),f(readFileSync(join(dir,file),'utf8')))
  edit('workspace.blood',s=>s.replace('] }',', "app"] }'))
  edit('app/package.blood',s=>s.replace('"step"',phases.map(p=>JSON.stringify(p)).join(',')+',"work","step"'))
  for(const p of phases)
    appendFileSync(join(dir,'app/main.blood'),`\n@export("${p}")\npub fn bench_${p}() { UnityEngine.physicsProfile${p}() }\n`)
  appendFileSync(join(dir,'src/physics/solver.blood'),phases.map(p=>
    `\npub fn physicsProfile${p}() { physicsWorld().edit { w => physics${p[0].toUpperCase()+p.slice(1)}(mut w,0.02f32) } }\n`).join(''))
  appendFileSync(join(dir,'app/main.blood'),'\n@export("work")\npub fn work() -> u64 { UnityEngine.physicsProfileWork() }\n')
  appendFileSync(join(dir,'src/physics/solver.blood'),'\npub fn physicsProfileWork() -> u64 { physicsWorld().edit { w => w.batches.len()*w.passes.to_u64()*2 } }\n')
  execFileSync('tools/lower/build',[dir,'app','physics_test.root','--release','--emit','cdylib','--target','wasm32-unknown-unknown','-o','bench.wasm'],{stdio:'inherit'})
  const module=new WebAssembly.Module(readFileSync(join(dir,'bench.wasm')))
  const lock=spawn('flock',['/tmp/threeblood-gpu.lock','sh','-c','echo ready; cat >/dev/null'])
  await once(lock.stdout,'data')
  try {
    for(let run=0;run<2;run++){
      const e=new WebAssembly.Instance(module).exports
      e.__wasm_call_ctors()
      e.setup(1)
      const samples=phases.map(()=>new Float64Array(500)),load=loadavg()
      const cost=[]
      for(let i=0;i<500;i++)for(let j=0;j<phases.length;j++){
        const f=e[phases[j]],t=performance.now()
        f()
        samples[j][i]=(performance.now()-t)*1000
        // Charge the entire solve (including warm start and integration) to bias and relax.
        if(phases[j]==='solveStep'){
          const work=Number(e.work())
          if(work)cost.push(samples[j][i]*1000/work)
        }
      }
      cost.sort((a,b)=>a-b)
      const median_us=Object.fromEntries(phases.map((p,j)=>[p,Math.round(samples[j].sort()[250])]))
      console.log({run,load,median_us,nsPerManifoldPass:cost[Math.floor(cost.length/2)],top:e.top()})
    }
  } finally {lock.stdin.end()}
} finally {rmSync(dir,{recursive:true,force:true})}
