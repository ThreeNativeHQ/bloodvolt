import {execFileSync} from 'node:child_process'
import {copyFileSync, mkdtempSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
import {browser} from './browser.mjs'

// Run the same Unity comparisons in Chromium. A new instance resets the script log.
export async function threaded(name,check,data) {
  const dir=mkdtempSync(join(tmpdir(),'ua028-'+name+'-'))
  try {
    execFileSync('tools/runtime/build',['test/'+name+'/app','game.root',join(dir,'app.wasm')],
      {stdio:'inherit',env:{...process.env,WEB_SOLVER:'1'}})
    for(const file of ['threads.js','thread.js'])
      copyFileSync(join(process.env.THREEBLOOD??'.tools/threeblood','host/web/gpu',file),join(dir,file))
    await browser(dir,async page=>{
      await page.evaluate(async()=>{
        const {instantiate}=await import('./threads.js')
        const module=await WebAssembly.compileStreaming(fetch('./app.wasm'))
        if(!WebAssembly.Module.imports(module).some(i=>i.kind==='memory')) throw Error('Expected shared memory')
        globalThis.create=()=>instantiate(module)
        const assert=(ok,msg)=>{if(!ok) throw Error(msg??'Assertion failed')}
        assert.ok=assert
        assert.equal=(a,b,msg)=>assert(a===b,msg??(a+' != '+b))
        assert.deepEqual=(a,b,msg)=>assert.equal(JSON.stringify(a),JSON.stringify(b),msg)
        globalThis.assert=assert
      })
      await page.evaluate(check,data)
    })
    console.log(name,'threaded Chromium passed')
  } finally { rmSync(dir,{recursive:true,force:true}) }
}
