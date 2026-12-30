// Run under the card gate with the native player-game built by tools/speed-gate.
import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'

const player = resolve(process.argv[2])
const dir = mkdtempSync(join(tmpdir(), 'game-start-'))
try {
  for (let i = 0; i < 20; i++) {
    const out = join(dir, i + '.csv')
    const run = spawnSync(join(player, 'threeblood-host'), [join(player, 'app.so')], {
      encoding: 'utf8', timeout: 15000,
      env: { ...process.env, WAYLAND_DISPLAY: '', STRESS_MODE: 'measure', STRESS_UNCAPPED: '1',
        STRESS_SETTLE: '1', STRESS_PROFILE: '1', STRESS_OUT: out }
    })
    assert.equal(run.status, 0, 'start ' + i + ' ' + (run.error || run.signal || run.stderr))
    assert.doesNotMatch(run.stderr, /validation error/i)
    assert.equal(JSON.parse(readFileSync(join(dir, i + '.meta.json'))).viewport, '1920x1080')
    const rows = readFileSync(out, 'utf8').trim().split('\n').slice(1)
    assert.ok(rows.length && rows.every(row => Number(row.split(',')[2]) > 0), 'missing GPU time')
  }
} finally {
  rmSync(dir, { recursive: true })
}
