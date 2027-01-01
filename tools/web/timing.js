// FrameTimingManager in the browser: a page has no clock inside a frame, so the host measures the frame call of the engine.
// The engine and the host share four numbers in memory (frameTimingBlock): 1 while the game captures, the start and the
// end of the last call in milliseconds, and 1 for ?stats in the address, which is written before the start of the app.
// So a frame stays one call, and a game that does not capture reads no clock.
export function timing(wasm) {
  const block = Number(wasm.timing_block())
  const view = () => new DataView(wasm.memory.buffer)
  if (new URLSearchParams(location.search).has('stats')) view().setFloat64(block + 24, 1, true)
  return {
    start: () => view().getFloat64(block, true) ? performance.now() : 0,
    end(started) {
      if (!started) return
      const ended = performance.now()
      view().setFloat64(block + 8, started, true)
      view().setFloat64(block + 16, ended, true)
    },
  }
}
