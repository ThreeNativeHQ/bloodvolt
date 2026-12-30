// Reproduce the extra axis-switching case independently of the fixed-axis runs.
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync,readFileSync,rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'

const dir=mkdtempSync(join(tmpdir(),'ua014-axes-'))
try {
    const file=join(dir,'particles.wasm')
    execFileSync('tools/runtime/build',['test/particles/app','game.root',file],{stdio:'inherit'})
    const e=new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
    const start=Number(e.motion())
    const {orbitAxes}=JSON.parse(readFileSync('test/golden/particles/values.json'))
    const positions=new Float32Array(e.memory.buffer,start+3925*4,orbitAxes.length)
    const errors=orbitAxes.map((v,i)=>Math.abs(v-positions[i]))
    const misses=errors.filter((d,i)=>!(d<=1e-6+Math.abs(orbitAxes[i])*1e-5))
    console.log('Changing-axis orbit, 300 frames',misses.length,'outside gate, max error',Math.max(...errors))
    assert.equal(misses.length,0)
} finally { rmSync(dir,{recursive:true,force:true}) }
