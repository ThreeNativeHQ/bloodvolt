// The speed table: each case of PRD-018 has three quiet runs of the Unity release player, at most 5% apart.
import { execFileSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
execFileSync(join(root, 'tools/speed-gate'), ['check'], { stdio: 'inherit' })
