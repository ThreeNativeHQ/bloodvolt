// Canvas, RectTransform and text against the values that Unity wrote (test/canvas/unity).
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {execFileSync,spawnSync} from 'node:child_process'
import {readFileSync,writeFileSync,mkdtempSync,rmSync,mkdirSync,cpSync} from 'node:fs'
import {join} from 'node:path'
import {tmpdir} from 'node:os'

const golden=JSON.parse(readFileSync('test/golden/canvas/values.json'))
const dir=mkdtempSync(join(tmpdir(),'ua016-'))
let actual
try {
    cpSync('test/canvas/app',join(dir,'app'),{recursive:true})
    mkdirSync(join(dir,'app/assets'),{recursive:true})
    cpSync('test/canvas/unity/Resources',join(dir,'app/assets/Resources'),{recursive:true})
    const wasm=join(dir,'canvas.wasm')
    execFileSync('tools/runtime/build',[join(dir,'app'),'canvascase.root',wasm],{stdio:'inherit'})
    // A canvas event that calls itself again would hang here: the run has a limit.
    const run=spawnSync(process.execPath,['test/canvas/values.mjs',wasm,join(dir,'app/assets/Resources')],{encoding:'utf8',timeout:120000,maxBuffer:64*1024*1024})
    assert.equal(run.status,0,'the values app ends: '+run.stderr)
    actual=JSON.parse(run.stdout)
} finally { rmSync(dir,{recursive:true,force:true}) }

