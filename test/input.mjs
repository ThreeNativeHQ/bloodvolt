// PRD-012. node test/input.mjs
//   AC-2: the recorded key, mouse and touch scripts give in the app the values that Unity wrote (test/golden/input).
//   AC-3: a browser and the Linux host write the same input log for the same events.
// The Linux part opens a window on a virtual display, under tools/gpu-lock -s. Add node or browser to run one part.
import {execFileSync} from 'node:child_process'
import {closeSync, cpSync, mkdirSync, mkdtempSync, openSync, readFileSync, rmSync, writeFileSync} from 'node:fs'
import {createServer} from 'node:http'
import {hostname, cpus, homedir, tmpdir, totalmem} from 'node:os'
import {join} from 'node:path'
import assert from 'node:assert/strict'
import {drive} from './input/drive.js'
import {host} from './input/host.mjs'

const root = new URL('..', import.meta.url).pathname
process.chdir(root)
const {input} = await import(join(root, '.tools/threeblood/host/web/input.js'))
const golden = JSON.parse(readFileSync('test/golden/input/player.json'))
const touches = JSON.parse(readFileSync('test/golden/input/values.json'))
const script = JSON.parse(readFileSync('test/input/script.json'))
const work = mkdtempSync(join(tmpdir(), 'ua012-'))
const parts = process.argv.slice(2)
const want = part => !parts.length || parts.includes(part)

// The X names of the script: the DOM code and key of each, and the number of each button.
const NAMED = {Left: 'ArrowLeft', Right: 'ArrowRight', Up: 'ArrowUp', Down: 'ArrowDown', Control_L: 'ControlLeft', Control_R: 'ControlRight', Shift_L: 'ShiftLeft', Shift_R: 'ShiftRight', Alt_L: 'AltLeft', Alt_R: 'AltRight', Super_L: 'MetaLeft', space: 'Space', Return: 'Enter', KP_Enter: 'NumpadEnter', Escape: 'Escape', Tab: 'Tab', BackSpace: 'Backspace', Delete: 'Delete', Insert: 'Insert', Home: 'Home', End: 'End', Prior: 'PageUp', Next: 'PageDown', F1: 'F1', F12: 'F12', F10: 'F10', minus: 'Minus', comma: 'Comma', 1: 'Digit1', 2: 'Digit2'}
const code = sym => NAMED[sym] ?? 'Key' + sym.toUpperCase()
const key = sym => sym.length === 1 ? sym : {space: ' ', Return: 'Enter', KP_Enter: 'Enter', minus: '-', comma: ',', BackSpace: 'Backspace', Prior: 'PageUp', Next: 'PageDown'}[sym] ?? code(sym).replace(/(Control|Shift|Alt|Meta)(Left|Right)/, '$1')
const BUTTON = {1: 0, 2: 1, 3: 2, 8: 3, 9: 4}
const WHEEL = {4: [0, -100], 5: [0, 100], 6: [-100, 0], 7: [100, 0]}

// A canvas and its window for the host's input.js, which then writes the same records as in a browser.
function fake(app, width, height) {
  const window = new EventTarget()
  const canvas = Object.assign(new EventTarget(), {clientWidth: width, clientHeight: height, ownerDocument: {defaultView: window},
    getBoundingClientRect: () => ({left: 0, top: 0, width, height}), setPointerCapture() {}})
  input(canvas, app.push)
  const send = (target, type, fields) => target.dispatchEvent(Object.assign(new Event(type), fields))
  const held = new Set(), buttons = new Set()
  let at = [0, 0]
  const modifiers = () => ({ctrlKey: held.has('Control_L') || held.has('Control_R'), shiftKey: held.has('Shift_L') || held.has('Shift_R'),
    altKey: held.has('Alt_L') || held.has('Alt_R'), metaKey: held.has('Super_L')})
  const pointer = (target, type, button, id = 1, kind = 'mouse', [clientX, clientY] = at) =>
    send(target, type, {pointerId: id, pointerType: kind, button, clientX, clientY, ...modifiers()})
  return {
    pointer, canvas, window,
    // As the hosts: after a pointer call, the mode that the window has goes back as record 26.
    calls() {
      for (const [code, mode] of app.commands()) {
        if (code !== 90) continue
        canvas.ownerDocument.pointerLockElement = mode === 2 ? canvas : null
        app.push(26, [mode === 2 ? 2 : 0])
      }
    },
    event([kind, a, b]) {
      if (kind === 'key') {
        const down = b === 1
        down ? held.add(a) : held.delete(a)
        send(window, down ? 'keydown' : 'keyup', {code: code(a), key: key(a), repeat: false, ...modifiers()})
      } else if (kind === 'rel' && canvas.ownerDocument.pointerLockElement) {
        // A locked pointer keeps its position, and input.js sends the movement.
        send(window, 'pointermove', {pointerId: 1, pointerType: 'mouse', button: -1, clientX: at[0], clientY: at[1], movementX: a, movementY: b, ...modifiers()})
      } else if (kind === 'move' || kind === 'rel') {
        at = kind === 'rel' ? [at[0] + a, at[1] + b] : [a, b]
        pointer(window, 'pointermove', -1)
      } else if (kind === 'button') {
        const button = BUTTON[a]
        // As a browser: the first button is a down, the last one an up, and the others are moves that name them.
        if (b === 1) { pointer(buttons.size ? window : canvas, buttons.size ? 'pointermove' : 'pointerdown', button); buttons.add(button) }
        else { buttons.delete(button); pointer(window, buttons.size ? 'pointermove' : 'pointerup', button) }
      } else if (kind === 'wheel') {
        const [deltaX, deltaY] = WHEEL[a]
        send(canvas, 'wheel', {deltaMode: 0, deltaX, deltaY, clientX: at[0], clientY: at[1], ...modifiers()})
      }
    },
  }
}

