// node tools/web/hook.mjs <dist/app.js>   Connects PlayerPrefs and Debug.Log to the ThreeBlood web host. It stops the build when the
// host no longer has one of these lines.
import { readFileSync, writeFileSync } from 'node:fs'

const file = process.argv[2]
let text = readFileSync(file, 'utf8')
for (const [line, after] of [
  ["  if (WebAssembly.Module.imports(module).length) throw Error('Unexpected Wasm import')\n  const wasm = named((await WebAssembly.instantiate(module)).exports)\n", () => '  const wasm = named(await instantiate(module))\n'],
  ['  wasm.seed_math(seed[0], seed[1], seed[2], seed[3])\n', line => line + '  const saved = prefs(wasm), logged = log(wasm)\n'],
  // The lines before a crash also reach the console.
  ['  } else app = wasm.start(width, height, time)\n', () => '  } else try { app = wasm.start(width, height, time) } finally { logged() }\n'],
  // While the game captures frame timings, the processor time of the frame is the time of the engine frame call:
  // a page has no clock inside a frame. A game that does not capture reads no clock here.
  ['      const count = wasm.frame(app, time, output, capacity)\n', () => '      let count\n      if (wasm.frame_capturing()) {\n        const started = performance.now()\n        try { count = wasm.frame(app, time, output, capacity) } finally { logged() }\n        wasm.frame_cpu(performance.now() - started)\n      } else {\n        try { count = wasm.frame(app, time, output, capacity) } finally { logged() }\n      }\n      saved()\n'],
  ['      wasm.dispose(app)\n', line => line + '      saved()\n      logged()\n'],
]) {
  if (text.split(line).length !== 2) throw Error('The web host changed: ' + line.trim())
  text = text.replace(line, () => after(line))
}
writeFileSync(file, "import { instantiate } from './threads.js'\nimport { log } from './log.js'\nimport { prefs } from './prefs.js'\n" + text)
