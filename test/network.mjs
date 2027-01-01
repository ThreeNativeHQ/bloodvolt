// PRD-055: a game plays online with the names of Unity Transport.
//   node test/network.mjs unity   the two stream types and NetworkEndpoint against test/golden/network (test/network/unity)
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

const parts = process.argv.slice(2), runs = name => parts.length === 0 || parts.includes(name)
const golden = JSON.parse(readFileSync('test/golden/network/values.json'))
const dir = mkdtempSync(join(tmpdir(), 'network-'))
process.on('exit', () => rmSync(dir, { recursive: true, force: true }))

const program = join(dir, 'network.wasm')
execFileSync('tools/runtime/build', ['test/network/app', 'game.root', program], { stdio: 'inherit' })
const module = new WebAssembly.Module(readFileSync(program))
const textAt = (game, at) => new TextDecoder().decode(new Uint8Array(game.memory.buffer, Number(at) + 4, new DataView(game.memory.buffer).getUint32(Number(at), true)))

if (runs('unity')) {
  const game = new WebAssembly.Instance(module).exports
  game.__wasm_call_ctors?.()
  const got = JSON.parse(textAt(game, game.unity()))
  // A stream has one owner in Blood, so it has no copies. The Editor throws for a stream that nobody made.
  const own = ['copy writer', 'copy writer after', 'copy reader', 'default reader', 'default writer']
  const want = Object.fromEntries(Object.entries(golden).filter(([name]) => /^(stream|read|end|seek|full|copy|default|zero|little|endpoint)/.test(name) && !own.includes(name)))
  for (const name of Object.keys(want)) assert.deepEqual(got[name], want[name], name)
  assert.deepEqual(Object.keys(got).sort(), Object.keys(want).sort())
  console.log('streams and endpoints equal Unity:', Object.keys(want).length)
}
