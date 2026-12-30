// node tools/web/hook.mjs <dist/app.js>   Connects PlayerPrefs to the ThreeBlood web host. It stops the build when the
// host no longer has one of these lines.
import { readFileSync, writeFileSync } from 'node:fs'

const file = process.argv[2]
let text = readFileSync(file, 'utf8')
for (const [line, added] of [
  ['  wasm.seed_math(seed[0], seed[1], seed[2], seed[3])\n', '  const saved = prefs(wasm)\n'],
  ['      const count = wasm.frame(app, time, output, capacity)\n', '      saved()\n'],
  ['      wasm.dispose(app)\n', '      saved()\n'],
]) {
  if (text.split(line).length !== 2) throw Error('The web host changed: ' + line.trim())
  text = text.replace(line, () => line + added)
}
writeFileSync(file, "import { prefs } from './prefs.js'\n" + text)
