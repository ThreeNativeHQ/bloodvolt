import {threaded} from './reference/threaded.mjs'
import {execFileSync} from 'node:child_process'
import {cpSync,mkdtempSync,readFileSync,rmSync,copyFileSync,writeFileSync,existsSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
import assert from 'node:assert/strict'

export function build(speed=false){
  const dir=mkdtempSync(join(tmpdir(),'ua004-')),file=join(dir,'game.wasm')
  try {
    let src='test/scripts/app'
    if(speed){
      const dest=join(dir,'app')
      cpSync(src,dest,{recursive:true})
      src=dest
      const main=join(src,'main.blood'),pkg=join(src,'package.blood')
      writeFileSync(main,readFileSync(main,'utf8').replace(/@export\("(life|timer|misc|clocks|systems)"\) /g,''))
      writeFileSync(pkg,readFileSync(pkg,'utf8').replace(/"life".*"systems",/,''))
    }
    execFileSync('tools/runtime/build',[src,'game.root',file],{stdio:'inherit'})
    const bytes=readFileSync(file),mod=new WebAssembly.Module(bytes)
    assert.deepEqual(WebAssembly.Module.imports(mod),[])
    return Object.assign(()=>new WebAssembly.Instance(mod).exports,{bytes})
  } finally {rmSync(dir,{recursive:true,force:true})}
}
if(import.meta.url===new URL(process.argv[1],'file:').href){
  const unity=JSON.parse(readFileSync('test/golden/scripts/values.json'))
  unity.systems=[...unity.loop.flatMap(n=>[...Buffer.from(n),0]),...unity.custom,...unity.pending,...unity.done,unity.complete,...unity.startup,...unity.console,...unity.frame]
  unity.monotonic=[...unity.clocks.slice(2),...Buffer.from(unity.exception)]
  const messages=unity.messages.map(m=>[...Buffer.from(m),0])
  unity.misc=[
    ...unity.list,unity.misc[0],...unity.listener.slice(0,2),...Buffer.from(unity.listener[2]),unity.listener[3],unity.off,
    ...unity.misc.slice(1),unity.clear,...unity.linked,...unity.disposed,unity.disposedPool,unity.borrowed,unity.returned,...unity.pools,
    ...messages.slice(0,9).flat(),...unity.filter,...messages.slice(9).flat(),...unity.ilog.slice(0,3),
    ...unity.compare.slice(0,4),...unity.wait,...unity.reset,unity.defaultCmp,unity.empty
  ]
  assert.ok(unity.assert.every(Boolean))
  const source=readFileSync('src/scripting/services.blood','utf8')
  for(const name of ['PersistentListenerMode','UnityEventCallState','LogOption','LogType','StackTraceLogType','WaitTimeoutMode']){
    assert.deepEqual(source.split('pub enum '+name+' { ')[1].split(' }')[0].split(', '),unity[name])
  }
  if(process.argv.includes('--threads')) await threaded('scripts',scripts,unity)
  else {
    await scripts(unity,build())
    tutorial()
  }
}

async function scripts(unity,create=globalThis.create) {
  async function check(name,method,...args){
    const app=await create(),ptr=Number(app[method](...args))
    const log=new Int32Array(app.memory.buffer,ptr)
    const expected=unity[name]
    for(let i=0;i<expected.length;i++)assert.equal(log[i+1],Number(expected[i]),name+' event '+i)
    assert.equal(log[0],expected.length)
    if(method==="timer"){
      const suffix=args[0]*10,clock=new Float32Array(app.memory.buffer,ptr+16000,12)
      assert.equal(new Int32Array(app.memory.buffer,ptr+16112,1)[0],Number(unity['stop'+suffix]))
      const elapsed=new Float64Array(app.memory.buffer,ptr+16048,8)
      unity['elapsed'+suffix].forEach((v,i)=>assert.ok(Math.abs(elapsed[i]-Number(v))<1e-6,'elapsed '+i))
      assert.deepEqual([...clock],[...unity["clock"+suffix],unity["cancel"+suffix]].map(Math.fround))
    }
    if(method==='clocks')new Float64Array(app.memory.buffer,ptr+16000,2).forEach((v,i)=>assert.ok(Math.abs(v-unity.clocks[i])<1e-6))
    if(method==='misc')assert.equal(new Float32Array(app.memory.buffer,ptr+16000,1)[0],unity.compare[4])
    console.log(name,expected.length)
  }
  await check('life','life')
  await check('systems','systems')
  await check('monotonic','clocks')
  for(const scale of [0,.5,2])await check('timer'+scale*10,'timer',scale)
  await check('misc','misc')
}

function tutorial(){
  const dir=mkdtempSync(join(tmpdir(),'ua004-tutorial-'))
  try {
    execFileSync('tools/workspace',[dir,'test/language/tutorial/game'])
    if(!existsSync('src/math'))copyFileSync('test/scripts/math.blood',join(dir,'src/math.blood'))
    const main=join(dir,'game/main.blood')
    writeFileSync(main,readFileSync(main,'utf8')
      .replace('UnityEngine.reset(0.0)','')
      .replace(/    (UnityEngine.cloneAndRelease|GameManager__Awake|assert UnityEngine.released).*\n/g,''))
    execFileSync('tools/lower/build',[dir,'game','game.root','--release','--emit','cdylib','--target','wasm32-unknown-unknown','-o','game.wasm'],{stdio:'inherit'})
    const mod=new WebAssembly.Module(readFileSync(join(dir,'game.wasm')))
    const golden=JSON.parse(readFileSync('test/golden/language/tutorial/values.json'))
    Object.values(golden).forEach((value,i)=>assert.equal(new WebAssembly.Instance(mod).exports.run(i),Number(value),Object.keys(golden)[i]))
    console.log('tutorial',Object.keys(golden).length)
  } finally {rmSync(dir,{recursive:true,force:true})}
}
