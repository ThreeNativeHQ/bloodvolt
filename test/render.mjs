import "./render/brdf/compare.mjs"
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {join} from 'node:path'
import {tmpdir} from 'node:os'
const dir=mkdtempSync(join(tmpdir(),'ua006-'))
try {
  const file=join(dir,'render.wasm')
  execFileSync('tools/runtime/build',['test/render/app','rendercase.root',file],{stdio:'inherit'})
  const module=new WebAssembly.Module(readFileSync(file))
  const e=new WebAssembly.Instance(module).exports
  function jsonResult(address) {
    const ptr=Number(address)
    const size=new DataView(e.memory.buffer).getUint32(ptr,true)
    return JSON.parse(new TextDecoder().decode(new Uint8Array(e.memory.buffer,ptr+4,size)))
  }
  for(const name of ['values','views','properties','settings','enums','extra','lens','bindings','advanced','targets','passes','buffers','bufferViews','commands','resources','skinBuffers','qualityDraw','realtime','immediate','batching']) {
    const path=name==='values'?'':name==='views'?'components/':name+'/'
    const cases=JSON.parse(readFileSync('test/golden/render/'+path+'values.json'))
    if(name==='immediate'){
      assert.deepEqual(jsonResult(e.qualityNames()),cases.levels)
      delete cases.levels
    }
    if(name==='passes'){
      assert.deepEqual(jsonResult(e.passNames()),cases.passNames)
      delete cases.passNames
    }
    if(name==='advanced'){
      assert.deepEqual(jsonResult(e.names()),cases.names)
      delete cases.names
    }
    const app=name==='realtime'?new WebAssembly.Instance(module).exports:e
    const ptr=Number(app[name]())
    const actual=new Float32Array(app.memory.buffer,ptr,Object.values(cases).flat(3).length)
    let offset=0
    for(const [key,fields] of Object.entries(cases)){
      const expected=[fields].flat(2)
      const got=actual.slice(offset,offset+expected.length)
      offset+=expected.length
      const compare=()=>expected.forEach((v,i)=>assert.ok(Math.abs(got[i]-v)<=1e-6+1e-5*Math.abs(v),
        key+' '+i+' got '+got[i]+' expected '+v))
      compare()
    }
    assert.equal(actual.length,offset)
  }
  const actual=jsonResult(e.shaders())
  const golden=JSON.parse(readFileSync('test/golden/render/shaders/values.json'))
  assert.deepEqual(Object.keys(actual),Object.keys(golden))
  for(const [key,row] of Object.entries(golden)){
    const got=[actual[key]].flat(2)
    const expected=[row].flat(2)
    assert.equal(got.length,expected.length,key)
    expected.forEach((v,i)=>typeof v==='number'
      ? assert.ok(Math.abs(got[i]-v)<=1e-6+1e-5*Math.abs(v),key+' '+i+' got '+got[i]+' expected '+v)
      : assert.equal(got[i],v,key+' '+i))
  }
} finally {rmSync(dir,{recursive:true,force:true})}
await import('./render/calls.mjs')
if(process.env.DISPLAY)await import('./render/picture.mjs')
else execFileSync('xvfb-run',['-a',process.execPath,'test/render/picture.mjs'],{stdio:'inherit'})
