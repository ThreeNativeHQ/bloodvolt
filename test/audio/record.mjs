// Plays a Linux build and records its sound from a null sink, so that no speaker plays it.
import assert from 'node:assert/strict'
import {execFileSync, spawn} from 'node:child_process'
import {readFileSync} from 'node:fs'
import {join} from 'node:path'
import {setTimeout as sleep} from 'node:timers/promises'

const RATE=48000, nullSink='ua013render'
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

// The left and right samples of the build in dir, over the seconds that it plays.
export async function record(dir,seconds) {
    const module=pactl('load-module','module-null-sink','sink_name='+nullSink).trim()
    try {
        await guard()
        const raw=join(dir,'sound.raw')
        const recorder=spawn('parec',['--device='+nullSink+'.monitor','--format=float32le','--rate='+RATE,'--channels=2','--latency-msec=20',raw],{stdio:'inherit'})
        // The host opens a window, under Xvfb. It refuses a software GPU, so it needs a real one.
        const host=spawn('xvfb-run',['-a',join(dir,'threeblood-host'),join(dir,'app.so')],{stdio:'inherit',detached:true,env:quiet})
        try {
            const sink=nullIndex()
            for(let i=0;i<seconds*2;i++) {
                await sleep(500)
                assert.ok(sinksOf('threeblood-host').every(s=>s===sink),'the host left the null sink')
            }
            assert.equal(host.exitCode,null,'the host ended before the last sound')
        } finally {
            // Both must end here, or the recorder stays on the machine after a failure.
            if(host.exitCode===null) process.kill(-host.pid)
            recorder.kill()
        }
        await sleep(500)
        const bytes=readFileSync(raw)
        const samples=new Float32Array(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+(bytes.length&~7)))
        return [0,1].map(c=>samples.filter((_,i)=>i%2===c))
    } finally { pactl('unload-module',module) }
}
