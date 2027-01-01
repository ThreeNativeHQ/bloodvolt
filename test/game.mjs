// node test/game.mjs [twin|browser|linux|unity]   The sample game. `twin` compares each script with its C# twin.
// `browser` and `linux` play it: a win, a restart, a stunned enemy and a loss. No argument runs these three.
// `unity` runs the C# twin in the Unity Editor (it needs Unity and Blender). GAME_SHOTS=<folder> keeps pictures.
// ORACLE_VIA=<command> runs the Editor through a queue of the computer.
import assert from 'node:assert/strict'
import {execFileSync, spawn} from 'node:child_process'
import {cpSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'

const root = resolve(import.meta.dirname, '..'), game = join(root, 'examples/game')
const part = process.argv[2]
const shots = process.env.GAME_SHOTS
if (shots) mkdirSync(shots, {recursive: true})
const wait = ms => new Promise(done => setTimeout(done, ms))

// ---- The twin: the same files, classes, fields and methods, and in each method the same names, numbers and texts. ----

// The differences of the languages. docs/language.md explains each one.
const csharp = text => text
  .replace(/\/\/.*$/gm, '')
  .replace(/\bfor \(int (\w+) = (\w+); \1 < (\w+); \1\+\+\)/g, 'for $1 $2 $3')
  .replace(/new List<[^>]*>\(\)/g, '')
  .replace(/new float\[\w+\]/g, '')
  .replace(/data\[i\] =/g, 'data.push')
  .replace(/\$"/g, '"')
const blood = text => text
  .replace(/\/\/.*$/gm, '')
  .replace(/\b(let \w+):\s*Vec<[^>]*>/g, '$1')
  .replace(/Vec\.new\(\)/g, '')
  .replace(/\.new\(/g, '(')
  .replace(/([=(])\s*if ([^{}]+) \{ ([^{}]*) \} else \{ ([^{}]*) \}/g, '$1 $2 $3 $4')
  .replace(/\$\{/g, '{')
const noise = new Set(['this', 'var', 'let', 'new', 'float', 'int', 'f32', 'i32', 'foreach', 'for', 'in', 'return', 'mut', 'public', 'void'])
const tokens = text => (text.replace(/this\./g, '').match(/"[^"]*"|\d+(\.\d+)?(f32|f)?|[A-Za-z_]\w*/g) ?? [])
  .filter(t => !noise.has(t))
  .map(t => /^\d/.test(t) ? String(parseFloat(t)) : t.replace(/this\./g, ''))

// The text between the brace at `from` and its pair.
function block(text, from) {
  let depth = 0
  for (let i = from; i < text.length; i++) {
    if (text[i] === '{') depth++
    else if (text[i] === '}' && --depth === 0) return text.slice(from + 1, i)
  }
  throw Error('unbalanced braces')
}

function csharpShape(source) {
  const text = csharp(source), shape = {fields: {}, methods: []}
  for (const type of text.matchAll(/^public (static )?class (\w+)[^{]*\{/gm)) {
    let body = block(text, type.index + type[0].length - 1)
    for (const m of [...body.matchAll(/^    (?:public |static )*[\w<>\[\]]+ (\w+)\(([^)]*)\) \{/gm)]) {
      const params = m[2].split(',').filter(Boolean).map(p => p.trim().split(' ').at(-1))
      shape.methods.push({name: m[1], params, body: tokens(block(body, m.index + m[0].length - 1))})
    }
    for (const f of body.matchAll(/^    (?:public |static )*[\w<>\[\]]+ (\w+)(?: = ([^;]*))?;/gm))
      shape.fields[f[1]] = tokens(f[2] ?? '').filter(t => !['0', 'false', 'null', 'Vector3'].includes(t))
  }
  return shape
}

function bloodShape(source) {
  const text = blood(source), shape = {fields: {}, methods: []}
  for (const type of text.matchAll(/^pub struct \w+ \{/gm)) {
    const body = block(text, type.index + type[0].length - 1)
    for (const f of body.matchAll(/(?:^|[,{])\s*(\w+): [\w<>]+(?:\s*=\s*(Vector3 \{[^}]*\}|[^,\n}]+))?/g)) {
      if (f[1] === 'component') continue
      const value = (f[2] ?? '').replace(/Vector3 \{ x:([^,]*), y:([^,]*), z:([^}]*)\}/, '$1 $2 $3')
      shape.fields[f[1]] = tokens(value).filter(t => !['0', 'false', 'null', 'Vector3'].includes(t))
    }
  }
  for (const m of text.matchAll(/^(?:pub )?fn (?:\w+\.)?(\w+)\(([^)]*)\)[^{\n]*\{/gm)) {
    if (m[1] === 'root') continue // every Blood app has it, and it is empty
    const params = m[2].split(',').map(p => p.trim().replace(/^mut /, '').split(':')[0]).filter(p => p && p !== 'this')
    shape.methods.push({name: m[1], params, body: tokens(block(text, m.index + m[0].length - 1))})
  }
  return shape
}

function twin() {
  const scripts = readdirSync(game).filter(f => f.endsWith('.blood') && f !== 'package.blood')
  const csName = f => f === 'main.blood' ? 'Game.cs' : f[0].toUpperCase() + f.slice(1).replace('.blood', '.cs')
  assert.deepEqual(readdirSync(join(game, 'unity')).filter(f => f.endsWith('.cs') && f !== 'Editor.cs' && f !== 'Probe.cs').sort(),
    scripts.map(csName).sort(), 'each script has one C# twin')
  let methods = 0
  for (const file of scripts) {
    const ours = bloodShape(readFileSync(join(game, file), 'utf8'))
    const theirs = csharpShape(readFileSync(join(game, 'unity', csName(file)), 'utf8'))
    assert.deepEqual(Object.keys(ours.fields), Object.keys(theirs.fields), file + ': fields')
    assert.deepEqual(ours.fields, theirs.fields, file + ': field values')
    assert.deepEqual(ours.methods.map(m => [m.name, m.params]), theirs.methods.map(m => [m.name, m.params]), file + ': methods')
    for (const [i, m] of ours.methods.entries()) assert.deepEqual(m.body, theirs.methods[i].body, `${file}: ${m.name}`)
    methods += ours.methods.length
  }
  console.log(`twin: ${scripts.length} scripts and ${methods} methods have the structure of the C# twin`)
}

// ---- The play-through ----

// A copy of the game that also logs where the player and the enemies are, so that the test can steer.
function probed(dir) {
  cpSync(game, dir, {recursive: true, filter: from => !from.endsWith('/unity')})
  // The copy is outside the repository, so the build needs the files of the project.
  execFileSync(join(process.env.ENGINE_ROOT || root, 'tools/cli/engine'), ['init'], {cwd: dir, stdio: ['ignore', 'ignore', 'inherit']})
  for (const [file, fn, word] of [['playerController.blood', 'PlayerController.Update', 'at'], ['enemy.blood', 'Enemy.Update', 'foe']]) {
    const text = readFileSync(join(dir, file), 'utf8'), head = new RegExp(`^fn ${fn.replace('.', '\\.')}\\(.*\\{$`, 'm')
    assert.match(text, head)
    writeFileSync(join(dir, file), text.replace(head, line => `${line}\n    Debug.Log("${word} \${transform.position.x} \${transform.position.z}")`))
  }
}

// What the game said: positions, and the events in their order.
function reader() {
  const state = {at: null, foes: [], events: []}
  state.line = line => {
    let m
    if ((m = line.match(/(?:^| )(at|foe) (-?[\d.e+-]+) (-?[\d.e+-]+)$/))) {
      const p = [+m[2], +m[3]]
      if (m[1] === 'at') state.at = p
      else { state.foes.push(p); if (state.foes.length > 3) state.foes.shift() }
    } else if ((m = line.match(/(?:^| )(gem \d|win|lose|restart|stun)$/))) state.events.push(m[1])
  }
  return state
}

const distance = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1])
const keysFor = ([x, z]) => [x > 0.38 && 'd', x < -0.38 && 'a', z > 0.38 && 'w', z < -0.38 && 's'].filter(Boolean)

// Walk to each gem, and go around an enemy that is near.
async function win(player) {
  const route = [[-11, -11], [11, -11], [11, 11], [0, 9], [-11, 11]]
  let steps = 0
  for (const [i, gem] of route.entries()) {
    while (!player.state.events.includes(`gem ${i + 1}`)) {
      assert.ok(++steps < 3000 && !player.state.events.includes('lose'), `gem ${i + 1} not reached: ${JSON.stringify(player.state)}`)
      const at = player.state.at
      let way = [gem[0] - at[0], gem[1] - at[1]]
      const length = Math.hypot(...way) || 1
      way = [way[0] / length, way[1] / length]
      for (const foe of player.state.foes) {
        const d = distance(at, foe)
        if (d >= 4.5) continue
        const away = [(at[0] - foe[0]) / d, (at[1] - foe[1]) / d]
        // Away, and to the side of the enemy that the goal is on.
        const side = away[0] * way[1] - away[1] * way[0] > 0 ? [-away[1], away[0]] : [away[1], -away[0]]
        const push = (4.5 - d) / 4.5
        way = [way[0] + (away[0] * 2 + side[0] * 2.5) * push, way[1] + (away[1] * 2 + side[1] * 2.5) * push]
      }
      const n = Math.hypot(...way) || 1
      await player.hold(keysFor([way[0] / n, way[1] / n]))
      await player.step()
    }
    if (i === 1) await player.shot('play')
  }
  await player.hold([])
  for (let i = 0; i < 10; i++) await player.step()
  assert.ok(player.state.events.includes('win'), 'five gems win')
  await player.shot('win')
}

// Line up under the nearest enemy, throw a ball at it, then stand and wait to be caught.
async function lose(player) {
  for (let steps = 0; !player.state.events.includes('lose'); steps++) {
    assert.ok(steps < 1500, `nobody caught the player: ${JSON.stringify(player.state)}`)
    const at = player.state.at
    const foe = player.state.foes.toSorted((a, b) => distance(at, a) - distance(at, b))[0]
    let keys = []
    if (!player.state.events.includes('stun') && foe && foe[1] > at[1] && distance(at, foe) > 3) {
      const aside = foe[0] - at[0]
      if (Math.abs(aside) > 0.25) keys = [aside > 0 ? 'd' : 'a']
      else if (distance(at, foe) < 6.5) {
        // A short walk north turns the player to the enemy.
        await player.hold(['w'])
        for (let i = 0; i < 4; i++) await player.step()
        await player.hold([' '])
        await player.step()
        await player.hold([])
        for (let i = 0; i < 8; i++) await player.step()
      }
    }
    await player.hold(keys)
    await player.step()
  }
  for (let i = 0; i < 6; i++) await player.step()
  assert.ok(player.state.events.includes('stun'), 'a ball stuns an enemy')
  await player.shot('lose')
}

async function play(player) {
  for (let i = 0; i < 30 && !player.state.at; i++) await player.step()
  assert.ok(player.state.at, 'the game did not start')
  // The first picture of a window can come some frames after the first Update.
  for (let i = 0; i < 10; i++) await player.step()
  await player.shot('start')
  await win(player)
  await player.hold(['r'])
  await player.step()
  await player.hold([])
  for (let i = 0; i < 5; i++) await player.step()
  assert.ok(player.state.events.includes('restart'), 'R starts again')
  assert.ok(distance(player.state.at, [0, -8]) < 0.5, 'the player is back at the start')
  player.state.events.length = 0
  await lose(player)
}

async function browserPlay(dir) {
  const {browser} = await import('./reference/browser.mjs')
  const {hook, ready} = await import('./reference/gpu.mjs')
  execFileSync(join(process.env.ENGINE_ROOT || root, 'tools/web/build'), [join(dir, 'app')], {cwd: dir, stdio: ['ignore', 'ignore', 'inherit']})
  const main = join(dir, 'dist/main.js')
  writeFileSync(main, readFileSync(main, 'utf8').replace(/catch \(error\) \{/g, 'catch (error) { console.error(error.cause?.stack ?? error.stack);'))
  await browser(join(dir, 'dist'), async page => {
    const state = reader(), errors = []
    page.on('console', m => { state.line(m.text()); if (m.type() === 'error') errors.push(m.text()) })
    page.on('pageerror', e => errors.push(e.message))
    await page.setViewportSize({width: 1280, height: 720})
    await ready(page)
    let time = 0, down = []
    await play({
      state,
      async hold(keys) {
        for (const k of down) if (!keys.includes(k)) await page.keyboard.up(k)
        for (const k of keys) if (!down.includes(k)) await page.keyboard.down(k)
        down = keys
      },
      // Three frames of 1/60 second.
      async step() {
        for (let i = 0; i < 3; i++) await page.evaluate(t => window.tick(t), time += 1000 / 60)
        assert.equal(await page.locator('p').textContent(), '', errors.join('\n'))
      },
      async shot(name) { if (shots) await page.locator('canvas').screenshot({path: join(shots, `web-${name}.png`)}) },
    })
    assert.deepEqual(errors, [])
  }, hook)
  console.log('browser: the play-through wins, starts again and loses without an error')
}

async function linuxPlay(dir) {
  execFileSync(join(process.env.ENGINE_ROOT || root, 'tools/native/build'), [join(dir, 'app'), join(dir, 'native')], {cwd: dir, stdio: ['ignore', 'ignore', 'inherit']})
  const server = spawn('Xvfb', ['-displayfd', '3', '-screen', '0', '1280x720x24', '-nolisten', 'tcp'], {stdio: ['ignore', 'ignore', 'ignore', 'pipe']})
  let host
  try {
    const number = await new Promise((done, fail) => {
      server.stdio[3].once('data', data => done(data.toString().trim()))
      server.once('exit', code => fail(Error('Xvfb ended with ' + code)))
    })
    // Never the desktop of the person: xdotool types wherever DISPLAY points.
    if (!/^\d+$/.test(number)) throw Error('No virtual display')
    const env = {...process.env, DISPLAY: ':' + number, LANG: 'C.UTF-8', LC_ALL: 'C.UTF-8'}
    delete env.WAYLAND_DISPLAY
    const xdo = (...args) => execFileSync('xdotool', args.map(String), {env}).toString().trim()
    host = spawn(join(dir, 'native/threeblood-host'), [], {env, cwd: dir, stdio: ['ignore', 'pipe', 'pipe']})
    const state = reader()
    let text = '', rest = ''
    for (const stream of [host.stdout, host.stderr]) stream.on('data', data => {
      text = (text + data).slice(-4000)
      const lines = (rest + data).split('\n')
      rest = lines.pop()
      lines.forEach(state.line)
    })
    for (let i = 0; i < 1200 && !state.at; i++) await wait(50)
    assert.ok(state.at, 'the game did not start: ' + text)
    const window = xdo('search', '--sync', '--name', 'threeblood-host').split('\n')[0]
    xdo('windowfocus', '--sync', window)
    let down = []
    const name = k => k === ' ' ? 'space' : k
    await play({
      state,
      async hold(keys) {
        for (const k of down) if (!keys.includes(k)) xdo('keyup', name(k))
        for (const k of keys) if (!down.includes(k)) xdo('keydown', name(k))
        down = keys
      },
      async step() {
        await wait(50)
        assert.equal(host.exitCode, null, 'the player ended: ' + text)
      },
      async shot(label) { if (shots) execFileSync('import', ['-window', 'root', join(shots, `linux-${label}.png`)], {env}) },
    })
    assert.doesNotMatch(text, /panic|error|trap/i)
  } finally {
    host?.kill()
    server.kill()
  }
  console.log('linux: the play-through wins, starts again and loses without an error')
}

// The C# twin in the Editor, with test/game/Probe.cs as the player.
function unityPlay() {
  const dir = mkdtempSync(join(tmpdir(), 'ue-game-'))
  try {
    cpSync(join(game, 'unity'), join(dir, 'cases'), {recursive: true})
    cpSync(join(root, 'test/game/Probe.cs'), join(dir, 'cases/Probe.cs'))
    mkdirSync(join(dir, 'cases/Resources/models'), {recursive: true})
    execFileSync('blender', ['-b', '--python-exit-code', '1', '--python', join(root, 'test/game/fbx.py'), '--',
      join(game, 'assets/Resources/models/warden.glb'), join(dir, 'cases/Resources/models/warden.fbx')], {stdio: ['ignore', 'ignore', 'inherit']})
    const out = shots ?? join(dir, 'out')
    const run = [join(root, 'tools/oracle/run'), join(dir, 'cases'), out]
    if (process.env.ORACLE_VIA) run.unshift(process.env.ORACLE_VIA)
    execFileSync(run[0], run.slice(1), {stdio: 'inherit'})
    const {game: events} = JSON.parse(readFileSync(join(out, 'values.json'), 'utf8'))
    rmSync(join(out, 'values.json'))
    assert.deepEqual(events, ['gem 1', 'gem 2', 'gem 3', 'gem 4', 'gem 5', 'win', 'restart', 'stun', 'lose'])
    console.log('unity: the C# twin wins, starts again and loses')
  } finally {
    rmSync(dir, {recursive: true, force: true})
  }
}

if (part === 'unity') unityPlay()
if (!part || part === 'twin') twin()
for (const [name, run] of [['browser', browserPlay], ['linux', linuxPlay]]) {
  if (part && part !== name) continue
  // The play-through draws every frame of the game in real time; a software driver needs many minutes for it.
  if (name === 'browser' && process.env.STRESS_CPU_ADAPTER) {
    console.log('skip browser: the play-through draws thousands of frames; with a software driver it takes more than 10 minutes')
    continue
  }
  const dir = mkdtempSync(join(tmpdir(), 'ue-game-'))
  try {
    probed(join(dir, 'app'))
    await run(dir)
  } finally {
    rmSync(dir, {recursive: true, force: true})
  }
}
