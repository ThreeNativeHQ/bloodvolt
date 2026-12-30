// AC-4: the rendered sound of five scenes is within 1 dB of what Unity mixed, in the browser and on Linux.
// Also the listener filter, the filter Q, the pitch and the Doppler pitch in the rendered sound.
// The browser renders offline. Linux plays into a null sink (PULSE_SINK) and records its monitor: nothing reaches a speaker.
import assert from 'node:assert/strict'
import {execFileSync,spawn} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join,resolve} from 'node:path'
import {setTimeout as sleep} from 'node:timers/promises'
import {browser} from '../reference/browser.mjs'
import {hook,ready} from '../reference/gpu.mjs'

const golden=JSON.parse(readFileSync('test/golden/audio/values.json'))
const RATE=48000, SCENES=14, FRAMES=SCENES*60
const root=mkdtempSync(join(tmpdir(),'ua013-render-'))
// The RMS of one level of Unity for each channel of a scene; the gain rows of Filters.cs are RMS over amplitude/2.
const filtered=(high,q,cutoff)=>{ const v=golden.filters.find(r=>r[0]===high&&r[1]===q&&r[2]===cutoff&&r[3]===cutoff)[4]*0.05; return [v,v] }
const wanted=[0,1,2,3,4].map(k=>golden['scene'+k]).concat([golden.listenerLowPass,golden.listenerLowPassOff,golden.listenerBypass,filtered(0,3,500),filtered(1,3,5000)])
// Scene 12 bypasses its own filter.
wanted[12]=[golden.bypassEffects?.[1],golden.bypassEffects?.[1]]
// Scene 13 has a custom cutoff curve at distance 50: the row [-3, distance, cutoffFrequency, gain] of Unity.
const curved=golden.customCutoff.find(r=>r[0]===-3&&r[1]===50)[3]*0.05
wanted[13]=[curved,curved]
// Scenes 10 and 11 are also pitches: 330 Hz at pitch 2, and the first Doppler row of Unity.
const pitches=[660,golden.doppler[0][12]]
// The steady part of each one second scene.
const windows=([left,right],start)=>Array.from({length:SCENES},(_,k)=>[left,right].map(c=>c.subarray(start+Math.round((k+0.4)*RATE),start+Math.round((k+0.95)*RATE))))
const rms=c=>Math.sqrt(c.reduce((s,v)=>s+v*v,0)/c.length)
// From the upward zero crossings.
function frequency(c) {
    let first=0, last=0, n=0
    for(let i=1;i<c.length;i++) if(c[i-1]<0&&c[i]>=0) {
        last=i-1+c[i-1]/(c[i-1]-c[i])
        if(n++===0) first=last
    }
    return (n-1)/(last-first)*RATE
}
function check(name,channels,start) {
    const scenes=windows(channels,start)
    // The pitch scenes have no level of Unity.
    const decibels=Array.from({length:SCENES},(_,k)=>wanted[k]?scenes[k].map((c,i)=>+(20*Math.log10(rms(c)/wanted[k][i])).toFixed(2)):[])
    const hertz=pitches.map((_,i)=>+frequency(scenes[10+i][0]).toFixed(1))
    console.log(name,'level against Unity, dB',JSON.stringify(decibels),'pitch',JSON.stringify(hertz),'Unity',JSON.stringify(pitches))
    decibels.flat().forEach(d=>assert.ok(Math.abs(d)<=1,`${name}: ${JSON.stringify(decibels)}`))
    hertz.forEach((f,i)=>assert.ok(Math.abs(f/pitches[i]-1)<=0.01,`${name}: ${f} Hz, want ${pitches[i]}`))
}
// AUDIO_PART=browser or linux runs one half, for a machine that has no browser or no sound server.
const part=process.env.AUDIO_PART
const nullSink='ua013render'
// The ALSA of the host reaches PipeWire or PulseAudio; each of these names the sink for one of them.
const quiet={...process.env,PULSE_SINK:nullSink,PIPEWIRE_NODE:nullSink}
const pactl=(...args)=>execFileSync('pactl',args).toString()
// The sinks of the ALSA streams of a program. PipeWire and PulseAudio both put its name in brackets.
function sinksOf(program) {
    return JSON.parse(pactl('-f','json','list','sink-inputs')).filter(i=>i.properties['application.name']?.includes(`[${program}]`)).map(i=>String(i.sink))
}
const nullIndex=()=>pactl('list','short','sinks').split('\n').map(line=>line.split('\t')).find(f=>f[1]===nullSink)[0]
// Plays silence the way the host plays, and fails unless it arrives in the null sink: the tones must not reach a speaker.
async function guard() {
    const silence=spawn('aplay',['-q','-t','raw','-f','S16_LE','-r',String(RATE),'-c','2','/dev/zero'],{env:quiet})
    try {
        await sleep(1500)
        const sinks=sinksOf('aplay'), sink=nullIndex()
        assert.ok(sinks.length&&sinks.every(s=>s===sink),'the sound would not stay in the null sink: not playing')
    } finally { silence.kill() }
}

