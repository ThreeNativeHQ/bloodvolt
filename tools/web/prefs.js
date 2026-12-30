// PlayerPrefs of the browser: localStorage holds the bytes of the app. It reads them before start, writes them after a
// frame in which the app saved, and saves one more time when the page closes. A worker has no localStorage.
export function prefs(wasm) {
  const store = globalThis.localStorage, key = 'unity:' + (globalThis.location?.pathname ?? '') + ':prefs'
  if (!store || !wasm.prefs_block) return () => {}
  const saved = store.getItem(key)
  if (saved) {
    const bytes = Uint8Array.from(atob(saved), c => c.charCodeAt(0))
    const at = wasm.blood_alloc(bytes.length, 16) >>> 0
    if (at) {
      new Uint8Array(wasm.memory.buffer).set(bytes, at)
      wasm.prefs_load(at, bytes.length)
      wasm.blood_free(at, bytes.length)
    }
  }
  const block = Number(wasm.prefs_block())
  let seen = new DataView(wasm.memory.buffer).getBigUint64(block, true)
  return () => {
    const view = new DataView(wasm.memory.buffer), count = view.getBigUint64(block, true)
    if (count === seen) return
    seen = count
    const at = Number(view.getBigUint64(block + 8, true)), length = Number(view.getBigUint64(block + 16, true))
    let text = ''
    for (const byte of new Uint8Array(wasm.memory.buffer, at, length)) text += String.fromCharCode(byte)
    // A full store or a private window refuses the write. The game keeps its values in memory.
    try { store.setItem(key, btoa(text)) } catch (error) { console.warn(error.message) }
  }
}
