// PRD-040. One native build, a fresh process for each capture.
import assert from 'node:assert/strict'
import {execFileSync, spawnSync} from 'node:child_process'
import {mkdtempSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'

process.chdir(new URL('..', import.meta.url).pathname)
const work = mkdtempSync(join(tmpdir(), 'ua040-'))
function play(name, expected = 0) {
  const env = {...process.env, STRESS_MODE:'capture', STRESS_FREEZE:'0', STRESS_STEP:'16.667',
    STRESS_FRAMES:name === 'Timeout' ? '1802' : '60', STRESS_SEED:'40', STRESS_OUT:join(work,'frame.png')}
  if (name) env.ENGINE_TEST = name
  else delete env.ENGINE_TEST
  const {status, stdout, stderr, error} = spawnSync(join(work,'threeblood-host'), {env, encoding:'utf8'})
  if (error) throw error
  const log = stdout + stderr
  assert.equal(status, expected, log)
  if (!name) assert.doesNotMatch(log, /^TEST /m)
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
  if (process.argv[2] !== 'repeat') {
    for (const [name, code, reason] of [
      ['Move', 0, 'passed'], ['Empty', 1, 'no assertion'], ['Wrong', 1, 'failed assertion'],
      ['EarlyError', 1, 'logged error before the test'],
      ['EarlyAssert', 1, 'failed assertion before the test'],
      ['EarlyException', 1, 'logged exception before the test'],
      ['Error', 1, 'logged error'], ['Exception', 1, 'logged exception'],
      ['Unknown', 1, 'unknown test'], ['Timeout', 1, 'timeout after 30 seconds'],
    ]) {
      const log = play(name, code)
      const lines = log.split('\n').filter(line => line.startsWith('TEST '))
      assert.equal(lines.length, 1, log)
      assert.ok(lines[0].startsWith(`TEST ${name} ${reason} frame `), log)
      if (name === 'Timeout') assert.match(lines[0], / frame 1801$/)
      console.log(lines[0])
    }
    assert.match(play('Null', 101), /NullReferenceException:/)
    console.log('NullReferenceException, exit 101')
  }
} finally {
  rmSync(work, {recursive:true, force:true})
}
