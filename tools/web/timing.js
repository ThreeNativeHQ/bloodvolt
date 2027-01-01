// FrameTimingManager in the browser: a page has no clock inside a frame, so the host measures the frame call of the engine.
// The engine and the host share two numbers in memory (frameTimingBlock): 1 while the game captures, and the last time
// in milliseconds. So a frame stays one call, and a game that does not capture reads no clock.
export function timing(wasm) {
  const block = Number(wasm.timing_block())
  const view = () => new DataView(wasm.memory.buffer)
  return {
    start: () => view().getFloat64(block, true) ? performance.now() : 0,
    end(started) { if (started) view().setFloat64(block + 8, performance.now() - started, true) },
  }
}
