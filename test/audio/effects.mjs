// The rendered sound of each effect, browser and Linux, against the values of test/audio/unity/Effects.cs.
// AUDIO_PART=browser or linux runs one half.
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync, readFileSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
import {browser} from '../reference/browser.mjs'
import {hook,ready} from '../reference/gpu.mjs'
import {record} from './record.mjs'

const golden=JSON.parse(readFileSync('test/golden/audio/values.json'))
const RATE=48000
// As in the app: the cases and their seconds. The first starts at 0.5 s.
const cases=['echo.100','echo.150','distortion.0.75','distortion.center','order.0','order.1','tail.end','chorus.wet1','chorus.wet2',
    'reverb.Generic','reverb.Cave','filter.base','filter.dryLevel','filter.room','filter.reverbLevel','filter.roomHF','filter.decayHFRatio',
    'filter.reverbDelay','filter.reflectionsDelay','reverb.decay5','reverb.decay30','zone.inside','zone.at11','zone.at12','zone.halfMix',
    'zoneValue.reverb','zoneValue.decayTime','zoneValue.room','zoneValue.reverbDelay','zoneValue.reflectionsDelay','zoneValue.decayHFRatio',
    'zone.bypass','filter.reflectionsLevel','filter.roomLF','filter.diffusion','filter.density','filter.hfReference','filter.lfReference','filter.lowShelf',
    'zoneValue.reflections','zoneValue.roomLF','zoneValue.diffusion','zoneValue.density','zoneValue.HFReference','zoneValue.LFReference','zoneValue.lowShelf',
    'zoneValue.highShelf','zoneValue.roomHF','chorus.wet3','chorus.40','chorus.10','chorus.30','tone']
const length=k=>k===7||k===8?2.4:k<7?1.4:k<21?1.6:k===21?4.2:k<31?3.8:k>=48&&k<52?2.4:k<52?1.6:2
const SECONDS=Math.ceil(0.5+cases.reduce((s,_,k)=>s+length(k),0))
const db=v=>20*Math.log10(v)
const root=mkdtempSync(join(tmpdir(),'ua013b-effects-'))
const part=process.env.AUDIO_PART
try {
    if(part!=='linux') {
        execFileSync(resolve('tools/web/build'),[resolve('test/audio/effects')],{cwd:root,stdio:'inherit'})
        let left
        await browser(join(root,'dist'),async page=>{
            await ready(page)
            left=Float32Array.from(await page.evaluate(async([frames,rate])=>{
                const context=window.offline
                const step=k=>k<frames&&context.suspend(k/60).then(async()=>{ step(k+1); window.tick(k*1000/60); context.resume() })
                await window.tick(0)
                step(1)
                return Array.from((await context.startRendering()).getChannelData(0))
            },[SECONDS*60,RATE]))
        },async page=>{
            await hook(page)
            await page.addInitScript(([rate,seconds])=>{
                window.offline=new OfflineAudioContext(2,rate*seconds,rate)
                window.AudioContext=function(){ return window.offline }
            },[RATE,SECONDS])
        })
        check('browser',starts(left).map(at=>({left,at})))
    }
    if(part!=='browser') {
        execFileSync('tools/native/build',['test/audio/effects',join(root,'linux')],{stdio:'inherit'})
        // A real device can drop or add a block when the machine is busy, and then positions are no measurement. The
        // pilot shows where. Each case is judged in the first recording that has no such place in it.
        const parts=[]
        for(let take=1; parts.filter(Boolean).length<cases.length; take++) {
            assert.ok(take<=4,'a case had a dropout in each of four recordings')
            const [left,right]=await record(join(root,'linux'),SECONDS+4)
            const bad=slips(right), lost=[]
            starts(left).forEach((at,k)=>{
                if(bad.some(([from,to])=>to>at-480&&from<at+(length(k)-0.3)*RATE)) lost.push(cases[k])
                else parts[k]??={left,at}
            })
            if(lost.length) console.log('Linux recording',take,'had a dropout in',lost.join(' '))
        }
        check('Linux',parts)
    }
} finally { rmSync(root,{recursive:true,force:true}) }

