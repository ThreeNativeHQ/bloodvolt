// node test/math/generate.mjs writes the C# cases. Run it after a change of spec.mjs, then
// tools/oracle/run test/math/unity test/golden/math
import { readdirSync, rmSync, writeFileSync } from 'node:fs'
import { csharp } from './gen.mjs'

const dir = new URL('unity/', import.meta.url).pathname
for (const f of readdirSync(dir)) if (f.startsWith('Cases_')) rmSync(dir + f)
for (const [name, text] of csharp()) writeFileSync(dir + name, text)
