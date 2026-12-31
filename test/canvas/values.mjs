// Runs the sections of test/canvas/app in fresh instances and prints their values as JSON. A section runs alone
// because Unity gives every case a new scene, and an engine state outlives one wasm call.
import {readFileSync,readdirSync} from 'node:fs'
import {join} from 'node:path'

const [wasm,resources]=process.argv.slice(2)
const module=new WebAssembly.Module(readFileSync(wasm))
const files=readdirSync(resources).map(name=>[Buffer.from('Resources/'+name),readFileSync(join(resources,name))])
const all={}
for(let which=0;which<7;which++) {
    const e=new WebAssembly.Instance(module).exports
    e.preload()
    const give=(url,data)=>{
        const up=e.cells(BigInt(url.length))
        new Uint8Array(e.memory.buffer).set(url,Number(up))
        const dp=e.cells(BigInt(data.length))
        new Uint8Array(e.memory.buffer).set(data,Number(dp))
        return [up,BigInt(url.length),dp,BigInt(data.length)]
    }
    for(const [url,data] of files) e.give(...give(url,data))
    const at=Number(e.values(which)),length=new DataView(e.memory.buffer).getUint32(at,true)
    Object.assign(all,JSON.parse(Buffer.from(new Uint8Array(e.memory.buffer,at+4,length)).toString('utf8')))
}
process.stdout.write(JSON.stringify(all))
