// Runs the wasm of the test app: the frame protocol of the host's app.js without a GPU. Node and the browser page use it.
const CAPACITY = 1 << 18
const INPUT_MARK = 0x4e494254 // src/gpu/stream.blood of ThreeBlood

export async function drive(bytes, width, height) {
  const module = await WebAssembly.compile(bytes)
  const imports = WebAssembly.Module.imports(module)
  if (imports.some(i => i.kind !== 'memory' || i.module !== 'env' || i.name !== 'memory')) throw Error('Unexpected Wasm import')
  const env = imports.length ? {memory:new WebAssembly.Memory({initial:1024,maximum:32768,shared:true})} : {}
  const wasm = (await WebAssembly.instantiate(module,{env})).exports
  wasm.__wasm_call_ctors()
  const output = wasm.blood_alloc(CAPACITY * 4, 16) >>> 0
  const app = wasm.start(width, height, 0)
  let records = []
  const at = address => Number(address)
  return {
    wasm,
    push(kind, payload) { records.push([kind, payload.length + 2, ...payload]) },
    resize(w, h) { wasm.resize(app, w, h) },
    // The window calls 90 to 99 of the last frame, each as [code, ...words]. The frame header has their address and count.
    commands(low = 90, high = 99) {
      const header = new Uint32Array(wasm.memory.buffer, output, 16)
      const words = new Uint32Array(wasm.memory.buffer, header[10], header[12])
      const found = []
      for (let at = 0; at < words.length; at += words[at] >>> 8) {
        if (!(words[at] >>> 8)) throw Error('Invalid command')
        const code = words[at] & 255
        if (code >= low && code <= high) found.push([code, ...words.subarray(at + 1, at + (words[at] >>> 8))])
      }
      return found
    },
    frame(time) {
      const words = new Uint32Array(wasm.memory.buffer, output, CAPACITY)
      if (records.length) {
        let end = 2
        for (const record of records) { words.set(record, end); end += record.length }
        words[0] = INPUT_MARK
        words[1] = end
        records = []
      }
      wasm.frame(app, time, output, CAPACITY)
    },
    // The rows of the recorder, one list of numbers for each frame.
    rows() {
      const base = at(wasm.rows())
      const all = new Float32Array(wasm.memory.buffer, base, 100000)
      const rows = []
      for (let i = 1; i <= all[0]; i += all[i] + 1) rows.push([...all.subarray(i + 1, i + 1 + all[i])])
      return rows
    },
    text(name) {
      const base = at(wasm[name]())
      const length = new Uint32Array(wasm.memory.buffer, base, 1)[0]
      return new TextDecoder().decode(new Uint8Array(wasm.memory.buffer, base + 4, length).slice())
    },
  }
}
