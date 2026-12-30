// PRD-019: what the sample game needed. Scripts get the physics messages of Unity, in the same step and from the
// same colliders, and a static list of a script keeps what other scripts add to it.
import assert from 'node:assert/strict'
import {execFileSync} from 'node:child_process'
import {mkdtempSync, readFileSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'

const golden = JSON.parse(readFileSync('test/golden/gameplay/values.json'))
const dir = mkdtempSync(join(tmpdir(), 'ua019-'))
let module
try {
    const file = join(dir, 'gameplay.wasm')
    execFileSync('tools/runtime/build', ['test/gameplay/app', 'game.root', file], {stdio: 'inherit'})
    module = new WebAssembly.Module(readFileSync(file))
} finally { rmSync(dir, {recursive: true, force: true}) }
const game = new WebAssembly.Instance(module).exports
game.__wasm_call_ctors?.()
const at = Number(game.run()), length = new DataView(game.memory.buffer).getUint32(at, true)
const text = new TextDecoder().decode(new Uint8Array(game.memory.buffer, at + 4, length))
const got = Object.fromEntries(text.trim().split('\n').map(line => {
    const [name, rest] = [line.slice(0, line.indexOf(':')), line.slice(line.indexOf(':') + 1)]
    return [name, name === 'lists' ? rest.split(',').map(JSON.parse) : rest ? rest.split('|') : []]
}))
// The oracle reads in the middle of its fifth frame: compare the four whole frames.
const whole = lines => lines.map(line => line.replace(/ 4[SUL]/g, ''))
assert.deepEqual({...got, starts: whole(got.starts)}, {...golden, starts: whole(golden.starts)})
console.log('gameplay values equal Unity:', Object.values(golden).flat().length)
