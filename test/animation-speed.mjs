// node test/animation-speed.mjs. The same pinned clip, poses and phases run on Linux and Wasm.
import {execFileSync} from 'node:child_process'
import {mkdtempSync,rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
process.chdir(new URL('..',import.meta.url).pathname)
const dir=mkdtempSync(join(tmpdir(),'ua011-speed-'))
const run=(cmd,...args)=>execFileSync(cmd,args,{stdio:'inherit'})
try {
  run('bash','test/animation/build-speed',dir)
  run('tools/gpu-lock','sh','-ec',`
    uptime
    python3 test/animation/native.py "$1"
    node test/animation/wasm.mjs "$1"
  `,'ua011',dir)
} finally { rmSync(dir,{recursive:true,force:true}) }
