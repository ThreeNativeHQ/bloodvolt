// The speed table. First the round: its factor and its check of the work, with rows that are made up here. Then
// each case of PRD-018 has three quiet runs of the Unity release player, at most 5% apart.
//   node test/speed.mjs round   only the first part, which needs no runs
import { execFileSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
const gate = join(root, 'tools/speed-gate')

execFileSync('python3', ['-B', '-c', `
import contextlib, importlib.machinery, importlib.util, io, sys
loader = importlib.machinery.SourceFileLoader('gate', sys.argv[1])
gate = importlib.util.module_from_spec(importlib.util.spec_from_loader('gate', loader))
loader.exec_module(gate)

# Unity 4 ms, Godot 3 ms, this engine 1 ms, its browser build 2 ms.
def rows(name, player, engine='unity'):
    ms = 2.0 if player == 'web' else {'unity': 4.0, 'godot': 3.0, 'blood': 1.0}[engine]
    time = {'p50': ms, 'p95': ms}
    return [dict(busy=False, fps=1000 / ms, main=time, script=time, frame=time, gpu=None)] * 3

gate.rows = rows
assert gate.factor('transforms1') == (3.0, True, ''), gate.factor('transforms1')
assert gate.factor('transforms1', web=True) == (1.5, True, '')
assert gate.factor('stress')[0] == 3.0
times, passes, why = gate.factor('cubes')
assert not passes and 'GPU' in why, 'a drawn case passed without GPU measurements'
gate.rows = lambda name, player, engine: [
    dict(r, gpu={'p50': 4.0} if engine == 'blood' else r['main']) for r in rows(name, player, engine)]
assert not gate.factor('cubes')[1], 'a GPU regression passed'
out = io.StringIO()
with contextlib.redirect_stdout(out): gate.show('cubes')
assert 'MISSED (GPU p50 4.000 ms, the faster rival 3.000 ms)' in out.getvalue(), out.getvalue()
gate.rows = lambda *args: [dict(r, gpu=r['main']) for r in rows(*args)]
assert gate.factor('cubes') == (3.0, True, '')
assert gate.factor('characters', web=True) == (1.5, True, '')
assert gate.factor('stress') == (3.0, True, '')
assert gate.factor('agents') == (3.0, True, '')
# The particle material of Unity does not blend: alpha 0.25 on black draws the full colour (test/speed/unity). So the
# other two engines must not blend either, and nothing keeps the factor of this case from counting.
from PIL import Image
pixel = Image.open(gate.ROOT + '/test/golden/speed/particle.png').convert('RGB').getpixel((160, 90))
assert all(abs(a - b) <= 2 for a, b in zip(pixel, (255, 128, 0))), ('Unity blends', pixel)
assert 'TRANSPARENCY_ALPHA' not in open(gate.ROOT + '/rivals/godot/cases.gd').read(), 'Godot blends its particles'
assert gate.factor('particles') == (3.0, True, ''), gate.factor('particles')
assert set(gate.CASES) == set(gate.NUMBERS)
# The sample game has no Godot twin: a slower or missing Godot row changes nothing.
assert gate.factor('game') == (4.0, True, '')
assert gate.players('godot', 'game') == () and gate.players('blood', 'game') == ('player',)

# A failed resolve can leave the right viewport in metadata and zero GPU time.
with gate.tempfile.TemporaryDirectory() as folder:
    cpus, gate.CPUS = gate.CPUS, ''
    try:
        gate.process('blood game', ['echo', 'WebGPU validation error, object 0: Validation Error'], folder + '/log')
    except SystemExit as failure:
        assert 'logged WebGPU validation error' in str(failure)
    else:
        sys.exit('a failed render pass counted as a frame')
    gate.CPUS = cpus

nobody = {key: value for key, value in gate.BUILT.items() if key != 'crowd'}
gate.same_work('godot', 'boxes', {'bodies': 1000, 'top': 9.41, 'awake': 1000})
# Unity emits and expires at the limit, and its count can be one short at the moment of the report.
gate.same_work('unity', 'particles', {'particles': 99999})
for engine, name, built in (('blood', 'boxes', {'bodies': 1000, 'top': 9.53, 'awake': 999}),
                            ('unity', 'boxes', {'bodies': 1000, 'top': 9.53}),
                            ('blood', 'particles', {'particles': 99000}), ('blood', 'agents', {'agents': 300, 'moving': 0}),
                            ('godot', 'cubes', {'cubes': 9999}), ('godot', 'stress', {'trees': 4000}), ('blood', 'stress', nobody)):
    try:
        gate.same_work(engine, name, built)
    except SystemExit:
        continue
    sys.exit('other work passed: ' + name)
ran = []
gate.build = lambda engine, todo: None
gate.table = lambda: None
gate.gpu_lock = lambda shared=False: gate.nothing()
gate.one_run = lambda engine, player, run, name, now: ran.append((run, engine, player, name))
assert gate.rounds('transforms1', 3, True, True) == 0
assert ran == [(run, engine, 'server', 'transforms1') for run in (1, 2, 3) for engine in ('unity', 'godot', 'blood')], ran
ran.clear()
assert gate.rounds('agents', 1, True, True) == 0
assert ran == [(1, engine, 'server', 'agents') for engine in gate.ENGINES], ran
ran.clear()
assert gate.rounds('particles', 1, True, True) == 0
assert ran == [(1, engine, 'player', 'particles') for engine in gate.ENGINES], ran
ran.clear()
assert gate.rounds('web:cubes', 1, True, True) == 0
assert ran == [(1, 'unity', 'player', 'cubes'), (1, 'godot', 'player', 'cubes'), (1, 'blood', 'web', 'cubes')], ran
ran.clear()
assert gate.rounds('game', 1, True, True) == 0
assert ran == [(1, 'unity', 'player', 'game'), (1, 'blood', 'player', 'game')], ran
print('speed-gate: the factor, the check of the work and the order of a round are right')
`, gate], { stdio: 'inherit' })

if (process.argv[2] !== 'round') execFileSync(gate, ['check'], { stdio: 'inherit' })
