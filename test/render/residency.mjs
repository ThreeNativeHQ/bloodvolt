import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {cpSync,writeFileSync,readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {join} from 'node:path'
import {tmpdir} from 'node:os'

const golden='test/golden/render/residency/'
const cases=JSON.parse(readFileSync(golden+'values.json'))
assert.deepEqual(cases.gi25,[25,0,true])
assert.deepEqual(cases.gi100,[100,0,true])
assert.deepEqual(readFileSync(golden+'gi25.png'),readFileSync(golden+'gi100.png'))
const dir=mkdtempSync(join(tmpdir(),'ua006h-'))
try {
  const file=join(dir,'residency.wasm')
  const source='test/render/residency/unity/mips.png'
  const fixture=join(dir,'app')
  cpSync('test/render/residency/app',fixture,{recursive:true})
  const image=join(fixture,'assets/Resources/mips.png')
  cpSync(source,image)
  writeFileSync(image+'.meta','TextureImporter:\n  streamingMipmaps: 1\n')
  execFileSync('tools/runtime/build',[fixture,'residency.root',file],{stdio:'inherit'})
  const module=new WebAssembly.Module(readFileSync(file))
  const app=()=>new WebAssembly.Instance(module).exports
  for(const [key,[count,hits]] of Object.entries(cases)) if(key.startsWith('hits')) {
    assert.equal(count,8)
    assert.equal(app().hits(Number(key.slice(4))),hits,key)
  }
  const e=app()
  const png=readFileSync(source)
  const size=BigInt(png.length)
  const ptr=e.cells(size)
  new Uint8Array(e.memory.buffer).set(png,Number(ptr))
  let at=Number(e.mips(ptr,size))
  for(const [key,row] of Object.entries(cases)) if(key.startsWith('mip')) {
    const actual=Array.from(new Int32Array(e.memory.buffer,at,8))
    assert.deepEqual(actual,[...row.map(Number),1024>>row[3]],key)
    at+=32
  }
  console.log('Residency, uploaded widths, collision budgets and GI controls passed')
} finally {rmSync(dir,{recursive:true,force:true})}
