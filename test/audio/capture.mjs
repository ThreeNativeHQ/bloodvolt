// Exercise the actual player loop with synthetic host records, including the exact PCM sent back for playback.
import {strict as assert} from 'node:assert'
import {execFileSync} from 'node:child_process'
import {mkdtempSync, readFileSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
import {drive} from '../input/drive.js'
import {textWords} from '../../.tools/threeblood/host/web/input.js'

const unity = JSON.parse(readFileSync('test/golden/audio/capture/values.json'))
const dir = mkdtempSync(join(tmpdir(), 'ua013c-'))
let bytes
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/audio/capture/app')], {cwd:dir, stdio:'inherit'})
  bytes = readFileSync(join(dir,'dist/app.wasm'))
} finally { rmSync(dir,{recursive:true,force:true}) }
const app = await drive(bytes,320,240)
const {probe} = app.wasm
let time = 0
function frame() { app.frame(time += 16); return app.commands(40,87) }
assert.equal(probe(0),0)
assert.deepEqual([probe(1),probe(2),probe(3),!!probe(4)],unity.clip)
const first = frame()
assert.equal(first[0][0],85)
const [,id,rate,len] = first.find(([op])=>op===86)
assert.deepEqual([rate,len],[48000,0])
app.push(8,[0,0,...textWords('ua013c')])
app.push(8,[])
app.push(9,[id,1,rate])
const pcm = (...samples)=>new Uint32Array(Float32Array.from(samples).buffer)
app.push(10,[id,47999,0,...pcm(0.25,-0.5)])
probe(8)
const play = frame()
assert.equal(!!probe(9),unity.listed)
assert.deepEqual([probe(10),probe(11)],unity.limits)
assert.deepEqual([probe(12),!!probe(13)],unity.missing)
assert.equal(probe(14),1)
assert.equal(probe(5),1)
const data = play.find(([op])=>op===43)
assert.equal(data.at(-1),pcm(0.25)[0])
assert.equal(data[7],pcm(-0.5)[0])
assert.ok(play.some(([op,,,buffer])=>op===46 && buffer===data[1]))
app.push(10,[id,48001,0,...pcm(0.75)])
assert.equal(frame().find(([op])=>op===43)[8],pcm(0.75)[0])
assert.deepEqual([probe(6),!!probe(4)],unity.end)
assert.ok(frame().some(([op,n])=>op===87 && n===id))
probe(7)
const again = probe(7)
assert.deepEqual([again===1,again===2],unity.again)
const starts = frame().filter(([op])=>op===86)
assert.equal(starts.length,2)
app.push(9,[starts[0][1],2,rate])
frame()
assert.equal(probe(15),1)
app.push(10,[starts[1][1],47999,0,...pcm(1,2)])
assert.ok(frame().some(([op,n])=>op===87 && n===starts[1][1]))
assert.deepEqual([probe(5),!!probe(15)],unity.finish)
assert.equal(probe(20),1,'one-shot retained the last sample without wrapping')
probe(7)
app.push(9,[frame().find(([op])=>op===86)[1],3,rate])
frame()
assert.equal(probe(15),0)
for (const n of [0,1,3601]) {
  assert.equal(unity['invalid'+n],'ArgumentException')
  const fresh = await drive(bytes,320,240)
  assert.throws(()=>fresh.wasm.probe(n===1?16:17+n),WebAssembly.RuntimeError)
}
console.log('capture, loop, live playback, bounds, restart, denial and stop passed')
