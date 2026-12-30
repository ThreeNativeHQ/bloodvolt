import { execFileSync } from 'node:child_process'
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

process.chdir(new URL('../..', import.meta.url).pathname)
export const golden=JSON.parse(readFileSync('test/golden/physics/values.json'))
export function build(){
  const work=mkdtempSync(join(tmpdir(),'ua010-'))
  try {
    const file=join(work,'physics.wasm')
    execFileSync('tools/runtime/build',['test/physics','physics_test.root',file],{stdio:'inherit'})
    return readFileSync(file)
  } finally {rmSync(work,{recursive:true,force:true})}
}

export async function linux(run){
  const work=mkdtempSync(join(tmpdir(),'ua010-native-'))
  try {
    execFileSync('tools/workspace',[work])
    cpSync('test/physics',join(work,'app'),{recursive:true})
    const config=join(work,'workspace.blood')
    writeFileSync(config,readFileSync(config,'utf8').replace('] }',', "app"] }'))
    execFileSync('tools/lower/build',[work,'app','physics_test.root','--release','--emit','cdylib','-o','physics.so'],{stdio:'inherit'})
    if(run)return await run(work)
    const replay=code=>execFileSync('python3',['-c',`
import ctypes, sys
lib=ctypes.CDLL('./physics.so')
${code}
`],{cwd:work,maxBuffer:4<<20})
    return Buffer.concat([replay(`
lib.setup(1)
for i in range(500):
    lib.step()
    sys.stdout.buffer.write((1000-lib.sleeping()).to_bytes(2,'little'))
`),replay(`
out=(ctypes.c_float*319)()
lib.impacts()
for i in range(1,501):
    lib.step()
    if i<=20 or i in (250,500):
        lib.poses(out,ctypes.c_uint64(319))
        sys.stdout.buffer.write(bytes(out)[22*4:33*4])
`),replay(`
out=(ctypes.c_float*276)()
lib.setup(0)
for i in range(2000):
    lib.step()
    if i<250 or i>=499:
        lib.sample(out,ctypes.c_uint64(276))
        sys.stdout.buffer.write(bytes(out))
`)])
  } finally {rmSync(work,{recursive:true,force:true})}
}
