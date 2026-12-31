// Resources, JSON and saved data against values that Unity wrote (PRD-015).
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {readFileSync,mkdtempSync,rmSync,readdirSync,statSync,cpSync} from 'node:fs'
import {join} from 'node:path'
import {tmpdir} from 'node:os'
import {inflateSync} from 'node:zlib'
import {resolve} from 'node:path'
import {browser} from './reference/browser.mjs'

const golden=JSON.parse(readFileSync('test/golden/assets/values.json'))
// The files of Resources are next to the Unity case. A build takes a copy of an app with them: Blood takes no links.
const resources='test/assets/unity/Resources'
// A rigged model with clips, from the examples of ThreeBlood.
const rig='.tools/threeblood/examples/stress/assets/mannequin.glb'
// A rig whose meshes hang under its bones, the warden of the sample game.
const warden='examples/game/assets/Resources/models/warden.glb'
function app(name,into) {
    const dir=join(into,name)
    cpSync(join('test/assets',name),dir,{recursive:true})
    cpSync(resources,join(dir,'assets/Resources'),{recursive:true})
    cpSync(rig,join(dir,'assets/Resources/models/mannequin.glb'))
    cpSync(warden,join(dir,'assets/Resources/models/warden.glb'))
    return dir
}
const dir=mkdtempSync(join(tmpdir(),'ua015-'))
let wasm
try {
    const file=join(dir,'assets.wasm')
    execFileSync('tools/runtime/build',[app('app',dir),'assetcase.root',file],{stdio:'inherit'})
    wasm=new WebAssembly.Module(readFileSync(file))
} finally { rmSync(dir,{recursive:true,force:true}) }
// One instance is one run of the game.
function game() {
    const e=new WebAssembly.Instance(wasm).exports
    const word=at=>Number(new DataView(e.memory.buffer).getBigUint64(at,true))
    return {e,
        values(name) {
            const at=Number(e[name]()), length=new DataView(e.memory.buffer).getUint32(at,true)
            return JSON.parse(new TextDecoder().decode(new Uint8Array(e.memory.buffer,at+4,length)))
        },
        saved() {
            const block=Number(e.saved())
            return Buffer.from(new Uint8Array(e.memory.buffer,word(block+8),word(block+16)))
        },
        load(bytes) {
            const at=e.cells(BigInt(bytes.length))
            new Uint8Array(e.memory.buffer).set(bytes,Number(at))
            e.load(at,BigInt(bytes.length))
        }
    }
}
// The golden file is one flat object, so a key in two sections would lose one of its values.
const keys=readFileSync('test/golden/assets/values.json','utf8').match(/^"[^"]*":/gm)
assert.equal(new Set(keys).size,keys.length,'the golden file has a key twice')
// The keys of one section of the golden file, such as #prefs.
function section(name) {
    const out={}
    let on=false
    for(const [key,value] of Object.entries(golden)) {
        if(key.startsWith('#')) on=key===name
        else if(on) out[key]=value
    }
    return out
}
function equal(want,got) {
    assert.ok(Object.keys(want).length>0)
    for(const [key,value] of Object.entries(want)) assert.deepEqual(got[key],value,key)
}