// A row of the recorder by name, so that a difference says what differs.
const AXES = ['Horizontal', 'Vertical', 'Fire1', 'Jump', 'Mouse X', 'Mouse Y', 'Mouse ScrollWheel', 'Submit', 'Cancel', 'Nope']
const BUTTONS = ['Fire1', 'Fire2', 'Fire3', 'Jump', 'Submit', 'Cancel', 'Nope']
const SOME = ['w', 'left shift', 'space', 'mouse 0', 'return']
function named(row) {
  let i = 0
  const take = n => row.slice(i, i += n).map(v => Math.round(v * 1e4) / 1e4)
  const list = () => take(take(1)[0])
  const out = {GetKey: list(), GetKeyDown: list(), GetKeyUp: list()}
  for (const name of AXES) out['GetAxis/Raw ' + name] = take(2)
  for (const name of BUTTONS) out['GetButton/Down/Up ' + name] = take(3)
  for (let b = 0; b < 7; b++) out['GetMouseButton/Down/Up ' + b] = take(3)
  Object.assign(out, {mousePosition: take(2), mousePositionDelta: take(2), mouseScrollDelta: take(2), 'anyKey/Down': take(2), 'Cursor.lockState': take(1)})
  for (const name of SOME) out['GetKey/Down/Up "' + name + '"'] = take(3)
  out.inputString = list()
  return out
}

// The answers of SystemInfo that differ from the card of the golden, each with its reason in api/unity/checked/012.txt.
const ours = JSON.parse(readFileSync('test/input/systeminfo.json'))

// The host sends the size of the canvas once, at the start. A game with files in assets/Resources starts later, when they
// have arrived. It must know that size and the keys that are still down, and no press of that time is a new one.
async function loading(bytes) {
  const app = await drive(bytes, script.width, script.height)
  const page = fake(app, script.width / 2, script.height / 2)
  let time = 0
  const frame = () => { app.frame(time += 1000 / 60); page.calls() }
  frame()
  for (const event of [['move', 100, 50], ['key', 'w', 1], ['key', 'space', 1], ['button', 1, 1]]) page.event(event)
  frame()
  for (const event of [['key', 'w', 0], ['button', 1, 0]]) page.event(event)
  for (let i = 0; i < 3; i++) frame()
  // The one file fails, which also ends the wait.
  app.push(35, [1, 4, 0x656e6f67])
  frame()
  const first = named(app.rows()[0])
  assert.deepEqual(first.mousePosition, [200, script.height - 1 - 100], 'the size of the canvas')
  assert.deepEqual([first.GetKey, first.GetKeyDown, first.GetKeyUp, first.inputString], [[32], [], [], []])
  console.log('input during the load of the files reaches the game')
}

// As tools/web/build, but the entry also exports what the recorder needs.
function wasm(app, site) {
  execFileSync('tools/workspace', [site, app])
  const entry = join(site, 'tools/entry/package.blood')
  writeFileSync(entry, readFileSync(entry, 'utf8').replace('"dispose"', '"dispose", "op", "rows", "events", "values", "marks"'))
  const forwards = ['rows', 'events', 'values', 'marks'].map(name => `\n@export("${name}") pub fn test_${name}() -> u64 { game.${name}() }`)
  forwards.push('\n@export("op") pub fn test_op(kind: i32, value: f32) { provide { std.Unsafe } { game.op(kind, value) } }\n')
  writeFileSync(entry.replace('package', 'entry'), readFileSync(entry.replace('package', 'entry'), 'utf8') + forwards.join(''))
  execFileSync('tools/lower/build', [site, 'game', 'web.root', '--release', '--emit', 'cdylib', '--target', 'wasm32-unknown-unknown', '-o', 'app.wasm'], {stdio: 'inherit'})
}

