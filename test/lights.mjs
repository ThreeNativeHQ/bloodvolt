import './lights/fit.mjs'
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {join} from 'node:path'
import {tmpdir} from 'node:os'

const rows=JSON.parse(readFileSync('test/golden/lights/values.json'))
const dir=mkdtempSync(join(tmpdir(),'ua007-'))
try {
  const file=join(dir,'lights.wasm')
  execFileSync('tools/runtime/build',['test/lights/app','lightcase.root',file],{stdio:'inherit'})
  const e=new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
  const ptr=Number(e.values())
  const data=new Float32Array(e.memory.buffer,ptr,277)
  let offset=0
  for(const [key,row] of Object.entries(rows)){
    if(/^(direct|Point|Spot|ambient\d|reflection\d|sunTurnProbe)/.test(key))continue
    for(const v of [row].flat(2)){
      const got=data[offset++]
      assert.ok(Math.abs(got-v)<=1e-6+1e-5*Math.abs(v),key+' got '+got+' expected '+v)
    }
  }
  assert.equal(offset,data.length)
  console.log({offset})
} finally {rmSync(dir,{recursive:true,force:true})}
if(process.env.DISPLAY)await import('./lights/picture.mjs')
else execFileSync('xvfb-run',['-a',process.execPath,'test/lights/picture.mjs'],{stdio:'inherit'})
