// PRD-040. One native build, a fresh process for each capture.
import assert from 'node:assert/strict'
import {execFileSync, spawnSync} from 'node:child_process'
import {mkdtempSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)
const work = mkdtempSync(join(tmpdir(), 'ua040-'))
function play() {
  const env = {...process.env, STRESS_MODE:'capture', STRESS_FREEZE:'0', STRESS_STEP:'16.667',
    STRESS_FRAMES:'60', STRESS_SEED:'40', STRESS_OUT:join(work,'frame.png')}
  const {status, stdout, stderr, error} = spawnSync(join(work,'threeblood-host'), {env, encoding:'utf8'})
  if (error) throw error
  const log = stdout + stderr
  assert.equal(status, 0, log)
  return log
}
try {
  execFileSync('tools/native/build', ['test/testing/app', work], {stdio:'inherit'})
  const runs = Array.from({length:10}, () => {
    const log = play()
    const positions = log.match(/positions(?: \d+){9}/g)
    assert.equal(positions?.length, 1, log)
    assert.match(positions[0], / 1092616192 0 0$/) // Player moved ten units.
    return positions[0]
  })
  assert.equal(new Set(runs).size, 1, runs.join('\n'))
  console.log('10 identical captures', runs[0])
} finally {
  rmSync(work, {recursive:true, force:true})
}