async function replay(bytes, fixture) {
  // AC-2, keys and mouse: the state of a frame is read, then its events go out, as Probe.cs does.
  const app = await drive(bytes, script.width, script.height)
  const page = fake(app, script.width, script.height)
  let time = 0
  const frame = () => { app.frame(time += 1000 / 60); page.calls() }
  for (let i = 0; i < 10; i++) frame()
  for (let f = 0; f < golden.frames.length; f++) {
    frame()
    const events = script.events[f] ?? []
    for (let i = 0; i < events.length; i++) {
      const [kind, a, b] = events[i]
      if (fixture && (kind === 'key' || kind === 'button')) {
        const keyCode = kind === 'key' ? golden.keys[a][0][0] : 323 + ({1:0, 2:2, 3:1, 8:3, 9:4})[a]
        const next = events[i + 1]
        const tap = b && next?.[0] === kind && next[1] === a && !next[2]
        app.wasm.op(tap ? 22 : b ? 20 : 21, keyCode)
        if (tap) i++
        continue
      }
      if (kind === 'reset') app.wasm.op(0, 0)
      else if (kind === 'scale') app.wasm.op(1, a)
      else if (kind === 'lock') app.wasm.op(2, a)
      else page.event([kind, a, b])
    }
  }
  const rows = app.rows().slice(-golden.frames.length)
  golden.frames.forEach((unity, f) => {
    const got = named(rows[f]), expected = named(unity)
    // Before the first event of the script the pointer of the player is outside its window.
    if (f < 2) got.mousePosition = expected.mousePosition
    // KeyCode events carry no typed text.
    if (fixture) { delete got.inputString; delete expected.inputString }
    assert.deepEqual(got, expected, 'frame ' + f)
  })
  console.log(fixture ? 'AC-3 InputTestFixture' : 'AC-2 keys and mouse', golden.frames.length, 'frames equal Unity')
}

