// The level of each tone in each channel of a recording of the device: 100 ms windows, the loudest one counts.
// The tones of the player have 1/25 of full scale, so the levels count as for a tone of 0.5.
import {readFileSync} from 'node:fs'
const raw=readFileSync(process.argv[2]), state=JSON.parse(readFileSync(process.argv[3]))
const data=new Float32Array(raw.buffer,raw.byteOffset,raw.length>>2)
const N=4800
function level(from,channel,hz) {
    const k=2*Math.cos(2*Math.PI*hz/48000)
    let a=0,b=0
    for(let i=0;i<N;i++) { const v=data[(from+i)*2+channel]+k*a-b; b=a; a=v }
    return Math.sqrt(Math.max(0,a*a+b*b-k*a*b))*Math.SQRT2/N
}
const tones=7*7+3, levels=[]
for(let t=0;t<tones;t++) {
    const hz=400+100*t
    let best=[0,0]
    for(let at=0;at+N<=data.length/2;at+=N/2) {
        const got=[level(at,0,hz),level(at,1,hz)]
        if(got[0]+got[1]>best[0]+best[1]) best=got
    }
    levels.push(best.map(v=>Math.round(v*25*1e4)/1e4))
}
process.stdout.write(JSON.stringify({state,levels})+'\n')
