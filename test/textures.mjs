// Textures, render textures and sprites against values and pictures that Unity wrote (PRD-009).
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync} from 'node:fs'
import {join} from 'node:path'
import {inflateSync} from 'node:zlib'
import {tmpdir} from 'node:os'

const golden=JSON.parse(readFileSync('test/golden/textures/values.json'))
const dir=mkdtempSync(join(tmpdir(),'ua009-'))
let actual
const unityFiles={}
try {
    const file=join(dir,'textures.wasm')
    execFileSync('tools/runtime/build',['test/textures/app','texturecase.root',file],{stdio:'inherit'})
    const e=new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
    const read=address=>{
        const at=Number(address), length=new DataView(e.memory.buffer).getUint32(at,true)
        return JSON.parse(new TextDecoder().decode(new Uint8Array(e.memory.buffer,at+4,length)))
    }
    actual=read(e.values())
    // LoadImage also reads the files that Unity wrote.
    for(const key of ['jpg0','jpg1','jpg2']) {
        const bytes=golden[key], at=e.cells(BigInt(bytes.length))
        new Uint8Array(e.memory.buffer).set(bytes,Number(at))
        unityFiles[key+'.loaded']=read(e.load(at,BigInt(bytes.length)))
    }
} finally { rmSync(dir,{recursive:true,force:true}) }

