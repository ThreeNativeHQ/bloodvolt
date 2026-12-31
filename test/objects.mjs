import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync,readFileSync,rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
let module
export function build(){
  const dir=mkdtempSync(join(tmpdir(),'ua003-')), file=join(dir,'objects.wasm')
  try {
    execFileSync('tools/runtime/build',['test/objects/app','objects.root',file],{stdio:'inherit'})
    module=new WebAssembly.Module(readFileSync(file))
    return new WebAssembly.Instance(module).exports
  } finally {rmSync(dir,{recursive:true,force:true})}
}
if(import.meta.url===new URL(process.argv[1],'file:').href){
  const unity=JSON.parse(readFileSync('test/golden/objects/values.json'))
  const source=["query","primitive","scene","transform"].map(s=>readFileSync(`src/core/${s}.blood`,"utf8")).join("\n")
  const enums=["FindObjectsInactive","HideFlags","PrimitiveType","LoadSceneMode","LocalPhysicsMode","UnloadSceneOptions","SendMessageOptions","Space"]
  enums.forEach((type,i)=>{
    const flags=[...source.matchAll(/pub const HideFlags\.(\w+):i32=(\d+)/g)]
    const names=type==="HideFlags"?flags.map(m=>m[1]):source.split(`pub enum ${type} { `)[1].split(" }")[0].replaceAll("r#","").split(", ")
    assert.deepEqual(names,unity.enumNames[i])
    assert.deepEqual(type==="HideFlags"?flags.map(m=>Number(m[2])):names.map((_,index)=>index),unity.enums[i])
  })
  const app=build(), base=Number(app.components())
  assert.deepEqual(Array.from(new BigUint64Array(app.memory.buffer,base,16),Number),
    [...unity.components,...unity.dead.slice(0,2),unity.before,unity.after.every(Boolean)].map(Number))
  const space=Number(app.space())
  const values=new Float32Array(app.memory.buffer,space,66)
  ;[...unity.space,...unity.detach,...unity.look].flat().forEach((x,i)=>assert.ok(Math.abs(values[i]-Number(x))<=1e-6+1e-5*Math.abs(x),`space ${i} got ${values[i]} expected ${x}`))
  app.scene()
  const ptr=app.setup(50n,0n)
  const root=Number(app.roots(ptr))
  assert.deepEqual(Array.from(new BigUint64Array(app.memory.buffer,root,8),Number),unity.scene.map((v,i)=>i?Number(v):Number(v==="Tree")))
  for(let n=0;n<200;n++){
    app.edit(ptr,...unity['edit'+n].map(BigInt))
    unity['tree'+n].forEach((row,i)=>{
      assert.equal(app.row(ptr,BigInt(i),BigInt(base)),row?1n:0n)
      if(!row)return
      const actual=new Float32Array(app.memory.buffer,base,30)
      row.flat().forEach((v,j)=>{
        const tolerance=j>=10&&j<=13?0:1e-6+1e-5*Math.abs(v)
        assert.ok(Math.abs(actual[j]-Number(v))<=tolerance,`edit ${n} node ${i} field ${j}: ${actual[j]} expected ${v}`)
      })
    })
  }
  const tree=Number(app.hierarchy())
  const actual=new Float32Array(app.memory.buffer,tree,60)
  const fields=["first","last","local","world","points","invpoints","dirs","invdirs","vectors","invvectors","detached"]
  fields.map(k=>unity[k]).flat(2).forEach((v,j)=>assert.ok(Math.abs(actual[j]-Number(v))<=1e-6+1e-5*Math.abs(v),`hierarchy ${j} got ${actual[j]} expected ${v}`))
  const settings=Number(app.settings())
  assert.deepEqual([...new Int32Array(app.memory.buffer,settings,25)],
    [unity.layers,unity.mask,unity.settings,unity.scenes,unity.merged,unity.persist].flat().map(v=>typeof v==="string"?Number(["Default","","DontDestroyOnLoad"].includes(v)):Number(v)))
  const results=Number(app.queries())
  const expected=[...unity.clone,...unity.find,...unity.query,...unity.message].map(v=>typeof v==="string"?Number(["Player","Parent(Clone)"].includes(v)):Number(v))
  assert.deepEqual(Array.from(new BigUint64Array(app.memory.buffer,results,expected.length),Number),expected)
  app.owned()
  const extras=Number(app.extras())
  const [count,error,missing,index,path,api,decimal,hex]=unity.lookup
  assert.deepEqual([...new BigUint64Array(app.memory.buffer,extras,25)],
    [...unity.flags,count,missing,index===-1,path==="",api,decimal==="1234:0",hex==="4D2:0",...unity.loadable,...unity.batch,...unity.events,...unity.async.map(v=>typeof v==="string"?v==="batch (Clone)":v)].map(BigInt))
  const plain=Number(app.plain())
  assert.deepEqual([...new BigUint64Array(app.memory.buffer,plain,4)],[...unity.plain,...unity.missingLoad].map(BigInt))
  assert.equal(app.batch(),BigInt(Number(unity.batched[0])+2*Number(unity.batched[1])))
  assert.equal(error,"ArgumentException")
  const second=new WebAssembly.Instance(module).exports
  second.levels()
  assert.throws(()=>second.invalid(),WebAssembly.RuntimeError)

  assert.throws(()=>app.dead(),WebAssembly.RuntimeError)
  const cause=new Uint8Array(app.memory.buffer)[app.__blood_last_trap_ptr()]
  assert.equal(({18:"MissingReferenceException"})[cause],unity.dead[2])
  console.log('Unity matched 200 edits × 50 objects')
  if(process.env.DISPLAY)await import("./objects/picture.mjs")
  else execFileSync("xvfb-run",["-a",process.execPath,"test/objects/picture.mjs"],{stdio:"inherit"})
  if(process.platform==='linux')await import('./objects/trap.mjs')
  else console.log('objects/trap: Linux only, skipped')
}