// Unity reads the files of Resources from the build. The host of a test in Node gives them to the game.
function files(run) {
    run.e.preload()
    const root=resources
    const give=bytes=>{ const at=run.e.cells(BigInt(bytes.length)); new Uint8Array(run.e.memory.buffer).set(bytes,Number(at)); return [at,BigInt(bytes.length)] }
    for(const name of readdirSync(root,{recursive:true})) if(statSync(join(root,name)).isFile()) {
        run.e.give(...give(Buffer.from('Resources/'+name)),...give(readFileSync(join(root,name))))
    }
    run.e.give(...give(Buffer.from('Resources/models/mannequin.glb')),...give(readFileSync(rig)))
    run.e.give(...give(Buffer.from('Resources/models/warden.glb')),...give(readFileSync(warden)))
    return run
}
test('Resources equals Unity',()=>{
    const want=section('#resources')
    // This engine has no GetType: an Object is its name.
    const bare=v=>Array.isArray(v)?v.map(bare):typeof v==='string'?v.replace(/^(TextAsset|Texture2D|GameObject|AudioClip) /,''):v
    // Unity writes the sizes of its meshes with more digits than a float holds.
    const short=v=>Array.isArray(v)?v.map(short):typeof v==='number'?Math.round(v*1e5)/1e5:v
    for(const key of Object.keys(want)) want[key]=short(bare(want[key]))
    assert.ok(Object.keys(want).length>0,'the golden file has no Resources values: run tools/oracle/run')
    // Unity throws an ArgumentNullException for the asset of a request that no call made. This engine gives null.
    want['request.new']='null'
    const got=files(game()).values('resources')
    for(const key of Object.keys(got)) got[key]=short(got[key])
    equal(want,got)
})
test('a glTF character is a prefab and 100 clones share its meshes and materials',()=>{
    const got=files(game()).values('prefab')
    const near=(a,b,key)=>a.forEach((v,i)=>assert.ok(Math.abs(v-b[i])<1e-4,key+' '+JSON.stringify(a)+' != '+JSON.stringify(b)))
    assert.deepEqual(got.loaded,[true,'hero',false,true])
    // Four meshes in each clone, and in all of them together two geometries and two materials.
    assert.deepEqual(got.shared,[400,2,2,true,'hero(Clone)',false])
    near(got.body[0],[0,1,0],'body'); assert.equal(got.body[1],3)
    // x changes its sign, as in the glTF import of Unity.
    near(got.arms[0],[-1,0,0],'left'); near(got.arms[1],[1,0,0],'right'); near(got.arms[2],[0.25,0.75,0.25],'scale')
    near(got.head[0],[0,1,0.25],'head'); near(got.head[1],[0,315,0],'turn'); near(got.head[2],[0,2,0.25],'world')
    assert.deepEqual(got.mesh.slice(0,2),[24,36]); near(got.mesh[2],[1,1,1],'bounds')
    assert.equal(got.winding,true)
    assert.deepEqual(got.rig,[false,true,'mannequin(Clone)',true,true,true])
    // The clone takes the place and the rotation of the call, as in Unity.
    near(got['rig.place'][0],[1,0,0],'rig place'); near(got['rig.place'][1],[0,0,0],'rig turn'); near(got['rig.place'][2],[0,0,0],'prefab turn')
    assert.deepEqual(got['rig.pose'],[true,true,true])
    // PRD-031 review 1: a mesh under a bone shares the material of the prefab with its clone and draws it.
    assert.deepEqual(got['rig.sigil'],[true,true,true,true])
    // The gem of the right shoulder: at the clone, after a frame with speed 0, and after Update(0).
    for(const at of got['rig.gem'])assert.ok(at[0]>0.2&&at[1]>1&&at[2]>0,'the gem is on the right shoulder in front, not at '+at)
    // A player with speed 0 draws the gem where its Transform is.
    for(const [name,[seen,at]] of Object.entries(files(game()).values('gem')))near(seen,at,name)
    assert.equal(files(game()).e.drawn(),16,'a player draws a rig beside a texture')
})
const run=game()
const json=run.values('json'), prefs=run.values('prefs'), texts=run.values('text')
// Unity imports each file again (Vorbis, quality 100), so its samples are close to the file, not equal.
test('Resources gives the AudioClips of Unity',()=>{
    const want=section('#audio')
    assert.ok(Object.keys(want).length>0,'the golden file has no audio values: run tools/oracle/run')
    const got=files(game()).values('audio')
    for(const [key,value] of Object.entries(want)) {
        if(!key.endsWith('.data')) {
            const bare=v=>Array.isArray(v)?v.map(bare):typeof v==='string'?v.replace(/^AudioClip /,''):typeof v==='number'?Math.round(v*1e5)/1e5:v
            assert.deepEqual(bare(got[key]),bare(value),key)
            continue
        }
        // Peak and root mean square: a shift of one sample fails both or the second.
        const errors=value.map((v,i)=>Math.abs(v-got[key][i])), peak=Math.max(...errors)
        const rms=Math.hypot(...errors)/Math.sqrt(errors.length)
        assert.ok(peak<0.04 && rms<0.01,key+' differs: peak '+peak+', rms '+rms)
        assert.ok(Math.max(...got[key].map(Math.abs))>0.2,key+' is silent')
    }
})