async function node(bytes) {
  await replay(bytes, false)
  await replay(bytes, true)
  let time = 0

  // AC-2, touches: the events of a frame go out, then its state is read, as Touch.cs does.
  const other = await drive(bytes, script.width, script.height)
  const screen = fake(other, script.width, script.height)
  other.frame(0)
  other.wasm.op(3, 0)
  const TOUCH = {0: ['pointerdown', 0], 1: ['pointermove', -1], 3: ['pointerup', 0], 4: ['pointercancel', 0]}
  touches.rows.forEach((unity, f) => {
    for (const [at, finger, phase, x, y] of touches.events) {
      if (at !== f) continue
      const [type, button] = TOUCH[phase]
      screen.pointer(type === 'pointerdown' ? screen.canvas : screen.window, type, button, finger + 5, 'touch', [x, script.height - 1 - y])
    }
    other.frame((f + 1) * 1000 / 60)
    const got = other.rows().at(-1)
    // The Editor gives a mouse position of 2^30 when the last finger was canceled. The engine keeps the finger's.
    const expected = unity.map((v, i) => v === 1073741824 ? got[i] : v)
    assert.deepEqual(got, expected, 'touch frame ' + f)
  })
  console.log('AC-2 touches', touches.rows.length, 'frames equal Unity')

  // Application: the log callback and the order of quitting.
  const quit = await drive(bytes, script.width, script.height)
  const next = () => quit.frame(time += 1000 / 60)
  next()
  quit.wasm.op(4, 0)
  quit.wasm.op(5, 0)
  next()
  next()
  quit.wasm.op(5, 0)
  next()
  assert.deepEqual(quit.text('marks').trim().split('\n'), golden.events, 'quit order')
  const stopped = quit.rows().length
  next()
  assert.equal(quit.rows().length, stopped, 'no script runs after quitting')
  console.log('Application events equal Unity')

  // The value types, and the message of each wrong call.
  const types = await drive(bytes, script.width, script.height)
  types.frame(0)
  types.wasm.op(8, 0)
  const made = JSON.parse(types.text('values'))
  const plain = v => typeof v === 'boolean' ? v : typeof v === 'string' && v !== '' && !isNaN(v) ? Number(v) : v
  // SystemInfo: the engine answers for itself. Each answer that differs from the card of the golden is named in `ours`.
  const info = lines => Object.fromEntries(lines.map(line => line.split('=')))
  const mine = info(made.SystemInfo), unity = info(touches.SystemInfo)
  delete made.SystemInfo
  assert.deepEqual(Object.keys(mine), Object.keys(unity))
  assert.deepEqual(Object.fromEntries(Object.keys(mine).filter(k => mine[k] !== unity[k]).map(k => [k, Number(mine[k])])), ours)
  console.log('SystemInfo equals Unity in', Object.keys(mine).length - Object.keys(ours).length, 'answers and differs in', Object.keys(ours).length)
  for (const name of Object.keys(made)) {
    const unity = touches[name].map(plain)
    assert.deepEqual(made[name].map(v => typeof v === 'number' ? Math.fround(v) : v), unity.map(v => typeof v === 'number' ? Math.fround(v) : v), name)
  }
  assert.equal(Object.keys(made).length, 6)
  for (const [which, message] of touches.errors.entries()) {
    const app = await drive(bytes, script.width, script.height)
    app.frame(0)
    assert.throws(() => app.wasm.op(9, which), WebAssembly.RuntimeError)
    assert.equal(app.text('marks'), which === 4 ? golden.values['Input.GetAccelerationEvent'] : message, 'wrong call ' + which)
  }
  console.log('value types and', touches.errors.length, 'error messages equal Unity')
  await host(() => drive(bytes, script.width, script.height), fake, script.width, script.height)
  const refused = await drive(bytes, script.width, script.height)
  refused.frame(0)
  assert.throws(() => refused.wasm.op(9, 6), WebAssembly.RuntimeError, 'Texture2D takes a format that SystemInfo refuses')

  // Each enum: the engine has every name of Unity with its number.
  // DefaultFormat is a distinct type of the textures, so that a call can tell it from a number.
  const source = readFileSync('src/input/enums.blood', 'utf8') + readFileSync('src/textures/enums.blood', 'utf8')
  const enums = Object.keys(touches).filter(name => name.startsWith('enum '))
  for (const name of enums) {
    const type = name.slice(5)
    const mine = Object.fromEntries([...source.matchAll(new RegExp(`^pub const ${type}\\.(\\w+):(?:i32= ?|${type}=${type} \\{ value:)(-?\\d+)`, 'gm'))].map(m => [m[1], Number(m[2])]))
    const unity = Object.fromEntries(touches[name].map(pair => pair.split('=')).map(([key, value]) => [key, Number(value)]))
    assert.ok(Object.keys(mine).length, type)
    for (const [key, value] of Object.entries(mine)) assert.equal(value, unity[key], `${type}.${key}`)
  }
  console.log('enums', enums.length, 'equal Unity')

  // GetKey(name) takes the names that Unity takes, and each key gives the KeyCodes and names that it gives there.
  const keys = await drive(bytes, script.width, script.height)
  const board = fake(keys, script.width, script.height)
  keys.frame(0)
  keys.wasm.op(7, 0)
  const names = Object.keys(golden.valid)
  const codes = keys.text('values').trim().split(' ').map(Number)
  assert.deepEqual(Object.fromEntries(names.map((name, i) => [name, codes[i] >= 0])), golden.valid, 'valid key names')
  let now = 0
  for (const [label, [expected, spelled]] of Object.entries(golden.keys)) {
    const locked = label.startsWith('numlock ')
    const sym = locked ? label.slice(8) : label
    const [physical, logical] = domKey(sym, locked)
    const send = type => board.window.dispatchEvent(Object.assign(new Event(type), {code: physical, key: logical, repeat: false}))
    send('keydown')
    keys.frame(now += 1000 / 60)
    const held = named(keys.rows().at(-1)).GetKey
    assert.deepEqual(held, expected, 'KeyCodes of ' + label)
    assert.deepEqual(names.filter((_, i) => codes[i] > 0 && held.includes(codes[i])).sort(), [...spelled].sort(), 'names of ' + label)
    send('keyup')
    keys.frame(now += 1000 / 60)
  }
  console.log('key names', names.length, 'and keys', Object.keys(golden.keys).length, 'equal Unity')
}

