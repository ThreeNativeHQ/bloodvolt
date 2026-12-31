// node test/objects/trap.mjs   The translation page traps on Linux through a native library: a dead
// object, id 0, and made-up ids at indexes 0x0fffffff and 0xffffffff all trap use_after_free (18).
// The page reserves its whole 28-bit index range, so the generation check alone traps them.
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
const root = resolve(import.meta.dirname, '../..')
const dir = mkdtempSync(join(tmpdir(), 'ua026q-trap-'))
try {
  execFileSync(join(root, 'tools/native/library'), ['test/objects/trap', dir], {cwd: root, stdio: 'inherit'})
  const driver = `
import ctypes as C, sys
lib = C.CDLL(sys.argv[1])
lib.blood_last_trap_code.restype = C.c_int32
lib.blood_last_trap_msg.restype = C.c_char_p
lib.start.restype = C.c_uint64; lib.start.argtypes = [C.c_double] * 4
lib.seed_math.argtypes = [C.c_uint32] * 4
lib.seed_math(1, 2, 3, 4)
app = lib.start(1280, 720, 0, 1)
assert app, "start failed"
checked = 0
for name in ("trap_dead", "trap_zero", "trap_made", "trap_made_max"):
    fn = getattr(lib, name); fn.restype = C.c_uint64
    got = fn()
    code = lib.blood_last_trap_code()
    msg = lib.blood_last_trap_msg().decode()
    print(name, got, code, msg)
    assert got == 0 and code == 18, (name, got, code, msg)
    checked += 1
print(f"traps {checked} use_after_free")
`
  const out = execFileSync('python3', ['-c', driver, join(dir, 'app.so')], {encoding: 'utf8'})
  console.log(out.trim())
} finally { rmSync(dir, {recursive: true, force: true}) }
