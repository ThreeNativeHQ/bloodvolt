import { readFileSync } from 'node:fs'
const e = new WebAssembly.Instance(new WebAssembly.Module(readFileSync(process.argv[2]))).exports; e.__wasm_call_ctors?.()
const t = (name, f, n = 1) => { const a = []; let r; for (let i = 0; i < n; i++) { const s = performance.now(); r = f(i); a.push(performance.now() - s) } a.sort((x, y) => x - y); console.log(name.padEnd(34), a[n >> 1].toFixed(3), 'ms'); return r }
const p = t('create 10,000 objects', () => e.make(10000n))
t('set and read 10,000 rotations', i => e.rotate(p, i % 2 ? -.6 : .6), 60)
t('10,000 transform + gameObject', () => e.getc(p), 60)
t('200 spawned and destroyed, 10k live', () => e.churn(200n), 30)
t('destroy 10,000 objects', () => e.wipe(p))