// The DOM code and key that a browser gives for an X key of Probe.cs.
function domKey(sym, numlock) {
  const pad = /^KP_(\d)$/.exec(sym)
  if (pad) return ['Numpad' + pad[1], numlock ? pad[1] : ['Insert', 'End', 'ArrowDown', 'PageDown', 'ArrowLeft', 'Clear', 'ArrowRight', 'Home', 'ArrowUp', 'PageUp'][pad[1]]]
  if (sym === 'KP_Decimal') return ['NumpadDecimal', numlock ? '.' : 'Delete']
  const table = {KP_Add: ['NumpadAdd', '+'], KP_Subtract: ['NumpadSubtract', '-'], KP_Multiply: ['NumpadMultiply', '*'], KP_Divide: ['NumpadDivide', '/'], KP_Equal: ['NumpadEqual', '='],
    Menu: ['ContextMenu', 'ContextMenu'], Num_Lock: ['NumLock', 'NumLock'], Caps_Lock: ['CapsLock', 'CapsLock'], Scroll_Lock: ['ScrollLock', 'ScrollLock'], Print: ['PrintScreen', 'PrintScreen'], Pause: ['Pause', 'Pause'],
    equal: ['Equal', '='], bracketleft: ['BracketLeft', '['], bracketright: ['BracketRight', ']'], backslash: ['Backslash', '\\'], semicolon: ['Semicolon', ';'], apostrophe: ['Quote', "'"],
    grave: ['Backquote', '`'], period: ['Period', '.'], slash: ['Slash', '/'], Super_R: ['MetaRight', 'Meta']}
  if (table[sym]) return table[sym]
  if (/^F\d+$/.test(sym)) return [sym, sym]
  if (/^\d$/.test(sym)) return ['Digit' + sym, sym]
  return [code(sym), key(sym)]
}

// The events of AC-3: the script without its calls into the engine, one event at a time.
function hostEvents() {
  return [['move', 100, 100], ...Object.values(script.events).flat().filter(([kind, a]) =>
    ['key', 'move', 'wheel'].includes(kind) || kind === 'button' && a <= 3), ['key', 'F9', 0]].filter(([kind, a]) => a !== 'F9')
}

// What each event wrote. A loaded PC can take the parts of one event, such as the two notches of an xdotool wheel click,
// in one frame or in two. So each event is one group: the transitions in the order of each key, the sum of the scroll,
// the typed characters and the last position. The groups keep the order of the events.
function byEvent(lines, steps) {
  return [...steps.slice(1), lines.length].map((end, i) => {
    const group = {keys: [], scroll: [0, 0], chars: [], at: ''}
    for (const [, kind, x, y, char, key] of lines.slice(steps[i], end).join(' ').matchAll(/(scroll|at) (-?\d+) (-?\d+)|char (\d+)|([+-]\d+)/g)) {
      if (kind === 'at') group.at = x + ' ' + y
      else if (kind) group.scroll = [group.scroll[0] + +x, group.scroll[1] + +y]
      else if (char) group.chars.push(+char)
      else group.keys.push(key)
    }
    group.keys.sort((a, b) => Math.abs(a) - Math.abs(b))
    return group
  })
}
// An event that two frames take is the same event. Two events in the other order are not.
assert.deepEqual(byEvent(['IN +97 scroll 0 -1', 'IN -97 scroll 0 -1 char 97'], [0]), byEvent(['IN +97 -97 scroll 0 -2 char 97'], [0]))
assert.notDeepEqual(byEvent(['IN +97', 'IN -97'], [0, 1]), byEvent(['IN -97', 'IN +97'], [0, 1]))

