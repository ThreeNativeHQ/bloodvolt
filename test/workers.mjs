import {chromium} from 'playwright'
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {appendFileSync, cpSync, mkdtempSync, rmSync, readFileSync} from 'node:fs'
import {loadavg, tmpdir} from 'node:os'
import {resolve, join} from 'node:path'

const dir = mkdtempSync(join(tmpdir(), 'ua027-'))
try {
  const app = join(dir,'cases')
  cpSync('bench/cases',app,{recursive:true})
  // The copy is outside the repository, so the build needs the files of the project.
  execFileSync(resolve('tools/cli/engine'),['init'],{cwd:app,stdio:'inherit'})
  execFileSync('node',['bench/cases/meshes.mjs',join(app,'meshes.blood')])
  // Add a readback to the temporary copy. bench_value reports only aggregate counts.
  appendFileSync(join(app,'main.blood'), `
pub fn snapshot(mut out:[f32]) {
    let driver = bench()
    for i:u64 in 0..driver.bodies.len() {
        let b = driver.bodies[i]
        let p = b.position
        let q = b.rotation
        let v = b.linearVelocity
        let w = b.angularVelocity
        out[i*13]=p.x; out[i*13+1]=p.y; out[i*13+2]=p.z
        out[i*13+3]=q.x; out[i*13+4]=q.y; out[i*13+5]=q.z; out[i*13+6]=q.w
        out[i*13+7]=v.x; out[i*13+8]=v.y; out[i*13+9]=v.z
        out[i*13+10]=w.x; out[i*13+11]=w.y; out[i*13+12]=w.z
    }
    for i:u64 in 0..driver.agents.len() {
        let a = driver.agents[i]
        let p = a.nextPosition
        let v = a.velocity
        out[i*6]=p.x; out[i*6+1]=p.y; out[i*6+2]=p.z
        out[i*6+3]=v.x; out[i*6+4]=v.y; out[i*6+5]=v.z
    }
}
`.replaceAll('; ', '\n        '))
  appendFileSync(join(app,'harness.entry'), '\n@export("snapshot") pub fn snapshot(mut out:[f32]) { GAME.snapshot(mut out) }\n')
  execFileSync(resolve('tools/web/build'), [app], {cwd:dir, stdio:'inherit'})
  const module = new WebAssembly.Module(readFileSync(join(dir,"dist/app.wasm")))
  assert.deepEqual(WebAssembly.Module.imports(module),[{module:"env",name:"memory",kind:"memory"}])
  const native=join(dir,'native')
  execFileSync('tools/workspace',[native,app])
  execFileSync('tools/lower/build',[native,'game','web.root','--release','--emit','cdylib','-o','app.so'],{stdio:'inherit'})
  const browser = await chromium.launch()
  try {
    for (const kind of [4,9]) {
      const reference=execFileSync('python3',['-c',`
import ctypes as C, hashlib, sys
game=C.CDLL('./app.so')
game.seed_math(1,2,3,4)
game.start.restype=C.c_uint64
app=C.c_uint64(game.start(*map(C.c_double,(1280,720,0,1))))
game.bench_build(${kind})
words=(C.c_uint32*(1<<18))()
for i in range(1,501):
      game.bench_step()
      game.frame(app,C.c_double(i*20),words,C.c_uint64(len(words)))
out=(C.c_float*${kind===4 ? 13000 : 1800})()
game.snapshot(out,C.c_uint64(len(out)))
sys.stdout.buffer.write(hashlib.sha256(bytes(out)).digest())
`],{cwd:native})
      // Zero means a real page without isolation, on a simulated 16-thread machine.
      for (const count of [1,2,4,8,0]) {
        const page = await browser.newPage()
        await page.route('http://localhost/**', route => {
          const file = new URL(route.request().url()).pathname.slice(1)
          const headers = !count ? {} : {'Cross-Origin-Opener-Policy':'same-origin','Cross-Origin-Embedder-Policy':'require-corp'}
          return route.fulfill({headers, contentType:file.endsWith('.wasm')?'application/wasm':file?'text/javascript':'text/html',
            body:file ? readFileSync(join(dir,'dist',file)) : '<body></body>'})
        })
        await page.goto('http://localhost/')
        const hang = setTimeout(() => { console.error('the workers still spin after the build'); process.exit(1) }, 120000)
        const result = await page.evaluate(async ({count,kind}) => {
          Object.defineProperty(navigator,'hardwareConcurrency',{value:count*2 || 16})
          let copy = 0, helpers = 0, memory
          const Memory = WebAssembly.Memory
          WebAssembly.Memory = class extends Memory {
            constructor(...args) { super(...args); memory=this }
          }
          const Worker = window.Worker
          window.Worker = class extends Worker {
            constructor(...args) { super(...args); helpers++ }
          }
          const set = Uint8Array.prototype.set
          Uint8Array.prototype.set = function(src,at) {
            const start = performance.now()
            set.call(this,src,at)
            copy += performance.now()-start
          }
          const {instantiate} = await import('./threads.js')
          const e = await instantiate(await WebAssembly.compileStreaming(fetch('./app.wasm')))
          if (e.memory !== memory) throw Error("Solver and app must share one memory")
          e.__wasm_call_ctors()
          e.seed_math(1,2,3,4)
          const app = e.start(1280,720,0), out=e.blood_alloc(1<<20,16)
          e.bench_build(kind)
          // Returns only when the workers may sleep: a mesh build must not leave them spinning.
          e.pool_drain()
          let ms=0, before, hash
          copy=0
          for(let i=1;i<=(count===8 ? 1500 : 500);i++) {
            const start=performance.now()
            e.bench_step()
            e.frame(app,i*20,out,1<<18)
            ms+=performance.now()-start
            if (i===500) {
              const size=kind===4 ? 13000 : 1800
              const ptr=e.blood_alloc(size*4,16)
              e.snapshot(ptr,size)
              before=e.memory.buffer.byteLength
              const bytes=new Uint8Array(e.memory.buffer,ptr,size*4)
              hash=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',bytes.slice())))
            }
          }
          const steps=count===8 ? 1500 : 500
          return {kind,helpers,hash,before,after:memory.buffer.byteLength,
            copy:copy/steps,ms:ms/steps,state:[0,1,2].map(i=>e.bench_value(i))}
        },{count,kind})
        clearTimeout(hang)
        const {hash,...timings}=result
        console.log({count,load:loadavg(),...timings})
        assert.equal(result.helpers,Math.max(0,count-1))
        assert.equal(result.state[0],kind===4 ? 1000 : 300)
        assert.deepEqual(result.before,result.after)
        assert.deepEqual(Buffer.from(hash),reference)
        await page.close()
      }
    }
  } finally { await browser.close() }
} finally { rmSync(dir,{recursive:true,force:true}) }
