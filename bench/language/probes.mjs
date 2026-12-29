// Probe the reachable expression. Blood checks only functions called from root.
import { execFileSync, spawnSync } from 'node:child_process'
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { tmpdir } from 'node:os'
import assert from 'node:assert/strict'

const cwd = mkdtempSync(join(tmpdir(), 'ua002-probes-'))
try {
  execFileSync('tools/workspace', [cwd, 'test/language/game'])
  const cases = [
    ["assert v.x == 0.0"],
    ['v + v'], ['-v'], ['v == v'], ['v.x = 1'], ['v.position'], ['v.position().x = 2.0'],
    ['v | v'], ['v == null'], ['v as V'], ['v is V'], ['yield return null'],
    ['use(out v)'], ['use(ref v)'], ['a => a'], ['V.Inner {}'], ['Vector3.new(1,2,3)'],
    ['pick(v)', 'fn pick(v: V) {}\nfn pick(x: f32) {}'],
    ['use(v)', 'struct Base { x: f32 }\nfn use(x: Base) {}'],
    ['v', 'class Script : MonoBehaviour {}'],
  ]
  for (const [expr, extra = ''] of cases) {
    writeFileSync(join(cwd, 'game/main.blood'), `namespace game
@derive(Copy) struct V { x: f32 }
fn V.position(v: V) -> V { v }
${extra}
pub fn RuntimeInitializeOnLoadMethod() {}
pub fn root() { let v = V { x: 0.0 }; ${expr}; }
`)
    const run = spawnSync(resolve('.tools/threeblood/.tools/blood'), ['check', '--db', '.store', 'game.root'], {cwd, encoding:'utf8'})
    const message = (run.stdout + run.stderr).match(/rejected (\w+)/)?.[1]
    console.log(expr, message || run.stdout.trim() || run.stderr.slice(0,100))
    assert.equal(run.status, expr.startsWith("assert ") ? 0 : 1, expr)
    if (run.status) assert.ok(message, expr)
  }
} finally { rmSync(cwd, {recursive:true, force:true}) }