// The host calls in a real window of the Linux host, on a virtual display without a window manager, as Unity was
// recorded. The gamepad is a virtual one on /dev/uinput.
function linuxHost(dir) {
  const unity = JSON.parse(readFileSync('test/golden/input/host.json'))
  const tap = key => [['key', key, 1], ['key', key, 0]]
  const pads = JSON.parse(readFileSync('test/input/player/pad.json'))
  const padStates = ['rest', 'x 0.5', 'x 0', 'y up', 'y 0', 'a']
  let uinput = true
  try { closeSync(openSync('/dev/uinput', 'w')) } catch { uinput = false }
  const events = [['move', 100, 100], ...tap('F11'), ['rel', 30, 10], ...tap('F11'), ...tap('Home'), ['until', 'WINDOW', 1]]
  const names = Object.keys(unity.screens)
  for (const [i, name] of names.slice(1).entries()) {
    events.push(...tap('F' + (i + 2)), ...tap('Home'), ['until', 'WINDOW', i + 2])
    if (name.startsWith('MoveMainWindowTo')) events.push(['geometry'])
  }
  if (uinput) {
    events.push(['pad'])
    for (const [i, name] of padStates.entries())
      events.push(['pad', pads.find(step => step[0] === name).slice(1).join(' ')], ...tap('End'), ['until', 'PAD', i + 1], ['pad', name === 'a' ? '1 304 0' : ''])
    events.push(['pad', 'quit'], ...tap('End'), ['until', 'PAD', padStates.length + 1])
  }
  const list = join(work, 'host.json')
  writeFileSync(list, JSON.stringify(events))
  const out = execFileSync('tools/gpu-lock', ['-s', 'node', 'test/input/native.mjs', dir, list], {maxBuffer: 1 << 24, stdio: ['ignore', 'pipe', 'inherit'], timeout: 600000})
  const lines = JSON.parse(out.toString().trim().split('\n').at(-1)).host
  const of = kind => lines.filter(line => line.startsWith(kind + ' ')).map(line => line.slice(kind.length + 1))
  // A locked mouse moves the axes while the pointer stands still: a quarter of the pixels, times 0.1, as Unity.
  const look = of('LOOK').map(line => line.split(' ').map(Number)).reduce(([x, y], [a, b]) => [x + a, y + b], [0, 0])
  assert.deepEqual(look.map(v => Math.round(v * 1e4) / 1e4), [0.75, -0.25], 'mouse look: ' + of('LOOK'))
  console.log('Linux mouse look equals Unity')
  const windows = of('WINDOW').map(JSON.parse)
  assert.equal(windows.length, names.length, 'window states')
  for (const [i, name] of names.entries()) {
    const unityState = unity.screens[name], mine = windows[i]
    // Unity keeps the asked size in a full screen and scales it up. The engine draws at the size of the window.
    // The window at the start has the size that each player was started with. Without a window manager the window of the
    // host keeps its size in a full screen; test/screen.mjs of ThreeBlood checks that size under one.
    const size = name === 'start' || unityState.fullScreen ? mine.size : unityState.size
    assert.deepEqual([mine.size, mine.fullScreen, mine.fullScreenMode], [size, unityState.fullScreen, unityState.fullScreenMode], name)
    assert.deepEqual(mine.currentResolution.slice(0, 2), unityState.currentResolution.slice(0, 2), name + ': monitor')
    assert.deepEqual(mine.system, unityState.system, name + ': system size')
  }
  // X has the window where the call put it. Without a window manager the host does not always report a move, so
  // Screen.mainWindowPosition is compared in test/input/host.mjs.
  assert.deepEqual(of('GEOMETRY'), [unity.screens['MoveMainWindowTo 30 40'].mainWindowPosition.join(' ')], 'MoveMainWindowTo')
  console.log('Linux window calls equal Unity in', names.length, 'states')
  if (!uinput) return console.log('SKIP the Linux gamepad: no write access to /dev/uinput')
  const rows = of('PAD').map(JSON.parse)
  for (const [i, name] of padStates.entries()) {
    const unityRow = unity.pad.find(row => row.step === name), mine = rows[i]
    for (const axis of ['Horizontal', 'Vertical'])
      assert.ok(Math.abs(mine[axis][0] - unityRow[axis][0]) < 1e-4, `${name} ${axis} ${mine[axis]} ${unityRow[axis]}`)
    assert.deepEqual([mine.names, mine.buttons, mine.keys], [unityRow.names, unityRow.buttons, unityRow.keys], name)
  }
  assert.deepEqual(rows.at(-1).names, unity.pad.at(-1).names, 'removed')
  console.log('Linux gamepad equals Unity in', padStates.length, 'states')
}

