// Run under the project GPU lock. Measure the synchronous simulation and count readback on both hosts.
import {execFileSync} from 'node:child_process'
import {mkdtempSync,mkdirSync,copyFileSync,readFileSync,rmSync,writeFileSync} from 'node:fs'
import {homedir,loadavg,tmpdir} from 'node:os'
import {join} from 'node:path'
import assert from 'node:assert/strict'

const dir=mkdtempSync(join(tmpdir(),'ua014-speed-'))
function stats(name,times) {
    assert.equal(times.length,120)
    times.sort((a,b)=>a-b)
    console.log(name,{median:times[60],p95:times[113],load:loadavg()})
    return times[60]
}
try {
    for(const sub of ['Assets','Packages','ProjectSettings','player']) mkdirSync(join(dir,sub))
    copyFileSync('tools/oracle/project/manifest.json',join(dir,'Packages/manifest.json'))
    copyFileSync('test/particles/speed/ParticleSpeed.cs',join(dir,'Assets/ParticleSpeed.cs'))
    writeFileSync(join(dir,'ProjectSettings/ProjectVersion.txt'),'m_EditorVersion: 6000.7.0f1\n')
    const editor=process.env.UNITY||join(homedir(),'Unity/Hub/Editor/6000.7.0f1/Editor')
    const options={cwd:dir,stdio:'inherit',timeout:180000}
    try {
        execFileSync(join(editor,'Unity'),['-batchmode','-quit','-projectPath',dir,'-logFile','build.log','-executeMethod','ParticleSpeed.Build'],options)
        execFileSync('./player/Particles.x86_64',['-batchmode','-nographics','-logFile','player.log'],options)
    } catch(error) {
        for(const log of ['build.log','player.log']) {
            try { console.error(readFileSync(join(dir,log),'utf8').slice(-1800)) } catch {}
        }
        throw error
    }
    const unity=stats('Unity release ms',readFileSync(join(dir,'unity-ms'),'utf8').trim().split(/\s+/).map(Number))
    const work=join(dir,'native')
    execFileSync('tools/workspace',[work])
    execFileSync('cp',['-R','test/particles/app',join(work,'app')])
    execFileSync('sed',['-i','s/\\] }/, "app"] }/',join(work,'workspace.blood')])
    execFileSync('tools/lower/build',[work,'app','game.root','--release','--emit','cdylib','-o','speed.so'],{stdio:'inherit'})
    execFileSync("python3",["test/particles/speed/replay.py",join(work,"speed.so")],{stdio:"inherit"})
    const native=stats('Linux ms',JSON.parse(execFileSync('python3',['test/particles/speed/native.py',join(work,'speed.so')],{encoding:'utf8'})))
    const file=join(dir,'particles.wasm')
    execFileSync('tools/runtime/build',['test/particles/app','game.root',file],{stdio:'inherit'})
    const e=new WebAssembly.Instance(new WebAssembly.Module(readFileSync(file))).exports
    const id=e.populate(),times=[]
    for(let i=-30;i<120;i++){
        const start=performance.now()
        const count=e.step(id)
        const ms=performance.now()-start
        assert.equal(count,100000)
        if(i>=0)times.push(ms)
    }
    const wasm=stats('Wasm ms',times)
    if (wasm>unity) {
        const bytes=e.memory.buffer.byteLength
        for(const [i,label] of ['motion','+velocity','+force','+spin','+size'].entries()){
            e.profileCase(id,i)
            const sample=[]
            for(let j=0;j<40;j++){
                const start=performance.now()
                const count=e.step(id)
                sample.push(performance.now()-start)
                assert.equal(count,100000)
            }
            console.log(label,'median ms',sample.sort((a,b)=>a-b)[20])
        }
        assert.equal(e.memory.buffer.byteLength,bytes)
    }
    assert.ok(Math.max(native,wasm)<=unity,`Linux ${native}, Wasm ${wasm} ms vs Unity ${unity} ms`)
} finally { rmSync(dir,{recursive:true,force:true}) }
