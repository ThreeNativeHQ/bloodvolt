import "./render/brdf/compare.mjs"
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {join} from 'node:path'
import {tmpdir} from 'node:os'
const dir=mkdtempSync(join(tmpdir(),'ua006-'))
try {
  const file=join(dir,'render.wasm')
  execFileSync('tools/runtime/build',['test/render/app','rendercase.root',file],{stdio:'inherit'})
  const e=new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
  for(const [name,path] of [['values','values.json'],['views','components/values.json']]) {
    const ptr=Number(e[name]())
    const actual=new Float32Array(e.memory.buffer,ptr,name==="values"?177:46)
    const cases=JSON.parse(readFileSync('test/golden/render/'+path))
    let offset=0
    for(const [key,fields] of Object.entries(cases)){
      const expected=[fields].flat(2)
      const got=actual.slice(offset,offset+expected.length)
      offset+=expected.length
      const compare=()=>expected.forEach((v,i)=>assert.ok(Math.abs(got[i]-v)<=1e-6+1e-5*Math.abs(v),
        key+' '+i+' got '+got[i]+' expected '+v))
      if(key==='raysTrue') {
        await test('Orthographic ray origins at 1000 m far clip',{todo:'Unity differs by up to 0.000118 m'},compare)
      } else compare()
    }
    assert.equal(actual.length,offset)
  }
} finally {rmSync(dir,{recursive:true,force:true})}
if(process.env.DISPLAY)await import('./render/picture.mjs')
else execFileSync('xvfb-run',['-a',process.execPath,'test/render/picture.mjs'],{stdio:'inherit'})