async function browser(site) {
  const {chromium} = await import('playwright')
  const server = createServer((request, response) => {
    const file = request.url.slice(1) || 'page.html'
    try {
      const body = readFileSync(join(site, file.replace(/[^\w.-]/g, '')))
      response.setHeader('content-type', file.endsWith('.html') ? 'text/html' : file.endsWith('.wasm') ? 'application/wasm' : 'text/javascript')
      response.end(body)
    } catch { response.statusCode = 404; response.end() }
  })
  await new Promise(done => server.listen(0, '127.0.0.1', done))
  const chrome = await chromium.launch()
  try {
    const page = await chrome.newPage({viewport: {width: 1280, height: 720}})
    page.on('pageerror', error => { throw error })
    await page.goto(`http://127.0.0.1:${server.address().port}/`)
    await page.waitForFunction(() => window.ready)
    const frames = () => page.evaluate(() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done))))
    const name = {1: 'left', 2: 'middle', 3: 'right'}
    // The number of log lines before the first event and after each one.
    const lines = async () => (await page.evaluate(() => window.log())).split('\n').filter(Boolean)
    const steps = [(await lines()).length]
    for (const [kind, a, b] of hostEvents()) {
      if (kind === 'move') await page.mouse.move(a, b)
      else if (kind === 'key') await page.keyboard[b ? 'down' : 'up'](code(a))
      else if (kind === 'button') await page.mouse[b ? 'down' : 'up']({button: name[a]})
      else await page.mouse.wheel(...WHEEL[a])
      await frames()
      steps.push((await lines()).length)
    }
    const log = await lines()
    // Tab stays with the game: the key is still held when the next key arrives.
    await page.reload()
    await page.waitForFunction(() => window.ready)
    await page.keyboard.down('Tab')
    await frames()
    await page.keyboard.down('a')
    await frames()
    const held = await page.evaluate(() => window.log())
    assert.ok(/\+9(?!\d)/.test(held) && /\+97(?!\d)/.test(held) && !/-9(?!\d)/.test(held), 'Tab left the page: ' + held)
    await page.keyboard.up('a')
    await page.keyboard.up('Tab')
    console.log('Tab stays with the game in the browser')
    // Mouse look on a new page: after a key the browser locks the pointer, and the axes move with it.
    await page.reload()
    await page.waitForFunction(() => window.ready)
    await page.mouse.move(640, 360)
    await frames()
    await page.keyboard.press('F11')
    await page.waitForFunction(() => document.pointerLockElement)
    await frames()
    await page.mouse.move(670, 370)
    await frames()
    const look = (await page.evaluate(() => window.marks())).split('\n').filter(line => line.startsWith('LOOK '))
      .map(line => line.split(' ').slice(1).map(Number)).reduce(([x, y], [a, b]) => [x + a, y + b], [0, 0])
    assert.deepEqual(look.map(v => Math.round(v * 1e4) / 1e4), [0.75, -0.25], 'browser mouse look: ' + look)
    console.log('browser mouse look equals Unity')
    return {log, steps}
  } finally {
    await chrome.close()
    server.close()
  }
}