// A section starts with a key such as #tex. Channels are floats, bytes may differ by one level.
const sections=new Map()
let section
for(const [key,value] of Object.entries(golden)) {
    if(key.startsWith('#')) sections.set(section=key,[])
    else sections.get(section).push([key,value])
}
// Two PNG encoders compress in different ways, so compare what a reader gets: the header and the filtered back rows.
function png(bytes) {
    const d=Buffer.from(bytes), chunks={}
    for(let at=8;at<d.length;at+=12+d.readUInt32BE(at)) {
        const name=d.toString('ascii',at+4,at+8)
        chunks[name]=Buffer.concat([chunks[name]??Buffer.alloc(0),d.subarray(at+8,at+8+d.readUInt32BE(at))])
    }
    const head=[...chunks.IHDR], w=chunks.IHDR.readUInt32BE(0), h=chunks.IHDR.readUInt32BE(4), n={0:1,2:3,6:4}[head[9]], line=w*n
    const raw=inflateSync(chunks.IDAT), rows=Buffer.alloc(line*h)
    for(let y=0;y<h;y++) for(let x=0;x<line;x++) {
        const a=x>=n?rows[y*line+x-n]:0, b=y?rows[(y-1)*line+x]:0, c=x>=n&&y?rows[(y-1)*line+x-n]:0, p=a+b-c
        const paeth=Math.abs(p-a)<=Math.abs(p-b)&&Math.abs(p-a)<=Math.abs(p-c)?a:Math.abs(p-b)<=Math.abs(p-c)?b:c
        rows[y*line+x]=raw[y*(line+1)+1+x]+[0,a,b,(a+b)>>1,paeth][raw[y*(line+1)]]
    }
    return [[...d.subarray(0,8)],head,[...rows]]
}
// Size, format and flags are equal. A file that this engine wrote may lose no more against the source pixels than the
// file of Unity does. A file that Unity wrote reads back as Unity reads it.
const jpegs={}
const source=name=>Array.from({length:128},(_,i)=>name==='jpg2.loaded'?[i%16*16,i%16*16,i%16*16,255]:[i%16*16,(i/16|0)*32,255-i,255]).flat()
function loss(a,b) {
    const d=a.map((v,i)=>Math.abs(v-b[i]))
    return [Math.max(...d),+(d.reduce((s,v)=>s+v,0)/d.length).toFixed(2)]
}
function jpeg(key,want,own,unity,out) {
    differences(want.slice(0,6),own?.slice(0,6),key+' own file',out)
    differences(want,unity,key+' Unity file',out)
    if(own?.[6]?.length!==want[6].length) return out.push(`${key}: ${own?.[6]?.length} channels`)
    const [most,mean]=loss(source(key),own[6]), [unityMost,unityMean]=loss(source(key),want[6])
    jpegs[key]={own:[most,mean],unity:[unityMost,unityMean]}
    if(most>unityMost+2||mean>unityMean+0.25) out.push(`${key}: loss ${most}/${mean}, Unity ${unityMost}/${unityMean}`)
}
const compression={}
// The source picture of each compressed case in img.blood. rgb has no alpha. mip1 is the mean of each 2x2.
function picture(key) {
    const k=+key.match(/\d/)?.[0], [w,h]=key.startsWith('mip')?[8,8]:[[8,8],[16,4],[6,5],[12,8],[2,2]][k]
    const at=(x,y)=>[x*12+20,y*12+30,200-x*6,key.startsWith('rgb')?255:255-y*10]
    if(!key.startsWith('mip')) return Array.from({length:w*h},(_,i)=>at(i%w,i/w|0)).flat()
    return Array.from({length:16},(_,i)=>at(i%4*2,(i/4|0)*2).map((v,c)=>Math.floor((v+at(i%4*2+1,(i/4|0)*2)[c]+at(i%4*2,(i/4|0)*2+1)[c]+at(i%4*2+1,(i/4|0)*2+1)[c])/4))).flat()
}
// Two compressors pick other block ends. A compressed picture may lose no more against its source than Unity's does.
function compressed(key,want,got,out) {
    if(got?.length!==want.length) return out.push(`${key}: ${got?.length} channels, want ${want.length}`)
    const source=picture(key), [most,mean]=loss(source,got), [unityMost,unityMean]=loss(source,want)
    compression[key]={own:[most,mean],unity:[unityMost,unityMean]}
    if(most>unityMost+2||mean>unityMean+0.5) out.push(`${key}: loss ${most}/${mean}, Unity ${unityMost}/${unityMean}`)
}
function differences(want,got,path,out) {
    if(Array.isArray(want)) {
        if(!Array.isArray(got)||got.length!==want.length) return out.push(`${path}: got ${JSON.stringify(got)?.slice(0,120)} want ${JSON.stringify(want).slice(0,120)}`)
        want.forEach((v,i)=>differences(v,got[i],path+'['+i+']',out))
    } else if(typeof want==='number'&&!Number.isInteger(want)) {
        if(!(Math.abs(got-want)<=1e-6+1e-5*Math.abs(want))) out.push(`${path}: got ${got} want ${want}`)
    } else if(got!==want&&!(path.startsWith('mip7x6')&&Math.abs(got-want)<=1)) out.push(`${path}: got ${got} want ${want}`)
}
for(const [name,cases] of sections) {
    await test(`${name.slice(1)}: ${cases.length} values equal Unity`,()=>{
        const out=[]
        for(const [key,want] of cases) {
            if(key.endsWith('.png')&&actual[key]) differences(png(want),png(actual[key]),key,out)
            // Two JPEG encoders write different files. What a reader gets from them must be close.
            else if(/^jpg\d$/.test(key)) assert.deepEqual(actual[key]?.slice(0,4),want.slice(0,4),key)
            else if(/^jpg\d\.loaded$/.test(key)) jpeg(key,want,actual[key],unityFiles[key],out)
            else if(name==='#dxt'&&/^(size\d|rgb\d|mip1)\.pixels$/.test(key)) compressed(key,want,actual[key],out)
            // One texel and one filtered sample of our own blocks: within 3 levels.
            else if(key==='texel.pixels') want.flat().forEach((v,i)=>{ if(!(Math.abs(v-actual[key]?.flat()[i])<=3.5/255)) out.push(`${key}[${i}]: got ${actual[key]?.flat()[i]} want ${v}`) })
            else differences(want,actual[key],key,out)
        }
        assert.equal(out.length,0,`${out.length} differences\n`+out.slice(0,200).join('\n'))
    })
}
console.log('JPEG loss against the source, largest and mean channel difference',JSON.stringify(jpegs))
console.log('Compression loss against the source, largest and mean channel difference',JSON.stringify(compression))
// 12 pictures in the browser and on Linux, and the draw calls of 1,000 sprites.
if(process.env.DISPLAY) await import('./textures/picture.mjs')
else execFileSync('xvfb-run',['-a',process.execPath,'test/textures/picture.mjs'],{stdio:'inherit'})
