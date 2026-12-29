// Counts calls of the Blood allocator: patches `global n += 1` into the function that blood_alloc calls and exports n.
// For a module without imports, which tools/runtime/build gives.
import assert from 'node:assert/strict'

function leb(n) { const out = []; do { const low = n % 128; n = Math.floor(n / 128); out.push(n ? low | 128 : low) } while (n); return out }

export function countAllocations(bytes) {
  let at = 8
  const u = () => { let value = 0, scale = 1, byte; do { byte = bytes[at++]; value += (byte & 127) * scale; scale *= 128 } while (byte & 128); return value }
  const take = n => bytes.subarray(at, at += n)
  const sections = []
  while (at < bytes.length) { const id = bytes[at++]; sections.push([id, take(u())]) }
  assert.ok(!sections.some(([id]) => id === 2), 'the module has imports')
  const vector = id => { bytes = sections.find(s => s[0] === id)[1]; at = 0; return u() }

  let entry
  for (let i = 0, n = vector(7); i < n; i++) { const name = Buffer.from(take(u())).toString(); at++; const index = u(); if (name === 'blood_alloc') entry = index }
  const bodies = Array.from({ length: vector(10) }, () => take(u()))
  // blood_alloc is: no locals, local.get 0, local.get 1, call, end.
  bytes = bodies[entry]; at = 0
  assert.deepEqual([...take(6)], [0, 0x20, 0, 0x20, 1, 0x10], 'blood_alloc changed its shape')
  const allocator = u()
  bytes = bodies[allocator]; at = 0
  for (let i = 0, n = u(); i < n; i++) { u(); at++ }
  const globals = vector(6), rest = sections.find(s => s[0] === 6)[1].subarray(at), count = leb(globals)
  const body = bodies[allocator]
  bytes = body; at = 0
  for (let i = 0, n = u(); i < n; i++) { u(); at++ }
  bodies[allocator] = Buffer.concat([body.subarray(0, at), Buffer.from([0x23, ...count, 0x41, 1, 0x6a, 0x24, ...count]), body.subarray(at)])

  const set = (id, content) => { sections.find(s => s[0] === id)[1] = content }
  set(10, Buffer.concat([Buffer.from(leb(bodies.length)), ...bodies.flatMap(b => [Buffer.from(leb(b.length)), b])]))
  set(6, Buffer.concat([Buffer.from(leb(globals + 1)), rest, Buffer.from([0x7f, 1, 0x41, 0, 0x0b])]))
  const exports = vector(7), name = Buffer.from('allocations')
  set(7, Buffer.concat([Buffer.from(leb(exports + 1)), sections.find(s => s[0] === 7)[1].subarray(at), Buffer.from([name.length]), name, Buffer.from([3, ...count])]))
  return new WebAssembly.Module(Buffer.concat([Buffer.from([0, 0x61, 0x73, 0x6d, 1, 0, 0, 0]), ...sections.flatMap(([id, content]) => [Buffer.from([id, ...leb(content.length)]), content])]))
}
