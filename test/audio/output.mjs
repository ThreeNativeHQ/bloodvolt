// AudioSettings output rate, speaker mode and spatial experience against test/audio/output/Output.cs.
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join,resolve} from 'node:path'
import {browser} from '../reference/browser.mjs'
import {hook,ready} from '../reference/gpu.mjs'
import {record} from './record.mjs'

const golden=JSON.parse(readFileSync('test/golden/audio/output/values.json'))
const player=JSON.parse(readFileSync('test/golden/audio/output/player.json'))
const part=process.env.AUDIO_PART
const playerName=base=>base===7?'Mono':'Mode5point1'
const dir=mkdtempSync(join(tmpdir(),'ua017-output-'))
try {
  const file=join(dir,'output.wasm')
  execFileSync('tools/runtime/build',['test/audio/output','audiooutput.root',file],{stdio:'inherit'})
  const module=new WebAssembly.Module(readFileSync(file))
  function app() {
    const e=new WebAssembly.Instance(module).exports
    e.__wasm_call_ctors()
    const text=address=>{
      const at=Number(address), length=new DataView(e.memory.buffer).getUint32(at,true)
      return new TextDecoder().decode(new Uint8Array(e.memory.buffer,at+4,length))
    }
    return {e,read:address=>JSON.parse(text(address))}
  }
  const {e,read}=app()
  const states=read(e.states())
  for(const key of ['defaults','experienceHeadTracked','experienceBypassed','rate22050','rate44100','rate96000','rate48000'])
    assert.deepEqual(states[key],golden[key],key)
  for(const rate of [22050,44100,96000,48000])
    assert.deepEqual(states['rate'+rate+'playing'],golden['rate'+rate+'playing'],'rate'+rate+'playing')
  const oddApp=app(), odd=oddApp.read(oddApp.e.oddRates())
  ;[0,-1,1000,7999,8000,11025,192000,1000000].forEach(rate=>{
    assert.deepEqual(odd['odd'+rate].slice(0,3),golden['odd'+rate].slice(0,3),'odd'+rate)
    // The stored count starts at the callbacks of the rows before.
    assert.equal(odd['odd'+rate][3]-odd.odd0[3],golden['odd'+rate][3]-golden.odd0[3],'odd'+rate+' callbacks')
  })
  console.log('output states match Unity')
  const modeApp=app(), modes=modeApp.read(modeApp.e.modes())
  const modeNames=['Mono','Quad','Surround','Mode5point1','Mode7point1','Prologic','Stereo']
  modeNames.forEach((name,i)=>{
    assert.deepEqual(modes['mode'+name].slice(0,7),golden['mode'+name].slice(0,7),'mode'+name)
    assert.equal(modes['mode'+name][7],i+1,'mode'+name+' callbacks')
    assert.equal(modes['mode'+name][8],false,'mode'+name+' device')
    assert.equal(modes['mode'+name+'playing'],false,'mode'+name+' stops the source')
  })
  assert.deepEqual(modes.same.slice(0,7),golden.same.slice(0,7),'same')
  assert.equal(modes.same[7],9,'same callbacks')
  assert.equal(modes.samePlaying,false,'same stops the source')
  assert.deepEqual(modes.resetSame,[true,10,false],'resetSame')
  assert.deepEqual(modes.resetBoth,[true,11,false],'resetBoth')
  assert.deepEqual(modes.reset.slice(0,7),golden.reset.slice(0,7),'reset')
  assert.throws(()=>app().e.refuses(),WebAssembly.RuntimeError,'7.1.4 is refused')
  console.log('speaker modes and Reset match Unity')
  const monoApp=app(), mono=monoApp.read(monoApp.e.monoRules())
  for(let i=0;i<12;i++) {
    const key=(i<8 ? 'monoStereo' : 'monoSpace')+i, want=golden[key][2][0], row=mono[key]
    for(const channel of row)
      assert.ok(Math.abs(channel-want)<0.001,`${key}: ${row} vs Unity ${want}`)
  }
  console.log('Mono stereo clip rules match Unity')
  if(part!=='linux' && part!=='wasm') {
  execFileSync(resolve('tools/web/build'),[resolve('test/audio/rate')],{cwd:dir,stdio:'inherit'})
  let period=0, rate=0
  await browser(join(dir,'dist'),async page=>{
    await ready(page)
    const got=await page.evaluate(async()=>{
      await window.tick(0)
      const context=window.offline
      const step=k=>k<120&&context.suspend(k/60).then(async()=>{ step(k+1); window.tick(k*1000/60); context.resume() })
      step(1)
      await context.startRendering()
      return {period:window.wasm.period(),rate:window.wasm.sampleRate()}
    })
    period=got.period
    rate=got.rate
  },async page=>{
    await hook(page)
    await page.addInitScript(()=>{
      window.AudioContext=function(options){
        const sampleRate=options?.sampleRate||48000
        const context=new OfflineAudioContext(2,sampleRate*2,sampleRate)
        context.close=()=>Promise.resolve()
        window.offline=context
        return context
      }
    })
  })
  assert.equal(rate,22050,'output sample rate')
  assert.ok(Math.abs(period-22.05)<=0.05,'GetOutputData period '+period)
  console.log('browser output rate period',period)
  }
  if(part!=='browser' && part!=='wasm') {
    execFileSync('tools/native/build',['test/audio/output-scenes',join(dir,'linux')],{stdio:'inherit'})
    const channels=await record(join(dir,'linux'),18)
    const N=4800
    function level(channel,from,hz) {
      const data=channels[channel], k=2*Math.cos(2*Math.PI*hz/48000)
      let a=0,b=0
      for(let i=0;i<N;i++) { const v=data[from+i]+k*a-b; b=a; a=v }
      return Math.sqrt(Math.max(0,a*a+b*b-k*a*b))*Math.SQRT2/N
    }
    function best(hz) {
      let top=[0,0]
      for(let at=0;at+N<=channels[0].length;at+=N/2) {
        const got=[level(0,at,hz),level(1,at,hz)]
        if(got[0]+got[1]>top[0]+top[1]) top=got
      }
      return top.map(v=>Math.round(v*25*1e4)/1e4)
    }
    let checked=0
    for(const base of [7,28]) for(let t=0;t<7;t++) {
      const hz=400+100*(base+t), got=best(hz), want=player.levels[base+t]
      for(let c=0;c<2;c++) {
        const diff=Math.abs(got[c]-want[c])
        assert.ok(diff<=Math.max(0.02,want[c]*0.08),`${playerName(base)} tone ${hz} channel ${c}: ${got[c]} vs Unity ${want[c]}`)
      }
      checked++
    }
    console.log('Mono and 5.1 levels match the Linux player on',checked,'tones')
  }
} finally {
  rmSync(dir,{recursive:true,force:true})
}