// The places where two clicks of the pilot are not a whole number of 4800 samples apart. A listener effect can hide
// some clicks of the pilot, so one click can be missing.
function slips(right) {
    const clicks=[]
    for(let i=1;i<right.length-1;i++)
        if(Math.abs(right[i]-0.5)<0.01&&Math.abs(right[i-1])<0.01&&Math.abs(right[i+1])<0.01) clicks.push(i)
    assert.ok(clicks.length>SECONDS*8,`the pilot has ${clicks.length} clicks`)
    return clicks.slice(1).map((to,i)=>[clicks[i],to]).filter(([from,to])=>{ const off=(to-from)%4800; return off>1&&off<4799 })
}
// Where each case starts: its first loud sample, looked for from 0.3 s before the case before it should end. The
// tail of the case before is quieter. A busy machine can start a case late, never early.
function starts(left) {
    const found=[]
    for(let k=0, from=0; k<cases.length; k++) {
        let at=from
        while(at<left.length&&!(Math.abs(left[at])>0.05)) at++
        found.push(at)
        from=at+Math.round((length(k)-0.3)*RATE)
    }
    return found
}
function check(target,parts) {
    const failed=[], report={}
    const ok=(value,name)=>{ if(!value) failed.push(name) }
    const sound=(name,seconds)=>{ const {left,at}=parts[cases.indexOf(name)]; return left.subarray(at,at+Math.round(seconds*RATE)) }
    const peak=(a,at)=>Math.max(...a.subarray(Math.max(0,at-3),at+4).map(Math.abs))
    for(const name of ['echo.100','echo.150','tail.end']) {
        const a=sound(name,0.95), rows=golden[name]
        // The web host of ThreeBlood adds 128 samples to each repeat after the first (PRD-013, host change 7).
        const got=rows.map(([at],i)=>+Math.max(peak(a,at),peak(a,at+128*Math.max(0,i-1))).toFixed(3))
        // The samples at which a sound starts, with its value.
        report[name]={rows:got,heard:[...a.keys()].filter(i=>Math.abs(a[i])>0.002&&!a.subarray(Math.max(0,i-8),i).some(v=>Math.abs(v)>0.002)).map(i=>[i,+a[i].toFixed(3)])}
        rows.forEach(([,v],i)=>ok(Math.abs(got[i]-v)<=Math.max(0.05*v,0.003),`${name} row ${i}: ${got[i]}, Unity ${v}`))
        // No sound where Unity has none.
        const stray=a.reduce((m,v,i)=>rows.some(([at],r)=>Math.abs(i-at)<=64||Math.abs(i-at-128*Math.max(0,r-1))<=64)?m:Math.max(m,Math.abs(v)),0)
        ok(stray<=0.01,`${name}: ${stray} where Unity is silent`)
    }
    for(const name of ['distortion.0.75','distortion.center']) {
        const a=sound(name,1)
        const off=golden[name].slice(1,64).map((v,i)=>Math.abs(a[(i+1)*750]-v))
        report[name]=+Math.max(...off).toFixed(4)
        ok(Math.max(...off)<=0.02,`${name}: ${report[name]} away from Unity`)
    }
    for(const name of ['order.0','order.1']) {
        const a=sound(name,0.9).subarray(0.3*RATE)
        const got=Math.sqrt(a.reduce((s,v)=>s+v*v,0)/a.length)
        report[name]=+(db(got/golden[name])).toFixed(2)
        ok(Math.abs(report[name])<=1,`${name}: ${report[name]} dB`)
    }
    // The chorus: the dry click, then what the first tap adds after it. Ten clicks are two turns of the oscillator.
    const taps=a=>Array.from({length:10},(_,n)=>{
        const w=Array.from(a.subarray(Math.max(0,(n+5)*4800-2),(n+5)*4800+500))
        const later=w.slice(5), sum=later.reduce((s,v)=>s+v,0)
        return {dry:w[2], wet:sum, delay:Math.abs(sum)>0.05?later.reduce((s,v,i)=>s+v*(i+3),0)/sum:0}
    })
    const one=taps(sound('chorus.wet1',1.6))
    // Unity: a delay from 1 to 228 samples at these settings, and wet level 0.4.
    report['chorus.wet1']={delay:[Math.min(...one.map(t=>t.delay)),Math.max(...one.map(t=>t.delay))].map(Math.round),level:one.map(t=>+(t.dry+t.wet).toFixed(2))}
    ok(report['chorus.wet1'].delay[0]<=30&&Math.abs(report['chorus.wet1'].delay[1]-228)<=25,`chorus: delays ${report['chorus.wet1'].delay}, Unity 1 to 228`)
    ok(one.every(t=>Math.abs(t.dry+t.wet-1.2)<=0.05),`chorus: levels ${report['chorus.wet1'].level}, Unity 0.8 dry and 0.4 wet`)
    ok(one.slice(0,5).every((t,n)=>Math.abs(t.delay-one[n+5].delay)<=12),`chorus: the delays do not repeat with the rate: ${one.map(t=>Math.round(t.delay))}`)
    for(const n of [2,3]) {
        const clicks=golden['chorus.'+n]
        const a=sound('chorus.wet'+n,1.6)
        const expected=new Float32Array(a.length)
        for(const [i,v] of clicks) if(i<a.length) expected[i]=v
        ok(a.every((v,i)=>Math.abs(v-expected[i])<=0.01),'chorus: wetMix'+n+' adds sound')
    }
    for(const [delay,index] of [[40,6],[10,7],[30,8]]) {
        const want=Math.max(...golden['chorus.'+index].filter(([i])=>i>=24000).map(([i])=>i%4800))
        const got=Math.max(...taps(sound('chorus.'+delay,1.6)).map(t=>t.delay))
        report['chorus.'+delay]=[Math.round(got),want]
        ok(Math.abs(got-want)<=25,'chorus '+delay+' ms: '+got+' samples, Unity '+want)
    }
    // A reverb is compared by its mean level from 100 ms to 500 ms and by its decay time. The difference is written down.
    const windows=a=>Array.from({length:150},(_,i)=>{ const w=a.subarray(i*960,(i+1)*960); return Math.sqrt(w.reduce((s,v)=>s+v*v,0)/960) })
    const level=w=>db(Math.sqrt(w.slice(5,25).reduce((s,v)=>s+v*v,0)/20))
    const decay=w=>{
        const p=w.map((v,i)=>[i*0.02,db(v)]).filter(([t,d])=>t>=0.06&&t<=0.7&&d>-90)
        const mx=p.reduce((s,q)=>s+q[0],0)/p.length, my=p.reduce((s,q)=>s+q[1],0)/p.length
        return -60/(p.reduce((s,q)=>s+(q[0]-mx)*(q[1]-my),0)/p.reduce((s,q)=>s+(q[0]-mx)**2,0))
    }
    const mine=name=>windows(sound(name,name.startsWith('zone')?3:1.5))
    const near=(name,d,limit)=>ok(Math.abs(d)<=limit,`${name}: ${d.toFixed(1)} dB from Unity`)
    const timed=(name,got,want)=>{ const r=decay(got)/decay(want); ok(r<=1.6&&r>=0.625,`${name}: decay ${decay(got).toFixed(2)} s, Unity ${decay(want).toFixed(2)} s`) }
    // Presets and whole values: the level itself.
    for(const name of ['reverb.Generic','reverb.Cave','reverb.decay5','reverb.decay30','zone.inside']) {
        const got=mine(name), want=golden[name]
        report[name]={levelDb:+(level(got)-level(want)).toFixed(1),decay:+decay(got).toFixed(2),unity:+decay(want).toFixed(2)}
        near(name,report[name].levelDb,4)
        timed(name,got,want)
    }
    // One changed value: the change against the case that did not change it.
    const changes=[['filter.base',['filter.room','filter.reverbLevel','filter.roomHF','filter.decayHFRatio','filter.reverbDelay','filter.reflectionsDelay']],
        ['zone.inside',['zone.at11','zone.at12','zone.halfMix','zoneValue.reverb','zoneValue.decayTime','zoneValue.room','zoneValue.reverbDelay',
            'zoneValue.reflectionsDelay','zoneValue.decayHFRatio']]]
    // zone.at11 sets minDistance 5 and maxDistance 10 at distance 6, the weight of Unity's case at distance 11.
    for(const [base,names] of changes) {
        const plain=level(mine(base))-level(golden[base])
        for(const name of names) {
            const got=mine(name), want=golden[name]
            report[name]=+(level(got)-level(want)-plain).toFixed(1)
            near(name,report[name],name.endsWith('decayHFRatio')?4:name==='zoneValue.decayTime'?5:3)
        }
    }
    // Compare the same windows on both hosts. Reference frequencies need a non-flat shelf.
    const early=w=>db(Math.hypot(...w.slice(1,5))/2)
    const compare=(name,base,measure=level)=>{
        const delta=f=>measure(f(name))-measure(f(base))
        const want=delta(k=>golden[k]), got=delta(mine)
        report[measure===early?name+'.early':name]=[+got.toFixed(2),+want.toFixed(2)]
        near(name,got-want,1)
        if(Math.abs(want)>0.1) ok(got*want>0,name+' has no matching change')
    }
    for(const [prefix,base] of [['filter.','filter.base'],['zoneValue.','zone.inside']]) {
        for(const key of ['roomHF','roomLF','density','diffusion']) compare(prefix+key,base)
        compare(prefix+'lowShelf',prefix+'roomLF')
        for(const key of ['roomHF','roomLF','density','diffusion','lowShelf']) timed(prefix+key,mine(prefix+key),golden[prefix+key])
        const gap=w=>db(Math.min(...w.slice(1,10)))<=-65
        for(const key of [base,prefix+'diffusion']) ok(gap(mine(key))===gap(golden[key]),key+' reflection gaps')
    }
    for(const key of ['filter.hfReference','zoneValue.highShelf','zoneValue.reverbDelay','filter.reflectionsLevel','zoneValue.reflections'])
        timed(key,mine(key),golden[key])
    compare('filter.lfReference','filter.base')
    compare('zoneValue.LFReference','zone.inside')
    compare('zoneValue.HFReference','zone.inside')
    compare('filter.hfReference','filter.base')
    compare('zoneValue.highShelf','zoneValue.roomHF')
    compare('filter.reflectionsLevel','filter.base',early)
    compare('zoneValue.reflections','zone.inside',early)
    compare('zoneValue.reverbDelay','zone.inside',early)
    compare('zoneValue.reverbDelay','zone.inside')
    timed('zoneValue.decayTime',mine('zoneValue.decayTime'),golden['zoneValue.decayTime'])
    // Where the late sound starts after a delay.
    for(const name of ['filter.reverbDelay','filter.reflectionsDelay','zoneValue.reflectionsDelay','zoneValue.reverbDelay']) {
        const onset=w=>w.findIndex((v,i)=>i>0&&db(v)>-60)
        ok(Math.abs(onset(mine(name))-onset(golden[name]))<=1,`${name}: starts in window ${onset(mine(name))}, Unity ${onset(golden[name])}`)
    }
    near('filter.dryLevel',db(mine('filter.dryLevel')[0]/mine('filter.base')[0])-db(golden['filter.dryLevel'][0]/golden['filter.base'][0]),0.5)
    const bypass=sound('zone.bypass',0.9).subarray(0.1*RATE).reduce((m,v)=>Math.max(m,Math.abs(v)),0)
    ok(bypass<=0.001,`zone.bypass: ${bypass}`)
    // What the app read and played back: a mark, the data of the source, of the output, and the spectrum.
    const {left,at}=parts[cases.indexOf('tone')]
    let mark=at+Math.round(0.5*RATE)
    while(mark<left.length&&!(Math.abs(left[mark]-0.75)<0.001)) mark++
    ok(mark<left.length,'the app played what it read')
    const read=k=>Array.from(left.subarray(mark+1+256*k,mark+257+256*k))
    const top=a=>+a.reduce((m,v)=>Math.max(m,Math.abs(v)),0).toFixed(3)
    report.data=[top(read(0)),top(read(1))]
    ok(report.data.every(v=>Math.abs(v-0.5)<=0.01),`GetOutputData: ${report.data}, Unity 0.5`)
    report.bins=read(2).slice(8,15).map(v=>+v.toFixed(4))
    report.mixed=read(3).slice(8,15).map(v=>+v.toFixed(4))
    for(const [name,bins] of [['AudioSource',report.bins],['AudioListener',report.mixed]])
        golden['bins.source'].slice(8,15).forEach((v,i)=>ok(Math.abs(bins[i]-v)<=0.2*v+0.002,`${name}.GetSpectrumData bin ${i+8}: ${bins[i]}, Unity ${v}`))
    console.log(target,JSON.stringify(report))
    assert.equal(failed.length,0,target+'\n'+failed.join('\n'))
}