// Text that the Unity font engine lays out: the atlas packing (UVs) differs from stb_truetype (see
// api/unity/checked/016.txt). Every CharacterInfo field but the UVs is compared and the UV spans are checked.
// Of the TextGenerator keys every field is compared; the glyph quad UVs are skipped.
// Unity's oracle writes a Color32 as its ToString() text: RGBA(0, 20, 30, 255).
const colour=v=>typeof v==='string'&&/^RGBA\(/.test(v)?v.slice(5,-1).split(',').map(Number):v

function compare(a,b,tol,path,out) {
    b=colour(b)
    if(typeof a==='number'&&typeof b==='number') { if(!(Math.abs(a-b)<=tol*Math.max(1,Math.abs(b)))) out.push(`${path} ${a} vs ${b}`); return }
    if(Array.isArray(a)&&Array.isArray(b)) {
        if(a.length!==b.length) { out.push(`${path} len ${a.length} vs ${b.length}`); return }
        for(let i=0;i<a.length;i++) compare(a[i],b[i],tol,`${path}[${i}]`,out)
        return
    }
    if(a!==b) out.push(`${path} ${JSON.stringify(a)} vs ${JSON.stringify(b)}`)
}

await test('the font reader tries again after a file that is not a font',()=>{
    // The same address and size held a bad file first: a new good font there must load. Two calls of font_open.
    const dir=mkdtempSync(join(tmpdir(),'ua016-font-'))
    try {
        const source=join(dir,'fonttest.c'), exe=join(dir,'fonttest')
        writeFileSync(source,`#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
int32_t font_open(const uint8_t *data, size_t n);
int main(int argc, char **argv) {
    FILE *f = fopen(argv[1], "rb");
    if (!f) return 2;
    fseek(f, 0, SEEK_END); long n = ftell(f); rewind(f);
    uint8_t *buf = malloc(n);
    memset(buf, 0, n);
    int32_t bad = font_open(buf, (size_t)n);
    fread(buf, 1, (size_t)n, f); fclose(f);
    int32_t good = font_open(buf, (size_t)n);
    printf("%d %d\\n", bad, good);
    free(buf);
    return bad == 0 && good == 1 ? 0 : 1;
}`)
        execFileSync('clang',['-O0','-I','tools/codecs/.cache','tools/codecs/font.c',source,'-lm','-o',exe],{stdio:'inherit'})
        const out=execFileSync(exe,['test/canvas/unity/Resources/NotoSans-Regular.ttf'],{encoding:'utf8'}).trim()
        assert.equal(out,'0 1')
    } finally { rmSync(dir,{recursive:true,force:true}) }
})

await test('values match Unity',()=>{
    // No operating system fonts in the browser or the Linux player (api/unity/checked/016.txt).
    assert.deepEqual(actual['font.os'],[true,0,0])
    const out=[]
    for(const [key,value] of Object.entries(golden)) {
        if(key.startsWith('#')) continue
        assert.ok(key in actual,'missing '+key)
        if(/^gen\..*\.v\d$/.test(key)) {
            // position, colour, normal, tangent: the UVs follow the atlas packing.
            const a=actual[key],b=value
            assert.equal(a.length,b.length,key)
            for(const i of [0,1,3,4]) compare(a[i],b[i],0.001,`${key}[${i}]`,out)
            continue
        }
        if(/^gen\./.test(key)) {
            const a=actual[key],b=value
            assert.equal(a.length,b.length,key)
            for(let i=0;i<a.length;i++) compare(a[i],b[i],0.001,`${key}[${i}]`,out)
            continue
        }
        if(/^ci\./.test(key)) {
            const without=value.map((v,i)=>[12,13,14,15].includes(i)?null:v)
            const got=actual[key].map((v,i)=>[12,13,14,15].includes(i)?null:v)
            compare(got,without,0.0001,key,out)
            // The UV rectangle spans glyphWidth x glyphHeight in the atlas (256 wide at this size).
            const ci=actual[key],glyphWidth=ci[4],glyphHeight=ci[5]
            if(ci[0]) {
                const u0=ci[12][0],u1=ci[13][0],v0=ci[12][1],v1=ci[14][1]
                assert.ok(Math.abs(Math.abs(u1-u0)*256-glyphWidth)<=0.01,key+' u span')
                assert.ok(Math.abs(Math.abs(v1-v0)*256-glyphHeight)<=0.01,key+' v span')
                for(const u of [u0,u1,v0,v1]) assert.ok(u>=0&&u<=1,key+' uv in range')
            }
            continue
        }
        const tol=/^s\d+x\d+\.l\d+$|rect|child|grand|world|rtu|sp\.|fit|edge|ins|sets|an\.|underplain|order|flip|contains/.test(key)?0.001:0.0001
        compare(actual[key],value,tol,key,out)
    }
    // AddUIVertexStream adds the vertices to the streams (the Unity oracle wrote 0 verts back for an empty list).
    assert.deepEqual(actual['ui.add'],[8,[0,0,0],[0,20,30,255],[0,0,-1],[1,0,0,-1]])
    // Review round 1: 100 texture changes keep one live material and remake nothing afterwards.
    assert.deepEqual(actual['live.materials'],[1,101])
    // A ScreenSpaceCamera canvas follows its camera: move, zoom, a new target texture, a turn and a new field of view.
    const [fx,fy,fz,fax,fay,fbx,fpw,fph,fm,ft2,fr,ff,rz,rw,fs4]=actual['follow']
    for(const [a,b] of [[fx,3],[fy,1],[fz,90],[fax,8/480],[fay,8/480],[fbx,8/400],[fpw,800],[fph,400],[fm,1],[ft2,1],
        [fr,1],[ff,1],[rz,Math.sin(Math.PI/18)],[rw,Math.cos(Math.PI/18)],[fs4,2*100*Math.tan(Math.PI/6)/400]])
        assert.ok(Math.abs(a-b)<0.0001,`follow ${a} vs ${b}`)
    // A new window size solves the root canvases again.
    assert.deepEqual(actual['resize'],[630,490,790,610,1])
    // A moving SpriteMask keeps one material over 100 frames.
    assert.ok(actual['mask.materials'][0]>0,'the mask made a material')
    assert.deepEqual(actual['mask.materials'],[actual['mask.materials'][0],actual['mask.materials'][0]])
    assert.deepEqual(out.slice(0,20),[],out.length+' differences')
})

await test('AC-2: 40 layouts at 3 sizes match Unity corners within 0.01',()=>{
    const keys=Object.keys(golden).filter(key=>/^s\d+x\d+\.l\d+$/.test(key))
    assert.equal(keys.length,120)
    let worst=0
    const walk=(a,b,key)=>{
        assert.equal(a.length,b.length,key)
        for(let i=0;i<a.length;i++) {
            if(Array.isArray(a[i])) walk(a[i],b[i],key)
            else worst=Math.max(worst,Math.abs(a[i]-b[i]))
        }
    }
    // The four world corners, and the rect.
    for(const key of keys) walk(actual[key],golden[key],key)
    assert.ok(worst<0.01,'worst corner difference '+worst)
})

// 8 canvas pictures in the browser and on Linux, and a still canvas that uploads nothing (AC-3, AC-4).
if(process.env.DISPLAY) await import('./canvas/picture.mjs')
else execFileSync('xvfb-run',['-a',process.execPath,'test/canvas/picture.mjs'],{stdio:'inherit'})
