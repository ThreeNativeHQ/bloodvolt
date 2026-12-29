// Expose each stage separately in a disposable build. The shipped step has no clock imports.
import {execFileSync,spawn} from 'node:child_process'
import {once} from 'node:events'
import {cpSync,mkdtempSync,readFileSync,rmSync,writeFileSync,appendFileSync} from 'node:fs'
import {loadavg,tmpdir} from 'node:os'
import {join} from 'node:path'
process.chdir(new URL('../..',import.meta.url).pathname)
const dir=mkdtempSync(join(tmpdir(),'ua023-profile-'))
const phases=['prepare','solveStep','finish']
try {
  execFileSync('tools/workspace',[dir])
  cpSync('test/physics',join(dir,'app'),{recursive:true})
  const edit=(file,f)=>writeFileSync(join(dir,file),f(readFileSync(join(dir,file),'utf8')))
  edit('workspace.blood',s=>s.replace('] }',', "app"] }'))
  edit('app/package.blood',s=>s.replace('"step"',phases.map(p=>JSON.stringify(p)).join(',')+',"step"'))
  for(const p of phases)
    appendFileSync(join(dir,'app/main.blood'),`\n@export("${p}")\npub fn bench_${p}() { UnityEngine.physicsProfile${p}() }\n`)
  appendFileSync(join(dir,'src/physics/solver.blood'),phases.map(p=>
    `\npub fn physicsProfile${p}() { physicsWorld().edit { w => physics${p[0].toUpperCase()+p.slice(1)}(mut w,0.02f32) } }\n`).join(''))
  execFileSync('tools/lower/build',[dir,'app','physics_test.root','--release','--emit','cdylib','--target','wasm32-unknown-unknown','-o','bench.wasm'],{stdio:'inherit'})
  const module=new WebAssembly.Module(readFileSync(join(dir,'bench.wasm')))
  const lock=spawn('tools/gpu-lock',['sh','-c','echo ready; cat >/dev/null'])
  await once(lock.stdout,'data')
  try {
    for(let run=0;run<2;run++){
      const e=new WebAssembly.Instance(module).exports
      e.__wasm_call_ctors()
      e.setup(1)
      const samples=phases.map(()=>new Float64Array(500)),load=loadavg()
      for(let i=0;i<500;i++)for(let j=0;j<phases.length;j++){
        const f=e[phases[j]],t=performance.now()
        f()
        samples[j][i]=(performance.now()-t)*1000
      }
      const median_us=Object.fromEntries(phases.map((p,j)=>[p,Math.round(samples[j].sort()[250])]))
      console.log({run,load,median_us,top:e.top()})
    }
  } finally {lock.stdin.end()}
} finally {rmSync(dir,{recursive:true,force:true})}
