// Debug.Log in the browser: writes the lines that wait in the app (tools/platform/bridge.c) to the console.
export function log(wasm) {
  const block = Number(wasm.log_block())
  return () => {
    const view = new DataView(wasm.memory.buffer), end = block + 8 + view.getUint32(block, true), lost = view.getUint32(block + 4, true)
    for (let at = block + 8; at < end;) {
      const kind = view.getInt32(at, true), length = view.getUint32(at + 4, true)
      // slice, because TextDecoder does not take shared memory.
      const text = new TextDecoder().decode(new Uint8Array(wasm.memory.buffer, at + 8, length).slice())
      console[kind === 3 ? 'log' : kind === 2 ? 'warn' : 'error'](text)
      at += 8 + (length + 3 & ~3)
    }
    if (lost) console.warn(lost + ' more log lines in this frame')
    view.setUint32(block, 0, true)
    view.setUint32(block + 4, 0, true)
  }
}
