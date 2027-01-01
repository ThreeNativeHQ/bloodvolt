// The compiler reads a public function only when a game calls it, so a broken one passes each other test. This reads all.
import {execFileSync, spawnSync} from 'node:child_process'
import {mkdtempSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'

const work = mkdtempSync(join(tmpdir(), 'definitions-'))
try {
    execFileSync('tools/workspace', [work])
    execFileSync(resolve('tools/libraries'), [work], {cwd: work})
    const run = spawnSync(resolve('.tools/threeblood/.tools/blood'), ['check', '--db', join(work, '.store'), '--all-errors', 'src'], {cwd: work, encoding: 'utf8'})
    if (run.status !== 0) { console.error(run.stdout + run.stderr); process.exitCode = 1 } else console.log('ok: each function of the engine compiles')
} finally { rmSync(work, {recursive: true, force: true}) }