// The static members of Application, SystemInfo, Screen and Input, on the Linux host.
function compareValues(got) {
  const unity = {...golden.values}
  delete unity['Input.GetAccelerationEvent']
  // The test app has its own name and folder.
  assert.equal(got['Application.productName'], 'game')
  // The golden holds the home folder of the machine that recorded it.
  const home = homedir()
  assert.equal(got['Application.persistentDataPath'], unity['Application.persistentDataPath'].replace(/^.*\/\.config\//, home + '/.config/').replace(/probe$/, 'game'))
  assert.equal(got['Application.temporaryCachePath'], unity['Application.temporaryCachePath'].replace(/probe$/, 'game'))
  assert.equal(got['Application.streamingAssetsPath'], got['Application.dataPath'] + '/StreamingAssets')
  assert.ok(got['Application.dataPath'].startsWith(work))
  for (const name of ['productName', 'persistentDataPath', 'temporaryCachePath', 'streamingAssetsPath', 'dataPath']) delete unity['Application.' + name]
  // The window of the host is 1280 x 720.
  for (const name of ['Screen.width', 'Screen.height']) delete unity[name]
  unity['Screen.safeArea'] = [0, 0, 1280, 720]
  unity.Display = unity.Display.map((v, i) => i === 2 ? 1280 : i === 3 ? 720 : v)
  assert.equal(got['Screen.width'], 1280)
  assert.equal(got['Screen.height'], 720)
  // The Unity player gave BelowNormal in some records and Normal in others. The write and read back stays in "after".
  assert.equal(got['Application.backgroundLoadingPriority'], 1)
  delete unity['Application.backgroundLoadingPriority']
  // Values of this machine: Unity wrote them on the one that recorded the golden. Elsewhere, compare with Node.
  const machine = readFileSync('/etc/machine-id', 'utf8').trim()
  if (unity['SystemInfo.deviceUniqueIdentifier'] !== machine) {
    Object.assign(unity, {'SystemInfo.deviceUniqueIdentifier': machine, 'SystemInfo.deviceName': hostname(), 'SystemInfo.processorCount': cpus().length,
      'SystemInfo.processorType': cpus()[0].model, 'SystemInfo.processorModel': cpus()[0].model, 'SystemInfo.systemMemorySize': Math.floor(totalmem() / 2 ** 20),
      'SystemInfo.operatingSystem': got['SystemInfo.operatingSystem'], 'SystemInfo.processorManufacturer': got['SystemInfo.processorManufacturer'],
      'Application.systemLanguage': got['Application.systemLanguage']})
  }
  const rest = Object.fromEntries(Object.keys(unity).map(name => [name, got[name]]))
  assert.deepEqual(rest, unity)
  console.log('static values equal Unity', Object.keys(unity).length)
}

try {
  const app = join(work, 'app')
  cpSync('test/input/app', app, {recursive: true})
  // The copy is outside the repository, so the build needs the files of the project.
  execFileSync(join(root, 'tools/cli/engine'), ['init'], {cwd: app, stdio: ['ignore', 'ignore', 'inherit']})
  // The Linux run quits on F10 and prints the values at its start. The other runs call these through the entry.
  const linux = join(work, 'linux')
  cpSync(app, linux, {recursive: true})
  const main = join(linux, 'main.blood')
  writeFileSync(main, readFileSync(main, 'utf8')
    .replace('pub fn RuntimeInitializeOnLoadMethod() {\n', 'pub fn RuntimeInitializeOnLoadMethod() {\n    Debug.Log("VALUES ${valuesJson()}")\n')
    .replace('fn Recorder.Update(mut this:Recorder) {\n', 'fn Recorder.Update(mut this:Recorder) {\n    Debug.Log("FRAME")\n    if Input.GetKeyDown(KeyCode.F10) { Debug.Log("MEMORY \${SystemInfo.graphicsMemorySize} \${SystemInfo.graphicsDeviceName}"); Application.Quit(3) }\n')
    .replace('Recorder.asked>1 }', 'true }'))
  const site = join(work, 'site')
  // The names of the golden go into the app.
  const list = Object.keys(golden.valid).map(name => `chars([${[...Buffer.from(name)].map(b => b + 'u8').join(',')}])`)
  const source = join(app, 'main.blood')
  writeFileSync(source, readFileSync(source, 'utf8').replace('fn nameList() -> Vec<str> { [] }', `fn nameList() -> Vec<str> { [${list.join(',')}] }`))
  if (want('node') || want('browser')) {
    wasm(app, site)
    for (const file of ['test/input/page.html', 'test/input/drive.js', '.tools/threeblood/host/web/input.js', '.tools/threeblood/host/web/gpu/screen.js', 'tools/web/keys.js']) cpSync(file, join(site, file.split('/').at(-1)))
  }
  if (want('node')) await node(readFileSync(join(site, 'app.wasm')))
  if (want('loading')) {
    const late = join(work, 'late'), place = join(work, 'late-site')
    cpSync(app, late, {recursive: true})
    mkdirSync(join(late, 'assets/Resources'), {recursive: true})
    writeFileSync(join(late, 'assets/Resources/late.txt'), 'late')
    wasm(late, place)
    await loading(readFileSync(join(place, 'app.wasm')))
  }
  if (want('browser') || want('linux')) {
    const dir = join(work, 'native'), list = join(work, 'events.json')
    writeFileSync(list, JSON.stringify(hostEvents()))
    execFileSync('tools/native/build', [linux, dir], {stdio: 'inherit'})
    const out = execFileSync('tools/gpu-lock', ['-s', 'node', 'test/input/native.mjs', dir, list], {maxBuffer: 1 << 24, stdio: ['ignore', 'pipe', 'inherit'], timeout: 600000})
    const native = JSON.parse(out.toString().trim().split('\n').at(-1))
    assert.equal(native.code, 3, 'Application.Quit ends the Linux app with its exit code')
    assert.deepEqual(native.quit, golden.events.slice(-3))
    compareValues(JSON.parse(native.values))
    // The device local heaps of the card: Unity wrote the number of the card of the golden.
    const [memory, ...card] = native.memory.split(' ')
    const unity = JSON.parse(readFileSync('test/golden/input/host.json')).adapter
    if (card.join(' ') === unity.graphicsDeviceName) assert.equal(Number(memory), unity.graphicsMemorySize)
    else assert.ok(Number(memory) > 0, 'graphics memory ' + memory)
    console.log('graphics memory', memory, 'MB on', card.join(' '))
    if (want('linux')) linuxHost(dir)
    if (want('browser')) {
      const web = await browser(site)
      assert.ok(web.log.length > 60, 'a short browser log: ' + web.log)
      // The lines before the first event differ: a page learns where the pointer is with that event.
      // Row i is the lines of event i of hostEvents(); the last row is the lines after the last event.
      const events = hostEvents(), linux = byEvent(native.log, native.steps), page = byEvent(web.log, web.steps)
      assert.equal(linux.length, page.length, 'AC-3')
      linux.forEach((row, i) => assert.deepEqual(row, page[i], 'AC-3, event ' + i + ' ' + JSON.stringify(events[i])))
      console.log('AC-3 browser and Linux wrote the same for each of', web.steps.length - 1, 'events')
    }
  }
  console.log('PASS')
} finally {
  rmSync(work, {recursive: true, force: true})
}
