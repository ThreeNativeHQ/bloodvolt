import { readFileSync } from 'node:fs'; import { loadavg } from 'node:os'
const m = new WebAssembly.Module(readFileSync(process.argv[2]))
for (const [kind, name] of [[0, 'mover'], [1, 'chaser']]) {
  const e = new WebAssembly.Instance(m).exports; e.__wasm_call_ctors?.(); e.setup(kind)
  for (let i = 0; i < 200; i++) e.tick()
  const b = e.memory.buffer.byteLength, t = []
  for (let i = 0; i < 1500; i++) { const s = performance.now(); e.tick(); t.push(performance.now() - s) }
  t.sort((a, b) => a - b); console.log(name, 'p50', t[750].toFixed(3), 'p95', t[1425].toFixed(3), 'ms, growth', e.memory.buffer.byteLength - b, 'result', e.result(0)+e.result(1), 'load', loadavg()[0].toFixed(1))
}
