// Time.realtimeSinceStartup moves inside a frame, as the manual of Unity 6000.7 says: a script measures its own time
// with it. The Linux player reads the clock of the system. The web host gives a module no import, so a page cannot.
//   node test/realtime.mjs
import { execFileSync } from 'node:child_process'
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)
const work = mkdtempSync(join(tmpdir(), 'ua008b-realtime-'))
try {
  execFileSync('tools/workspace', [work])
  cpSync('test/realtime', join(work, 'app'), { recursive: true })
  const config = join(work, 'workspace.blood')
  writeFileSync(config, readFileSync(config, 'utf8').replace('] }', ', "app"] }'))
  execFileSync('tools/lower/build', [work, 'app', 'realtime.root', '--release', '--emit', 'cdylib', '-o', 'realtime.so'], { stdio: 'inherit' })
  execFileSync('python3', ['-c', `
import ctypes, time
lib = ctypes.CDLL('./realtime.so')
lib.now.restype = ctypes.c_double
lib.frame()
a = lib.now()
time.sleep(0.05)
b = lib.now()
lib.frame()
c = lib.now()
assert b - a >= 0.05, f'inside one frame the clock moved {b - a} s in 0.05 s'
assert c >= b, f'the clock went back from {b} to {c} at the next frame'
print(f'realtimeSinceStartup moved {b - a:.3f} s inside one frame')
`], { cwd: work, stdio: 'inherit' })
} finally { rmSync(work, { recursive: true, force: true }) }
