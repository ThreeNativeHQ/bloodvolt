// Run under the exclusive measurement lock after warming the compiler and lowerer.
import { execFileSync } from 'node:child_process'
import { loadavg } from 'node:os'
import { readdirSync, writeFileSync } from 'node:fs'
import assert from 'node:assert/strict'

const [work, lower] = process.argv.slice(2)
const lines = ['namespace game', 'pub fn root() {}', 'pub fn RuntimeInitializeOnLoadMethod() {}',
  '@export("run")', 'pub fn run(rb: Rigidbody) -> f32 { move498(rb) }', '']
for (let i = 0; i < 499; i++) {
  lines.push(`fn move${i}(rb: Rigidbody) -> f32 {`, '    let v = Vector3.new(1,2,3)',
    '    rb.transform.position += v * 2', '    let p = rb.transform.position',
    i ? `    p.x + p.y + move${i-1}(rb)` : '    p.x + p.y', '}' )
}
assert.equal(lines.length, 3000)
writeFileSync(work + '/game/main.blood', lines.join('\n') + '\n')
const load = loadavg()
const start = performance.now()
const files = ['threeblood','src'].flatMap(dir => readdirSync(work + '/' + dir, {recursive:true})
  .filter(f => f.endsWith('.blood') && !f.endsWith('package.blood')).map(f => dir + '/' + f)).sort()
writeFileSync(work + '/hierarchy.txt', execFileSync(process.execPath, ['tools/lower/hierarchy.mjs']))
execFileSync(lower, ['rewrite', ...files, '--', 'game/main.blood'], {cwd:work,stdio:'inherit'})
const elapsed = performance.now() - start
console.log(`3000 lines in ${elapsed.toFixed(1)} ms, load ${load.join(' ')}`)
assert.ok(elapsed <= 1000)