let module
try {
    if(part!=='linux') execFileSync(resolve('tools/web/build'),[resolve('test/audio/scenes')],{cwd:root,stdio:'inherit'})
    if(part!=='browser') execFileSync('tools/native/build',['test/audio/scenes',join(root,'linux')],{stdio:'inherit'})

    if(part!=='linux') await browser(join(root,'dist'),async page=>{
        await ready(page)
        const got=await page.evaluate(async([frames,rate])=>{
            const context=window.offline
            // The offline clock stops at each frame, the game takes its step, and the rendering goes on.
            const step=k=>k<frames&&context.suspend(k/60).then(async()=>{ step(k+1); window.tick(k*1000/60); context.resume() })
            await window.tick(0)
            step(1)
            const buffer=await context.startRendering()
            return [0,1].map(c=>Array.from(buffer.getChannelData(c)))
        },[FRAMES,RATE])
        check('browser',got.map(c=>Float32Array.from(c)),0)
    },async page=>{
        await hook(page)
        await page.addInitScript(rate=>{
            window.offline=new OfflineAudioContext(2,rate*14,rate)
            window.AudioContext=function(){ return window.offline }
        },RATE)
    })

    if(part!=='browser') {
        module=pactl('load-module','module-null-sink','sink_name='+nullSink).trim()
        await guard()
        const raw=join(root,'linux.raw')
        const record=spawn('parec',['--device='+nullSink+'.monitor','--format=float32le','--rate='+RATE,'--channels=2','--latency-msec=20',raw],{stdio:'inherit'})
        // The host opens a window, under Xvfb. It refuses a software GPU, so the Linux half needs a real one.
        const host=spawn('xvfb-run',['-a',join(root,'linux/threeblood-host'),join(root,'linux/app.so')],
            {stdio:'inherit',detached:true,env:quiet})
        try {
            const sink=nullIndex()
            for(let i=0;i<36;i++) {
                await sleep(500)
                assert.ok(sinksOf('threeblood-host').every(s=>s===sink),'the host left the null sink')
            }
            assert.equal(host.exitCode,null,'the host ended before the last scene')
        } finally {
            // Both must end here, or the recorder stays on the machine after a failure.
            if(host.exitCode===null) process.kill(-host.pid)
            record.kill()
        }
        await sleep(500)
        const bytes=readFileSync(raw)
        const samples=new Float32Array(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+(bytes.length&~7)))
        const channels=[0,1].map(c=>samples.filter((_,i)=>i%2===c))
        const start=channels[0].findIndex(v=>Math.abs(v)>0.01)
        assert.ok(start>=0,'the null sink recorded only silence')
        assert.ok(channels[0].length>=start+SCENES*RATE,'the recording stops before the last scene')
        check('Linux',channels,start)
    }
} finally {
    if(module) pactl('unload-module',module)
    rmSync(root,{recursive:true,force:true})
}