test('JsonUtility writes and reads the text of Unity',()=>{
    const want=section('#json')
    for(const [key,value] of Object.entries(want)) if(String(value).startsWith('throws ')) {
        // Unity throws an ArgumentException. This engine logs it and keeps the default values.
        want[key]=key==='from.bigint'?want.t1:want['from.empty']
    }
    // Unity gives null for an empty text, and memory that it did not clear for a null struct in a list.
    want['from.blank']=want['from.empty']
    // A C# enum holds any number. An enum of this engine keeps its value for a number with no name.
    want['from.enums']=want['from.enums'].replace('"b":77','"b":0')
    assert.match(want['from.elements'],/"points":\[/)
    for(const side of [want,json]) side['from.elements']=side['from.elements'].replace(/"points":\[.*?\],"none"/,'"none"')
    equal(want,json)
})
test('PlayerPrefs equals Unity',()=>equal(section('#prefs'),prefs))
test('TextAsset equals Unity',()=>{
    const want=section('#text')
    // Unity throws for a size that is not a multiple of the type. This engine traps.
    delete want['data.odd']
    equal(want,texts)
})

// The color at a place of a PNG, as parts of its width and height.
function picture(file) {
    const d=readFileSync(file), width=d.readUInt32BE(16), height=d.readUInt32BE(20), n=d[25]===6?4:3, line=width*n, data=[]
    for(let at=8;at<d.length;at+=12+d.readUInt32BE(at)) if(d.toString('ascii',at+4,at+8)==='IDAT') data.push(d.subarray(at+8,at+8+d.readUInt32BE(at)))
    const raw=inflateSync(Buffer.concat(data)), rows=Buffer.alloc(line*height)
    for(let y=0;y<height;y++) for(let x=0;x<line;x++) {
        const a=x>=n?rows[y*line+x-n]:0, b=y?rows[(y-1)*line+x]:0, c=x>=n&&y?rows[(y-1)*line+x-n]:0, p=a+b-c
        const paeth=Math.abs(p-a)<=Math.abs(p-b)&&Math.abs(p-a)<=Math.abs(p-c)?a:Math.abs(p-b)<=Math.abs(p-c)?b:c
        rows[y*line+x]=raw[y*(line+1)+1+x]+[0,a,b,(a+b)>>1,paeth][raw[y*(line+1)]]
    }
    return (x,y)=>[...rows.subarray((Math.floor(y*height)*width+Math.floor(x*width))*n).subarray(0,3)]
}
// The PlayerPrefs bytes: a kind, a key with its length, and four bytes of an int.
function ints(data) {
    const out={}
    for(let at=0;at<data.length;) {
        const length=data.readUInt32LE(at+1), key=data.toString('utf8',at+5,at+5+length)
        assert.equal(data[at],1,key)
        out[key]=data.readInt32LE(at+5+length)
        at+=9+length
    }
    return out
}
// What the game found in Resources at its start: the bytes of a text, the width of a picture, the parts of a model
// and the samples of all AudioClips, as Unity counts them.
const sound=['pcm16','pcm8','float','aiff','flac','vorbis','mpeg'].reduce((sum,name)=>sum+(section('#audio')['audio.'+name]?.[1]??0),0)
const loaded={text:12,width:8,parts:3,sound}
// One run is one start of the game. The values are those of the run before, so each start adds one.
function restart(name,build,check) {
    test(name,{timeout:900000},async()=>{
        const root=mkdtempSync(join(tmpdir(),'ua015-restart-'))
        try { build(app('restart',root),root); await check(root) } finally { rmSync(root,{recursive:true,force:true}) }
    })
}
restart('PlayerPrefs survives a restart in the browser',
    (source,root)=>execFileSync(resolve('tools/web/build'),[source],{cwd:root,stdio:'inherit'}),
    root=>browser(join(root,'dist'),async page=>{
        const read=async()=>ints(Buffer.from((await page.evaluate(()=>Object.values(localStorage)))[0],'base64'))
        // "saved" is the key of the Save call in the start of the game.
        const runs=count=>page.waitForFunction(count=>{
            const text=Object.values(localStorage)[0]
            return text && atob(text).includes('saved'+String.fromCharCode(count))
        },count)
        await runs(1)
        await page.reload()
        await runs(2)
        assert.deepEqual(await read(),{...loaded,saved:2,quit:1},'the page close of run 1 saved its last value')
    },async()=>{}))
restart('PlayerPrefs survives a restart on Linux',
    (source,root)=>execFileSync('tools/native/build',[source,join(root,'linux')],{stdio:'inherit'}),
    root=>{
        const config=join(root,'config'), file=join(config,'unity3d/DefaultCompany/restart/prefs')
        const env={...process.env,XDG_CONFIG_HOME:config,STRESS_MODE:'capture',STRESS_FRAMES:'2',STRESS_OUT:join(root,'frame.png')}
        for(const run of [1,2]) {
            execFileSync(join(root,'linux/threeblood-host'), [],{env,timeout:60000,stdio:'inherit'})
            assert.deepEqual(ints(readFileSync(file)),{...loaded,saved:run,quit:run})
        }
        // The camera is at the origin and looks along z with a field of view of 60 degrees at 16:9.
        const at=picture(env.STRESS_OUT)
        const red=([r,g,b],where)=>assert.ok(r>60 && r>g*2 && r>b*2,where+' is not the red coat: '+[r,g,b])
        red(at(0.5,0.5),'the body'); red(at(0.403,0.5),'one arm'); red(at(0.597,0.5),'the other arm')
        const [r,g,b]=at(0.5,0.327)
        assert.ok(r>60 && g>r*0.45 && g<r && b<g,'the head is not skin: '+[r,g,b])
        // The chest of each rig is light gray (base color 0.8) in the light of the scene, not black.
        for(const [x,name] of [[0.07,'the ImportRig prefab'],[0.806,'the clone']]) {
            const [r,g,b]=at(x,0.444)
            assert.ok(r>60 && g>60 && b>60 && Math.abs(r-b)<50,name+' is not lit gray: '+[r,g,b])
        }
        const sky=at(0.5,0.05)
        assert.ok(sky[2]>sky[0]+15 && sky[0]>60,'no sky above the character: '+sky)
        const middle=at(0.256,0.5)
        assert.ok(Math.abs(middle[0]-112)<40 && Math.abs(middle[1]-96)<50 && Math.abs(middle[2]-200)<20,'the quad does not show the texture: '+middle)
    })
