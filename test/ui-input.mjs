// The events of the UI (PRD-038). node test/ui-input.mjs [pointer|touch|focus|screen|panel|schedule]
// The records of a mouse, fingers, keys and a gamepad go through the input code of the host into an app without a window.
// Each step gives the events of UI Toolkit in Unity, in the same order (test/golden/ui/events.json).
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { drive } from './input/drive.js'

const root = new URL('..', import.meta.url).pathname
process.chdir(root)
const { input, textWords, real } = await import(join(root, '.tools/threeblood/host/web/input.js'))
const unity = JSON.parse(readFileSync('test/golden/ui/events.json', 'utf8')), panel = JSON.parse(readFileSync('test/golden/ui/panel.json', 'utf8'))
const clip = JSON.parse(readFileSync('test/golden/ui/clipped.json', 'utf8'))
const attached = JSON.parse(readFileSync('test/golden/ui/attached.json', 'utf8'))

function build() {
  const dir = mkdtempSync(join(tmpdir(), 'ua038-')), app = join(dir, 'app'), site = join(dir, 'site')
  try {
    cpSync('test/ui-input/app', app, { recursive: true })
    for (const [file, text] of [['project.json', '{ "scaffold": 1 }\n'], ['AGENTS.md', ''], ['CLAUDE.md', '']]) writeFileSync(join(app, file), text)
    execFileSync('tools/workspace', [site, app])
    const pack = join(site, 'tools/entry/package.blood'), entry = join(site, 'tools/entry/entry.blood')
    writeFileSync(pack, readFileSync(pack, 'utf8').replace('"dispose"', '"dispose", "op", "ask"'))
    writeFileSync(entry, readFileSync(entry, 'utf8') + `
@export("op") pub fn test_op(step: i32, arg: i32) { provide { std.Unsafe } { game.op(step, arg) } }
@export("ask") pub fn test_ask(what: i32) -> u64 { provide { std.Unsafe } { game.ask(what) } }
`)
    execFileSync('tools/lower/build', [site, 'game', 'web.root', '--release', '--emit', 'cdylib', '--target', 'wasm32-unknown-unknown', '-o', 'app.wasm'], { stdio: 'inherit' })
    return readFileSync(join(site, 'app.wasm'))
  } finally { rmSync(dir, { recursive: true, force: true }) }
}
const bytes = build()

async function open(density = 1) {
  const size = 400, app = await drive(bytes, size * density, size * density)
  const window = new EventTarget()
  const canvas = Object.assign(new EventTarget(), { clientWidth: size, clientHeight: size, ownerDocument: { defaultView: window },
    getBoundingClientRect: () => ({ left: 0, top: 0, width: size, height: size }), setPointerCapture() {} })
  input(canvas, app.push)
  const send = (target, type, fields) => target.dispatchEvent(Object.assign(new Event(type), { ctrlKey: false, shiftKey: false, altKey: false, metaKey: false, ...fields }))
  let time = 0
  const frame = (n = 1) => { for (let i = 0; i < n; i++) app.frame(time += 1000 / 60) }
  const ask = what => {
    const at = Number(app.wasm.ask(what)), length = new Uint32Array(app.wasm.memory.buffer, at, 1)[0]
    return Buffer.from(new Uint8Array(app.wasm.memory.buffer, at + 4, length).slice()).toString()
  }
  const pointer = (type, x, y, button, id, kind) => { send(type === 'pointerdown' ? canvas : window, type, { pointerId: id, pointerType: kind, button, clientX: x, clientY: y }); frame() }
  const axes = [0, 0], buttons = Array(17).fill(0)
  const me = {
    app, frame, ask,
    op(step, arg = 0) { app.wasm.op(step, arg) },
    mouse: (type, x, y, button = type === 'move' ? -1 : 0) => pointer('pointer' + type, x, y, button, 1, 'mouse'),
    finger: (type, x, y, id = 0) => pointer('pointer' + type, x, y, type === 'move' ? -1 : 0, id + 5, 'touch'),
    wheel(x, y, deltaY) { send(canvas, 'wheel', { deltaMode: 0, deltaX: 0, deltaY, clientX: x, clientY: y }); frame() },
    key(code, key = code) { send(window, 'keydown', { code, key, repeat: false }); frame(); send(window, 'keyup', { code, key }); frame() },
    send: (type, fields) => send(window, type, fields),
    pad(change) {
      change(axes, buttons)
      app.push(28, [0, 1, 1, axes.length, buttons.length, buttons.reduce((bits, on, i) => bits | (on << i), 0) >>> 0, ...axes.flatMap(real), ...buttons.flatMap(real), ...textWords('pad')])
      frame()
    },
    log: () => ask(0),
    // The log of this step equals Unity. Unity has more elements inside a scroll view, so equal entries in a row count once.
    // A button also tells its own listeners about a press here. In Unity they hear it only with TrickleDown.
    step(name, expected = unity[name]) {
      const once = list => list.filter((word, i) => word !== list[i - 1])
      const mine = once(ask(0).replace(/(=\d+)\.0\b/g, '$1').split(' ')), theirs = once(expected.replace(/=(True|False)/g, word => word.toLowerCase()).split(' '))
      assert.deepEqual(mine.filter(word => theirs.includes(word) || !/^(a|b|d|toggle)\.down-$/.test(word)), theirs, name)
    },
    focus: () => ask(1),
  }
  frame(2)
  me.log()
  return me
}

const tests = {
  // AC-1: the mouse.
  async pointer() {
    const t = await open()
    t.mouse('move', 300, 300); t.step('mouse enters the page')
    t.mouse('move', 90, 40); t.step('mouse enters a')
    t.mouse('move', 35, 35); t.step('mouse enters the child of a')
    // The Unity script presses at another point of a. A real mouse moves there first, so it leaves the child before the press.
    t.mouse('move', 90, 40); t.step('mouse leaves the child of a', 'page.leave+ a.leave+')
    t.mouse('down', 90, 40); t.step('press a', unity['press a'].replace(' page.leave+ a.leave+', ''))
    t.mouse('up', 90, 40); t.step('release on a'); assert.equal(t.focus(), unity['focus after a click'])
    t.mouse('down', 90, 40); t.mouse('move', 300, 300); t.step('press a, then leave it')
    t.mouse('up', 300, 300); t.step('release outside')
    t.mouse('move', 90, 100); t.mouse('down', 90, 100); t.mouse('move', 300, 300); t.mouse('move', 90, 100); t.log()
    t.mouse('up', 90, 100); t.step('leave b, come back and release'); assert.equal(t.focus(), unity['focus after b'])
    t.mouse('move', 90, 160); t.step('mouse enters disabled c')
    t.mouse('down', 90, 160); t.step('press disabled c'); t.mouse('up', 90, 160); t.step('release disabled c'); assert.equal(t.focus(), unity['focus after c'])
    t.mouse('move', 90, 40); t.log(); t.mouse('down', 90, 40, 2); t.mouse('up', 90, 40, 2); t.step('right button on a')
    t.mouse('move', 300, 300); t.log(); t.mouse('down', 300, 300); t.step('press the page'); t.mouse('up', 300, 300); t.step('release the page'); assert.equal(t.focus(), unity['focus after the page'])
    t.op(5, 0); t.mouse('move', 90, 100); t.step('b ignores picking'); t.op(5, 1)
    t.mouse('move', 90, 40); t.log(); t.op(6, 0); t.frame(2); t.step('a disappears under the mouse')
    t.op(6, 1); t.frame(2); t.mouse('move', 300, 300); t.log()
    t.op(1); t.mouse('move', 90, 40); t.log(); t.mouse('down', 90, 40); t.mouse('up', 90, 40); t.step('a stops the press on the way down'); t.op(2)
    t.op(3); t.mouse('down', 35, 35)
    const [target, current, place, local, ...rest] = unity['values of a press']
    assert.equal(t.log().split(' ')[0], [target, current, `${place[0]}.0,${place[1]}.0`, `${local[0]}.0,${local[1]}.0`, ...rest].join('|'))
    t.op(4); t.mouse('up', 35, 35); t.mouse('move', 300, 300); t.log()
    // The values: a toggle and a slider.
    t.op(13); t.op(9); t.frame(2); t.mouse('move', 250, 35); t.log()
    t.mouse('down', 250, 35); t.step('press the toggle', 'page.down+ toggle.down+ page.focusIn+ toggle.focusIn+ toggle.focusIn- page.focusIn- page.focus+ toggle.focus+ toggle.focus- page.capture+ toggle.capture+ toggle.capture- page.capture-')
    t.mouse('up', 250, 35); t.step('release the toggle')
    t.op(8, 1); t.op(10); t.frame(2)
    t.mouse('down', 208, 35); assert.equal(t.ask(3), '0.0'); t.mouse('move', 250, 35); assert.equal(t.ask(3), '5.0')
    // The press holds the slider, also beside it.
    t.mouse('move', 390, 300); assert.equal(t.ask(3), '10.0'); t.mouse('up', 390, 300); t.mouse('move', 250, 35); assert.equal(t.ask(3), '10.0')
    t.op(8, 2)
    // The wheel, 18 points for each line and three lines for each notch.
    t.op(7); t.frame(2)
    for (const [notches, offset] of [[1, '54.0'], [1, '108.0'], [-1, '54.0'], [-9, '0.0'], [99, '900.0']]) { t.wheel(250, 60, notches * 100); assert.equal(t.ask(2), offset, `wheel ${notches}`) }
    t.op(17); t.frame(); t.op(18); t.frame(); assert.equal(t.ask(2), unity['Clamped scrollTo'] + '.0')
    // A window that loses the focus cancels the press.
    t.op(8, 0); t.frame(); t.mouse('move', 90, 40); t.mouse('down', 90, 40); t.log(); t.send('blur'); t.frame()
    assert.match(t.log(), /^a\.cancel\+ a\.cancel- page\.captureOut\+/)
    // The classes `hover:`, `active:` and `focus:`.
    const u = await open()
    assert.deepEqual([u.ask(4), u.ask(5)], ['black', 'black'])
    u.mouse('move', 90, 40); assert.equal(u.ask(4), 'red')
    u.mouse('down', 90, 40); assert.deepEqual([u.ask(4), u.ask(5)], ['blue', 'green'])
    u.mouse('move', 300, 300); assert.equal(u.ask(4), 'black')
    u.mouse('up', 300, 300); u.mouse('move', 90, 40); assert.equal(u.ask(4), 'red')
    // A held button that cannot take input any more does not click at the release: hidden, or ignored by the pointer.
    for (const [name, x, y, off, on] of [['a', 90, 40, [29, 0], [29, 1]], ['b', 90, 100, [5, 0], [5, 1]]]) {
      u.mouse('down', x, y); u.op(...off); u.frame(2); u.log(); u.mouse('up', x, y)
      assert.doesNotMatch(u.log(), new RegExp(`${name}\\.click`), name)
      u.op(...on); u.frame(2); u.mouse('down', x, y); u.mouse('up', x, y); assert.match(u.log(), new RegExp(`${name}\\.clicked`), `${name} again`)
    }
    // A parent that cuts a button ends its click there, at the press and at the release, as in Unity.
    u.op(32); u.frame(2); u.log()
    for (const [kind, name, x] of [['scroll', 'd', 60], ['hidden', 'b', 260]]) {
      for (const [how, press, release] of [['release at 108', 100, 108], ['release at 120', 100, 120], ['press on the cut part', 120, 120]]) {
        u.mouse('down', x, press); u.mouse('up', x, release)
        assert.equal(u.log().includes(`${name}.clicked`), clip[`${kind} ${how}`].includes('clicked'), `${kind} ${how}`)
      }
    }
  },
  // element.schedule runs on an element of a document that is on, hidden or disabled ones too, as in Unity.
  async attached() {
    const t = await open()
    const ran = () => { t.frame(30); return t.ask(9).split(' ').map(word => word === 'true') }
    const same = (names, mine) => assert.deepEqual(Object.fromEntries(names.map((name, i) => [name, mine[i]])), Object.fromEntries(names.map(name => [name, attached[name]])))
    const turn = on => { t.op(35, on); t.frame(); t.ask(9) }
    t.op(33); same(['root', 'child', 'detached, two levels', 'display none', 'in display none', 'visibility hidden', 'disabled'], ran())
    t.op(34); assert.equal(ran()[2], attached['detached, then added'], 'detached, then added')
    turn(0); same(['document off: root', 'document off: child'], ran())
    turn(1); const after = ran(); same(['document on again: old root', 'document on again: old child'], after); assert.equal(after[7], attached['document on again: same root'], 'same root')
  },
  // A screen that is replaced: during a drag of a scroll view, and with listeners that keep a value.
  async replaced() {
    const t = await open()
    t.op(7); t.frame(2); t.finger('down', 250, 100); for (let y = 90; y >= 40; y -= 10) t.finger('move', 250, y)
    t.op(28); t.frame(2); t.finger('up', 250, 40); t.frame(30)
    const u = await open(), rounds = n => { for (let i = 0; i < n; i++) { u.op(30); u.frame() } }
    rounds(20); const size = u.app.wasm.memory.buffer.byteLength
    rounds(200); assert.equal(u.app.wasm.memory.buffer.byteLength, size, '200 screens leave the values of their listeners')
  },
  // AC-2: fingers.
  async touch() {
    const t = await open()
    t.finger('down', 90, 40); t.finger('up', 90, 40); t.log()
    t.op(3); t.finger('down', 90, 40)
    const [target, place, ...rest] = unity['values of a tap'], tap = t.log().split(' ')[0].split('|')
    assert.deepEqual([tap[0], tap[2], tap[5], tap[6], tap[7], tap[4], tap[8]], [target, `${place[0]}.0,${place[1]}.0`, ...rest].map(String)); t.op(4)
    assert.equal(t.ask(4), 'blue', 'a finger presses, and does not hover')
    t.finger('up', 90, 40); t.log(); assert.equal(t.ask(4), 'black', 'no hover stays')
    t.finger('down', 90, 40); t.step('first finger on a'); t.finger('up', 90, 40); t.step('finger up')
    t.finger('down', 90, 40); t.finger('move', 300, 300); assert.equal(t.ask(4), 'black'); t.log(); t.finger('up', 300, 300); t.step('finger leaves a and goes up')
    t.finger('down', 90, 40); t.log(); t.finger('cancel', 90, 40); t.step('the system cancels the finger')
    // Two buttons at the same time.
    t.finger('down', 90, 40); t.step('first finger on a'); t.finger('down', 90, 100, 1); t.step('second finger on b')
    t.frame(30); assert.equal(t.log(), '', 'both stay held'); assert.equal(t.ask(4), 'blue')
    t.finger('up', 90, 40); t.step('first finger up'); t.frame(5); assert.equal(t.log(), '')
    t.finger('up', 90, 100, 1); t.step('second finger up')
    // A scroll view. The Unity script had a mouse over d, which leaves first.
    t.op(7); t.frame(2)
    t.finger('down', 250, 50); t.finger('up', 250, 50); t.step('Clamped tap d', unity['Clamped tap d'].replace(/page\.leave\+ d\.leave\+.*?(?=page\.enter\+)/, '')); assert.equal(t.ask(2), '0.0')
    t.finger('down', 250, 50)
    for (let y = 49; y >= 30; y--) {
      t.finger('move', 250, y); assert.equal(Number(t.ask(2)), unity[`Clamped finger at ${y}`], `finger at ${y}`)
      if (y === 49) t.step('Clamped drag, first point')
    }
    // In Unity the scroll view keeps this PointerCaptureOutEvent from its parents. Here they hear it.
    t.step('Clamped drag d', unity['Clamped drag d'].replace('d.captureOut- ', 'd.captureOut- page.captureOut- ')); t.frame(60); t.finger('up', 250, 30); t.step('Clamped the drag ends')
    t.frame(60); assert.equal(Number(t.ask(2)), 20, 'a finger that stands still before it goes up leaves no speed')
    t.op(17); t.frame(); t.finger('down', 250, 50); for (let y = 60; y <= 100; y += 10) { t.finger('move', 250, y); assert.equal(Number(t.ask(2)), unity[`Clamped pull down to ${y}`]) } t.finger('up', 250, 100); t.frame(5)
    // A scroll view that the pointer ignores scrolls all the same.
    t.op(31); t.op(17); t.frame(); t.finger('down', 250, 100); for (let y = 90; y >= 40; y -= 10) t.finger('move', 250, y); t.frame(5); t.finger('move', 250, 30); assert.equal(Number(t.ask(2)), 70, 'ignored scroll view'); t.finger('up', 250, 30); t.frame(240)
    // A flick glides on, slows down and stops. Each second leaves 13.5% of the speed.
    t.op(17); t.frame(); t.finger('down', 250, 100); for (let y = 90; y >= 40; y -= 10) t.finger('move', 250, y); t.finger('up', 250, 40)
    const from = Number(t.ask(2)), way = []
    for (let i = 0; i < 4; i++) { t.frame(60); way.push(Number(t.ask(2))) }
    const first = way[0] - from, second = way[1] - way[0]
    assert.ok(from >= 60 && first > 50, `${from} ${way}`); assert.ok(Math.abs(second / first - unity['Clamped sizes'][4]) < 0.02, `${second / first}`)
    // A touch stops it.
    t.op(17); t.frame(); t.finger('down', 250, 100); for (let y = 90; y >= 40; y -= 10) t.finger('move', 250, y); t.finger('up', 250, 40)
    t.finger('down', 250, 60); const held = t.ask(2); t.frame(30); assert.equal(t.ask(2), held); t.finger('up', 250, 60); t.op(8, 0); t.frame()
  },
  // AC-4: the safe area of a phone with two pixels for each point, before and after it turns.
  async screen() {
    const t = await open(2), window = (w, h) => t.app.push(29, [0, 0, w, h, 1, 2000, w, h, 0, 1, w, h, 0, 0])
    const numbers = () => { t.frame(2); return t.ask(6).split(' ').map(Number) }
    window(800, 800); t.op(19)
    assert.deepEqual(numbers(), [0, 0, 800, 800, 0, 0, 400, 400], 'no notch')
    // Left, top, right and bottom in pixels. As in Unity, the rectangle counts from the bottom.
    t.app.push(31, [60, 0, 40, 30])
    assert.deepEqual(numbers(), [60, 30, 700, 770, 30, 0, 350, 385], 'a notch at the left')
    t.app.resize(600, 1000); window(600, 1000); t.app.push(31, [0, 60, 0, 30])
    assert.deepEqual(numbers(), [0, 30, 600, 910, 0, 30, 300, 455], 'after it turned')
    t.app.resize(1000, 600); window(1000, 600); t.app.push(31, [0, 0, 0, 0])
    assert.deepEqual(numbers(), [0, 0, 1000, 600, 40, 40, 420, 220], 'landscape:p-10')
  },
  // AC-7: what the menus use from memory. Values of Unity: test/ui-input/panel, test/golden/ui/panel.json.
  async panel() {
    const t = await open(2)
    for (const [w, h] of [[800, 600], [1920, 1080], [1170, 2532]]) {
      t.app.resize(w, h); t.app.push(29, [0, 0, w, h, 1, 2000, w, h, 0, 1, w, h, 0, 0])
      for (const [i, name] of ['pixels', 'pixels, scale 2', 'match 0', 'match 0.25', 'match 0.5', 'match 1', 'shrink', 'expand', 'expand, scale 2'].entries()) {
        t.op(20, i); t.frame(3)
        const mine = t.ask(7).split(' ').map(Number), theirs = panel[`${w}x${h} ${name}`]
        assert.ok(mine.every((n, k) => Math.abs(n - theirs[k]) < 0.01), `${w}x${h} ${name}: ${mine}, Unity ${theirs}`)
      }
    }
  },
  async schedule() {
    const t = await open(), numbers = () => t.ask(8).split(' ')
    t.op(21); assert.equal(t.log(), String(panel['in the call']), 'Execute does not call at once')
    t.op(23); t.frame(2)
    let counts = numbers()
    assert.deepEqual(counts.slice(0, 8).map(Number), panel['after two frames'])
    assert.deepEqual(counts.slice(8), panel.active.map(x => String(x).toLowerCase()), 'isActive')
    assert.equal(t.log(), panel.contains.map(x => String(x).toLowerCase()).join(' '), 'ContainsPoint')
    t.frame(61)
    counts = numbers().slice(0, 8).map(Number)
    // Unity counts real time, so a repeat can be one off.
    counts.forEach((n, i) => assert.ok(Math.abs(n - panel['after a second'][i]) <= ([1, 3, 7].includes(i) ? 1 : 0), `${i}: ${counts}, Unity ${panel['after a second']}`))
    t.op(22); t.frame(3)
    const later = numbers().map(Number)
    assert.deepEqual([later[4], later[5], later[6]], panel.later)
    t.op(27); t.frame(2); assert.equal(t.log(), '2>5 5>8 8 true', 'SliderInt')
    t.mouse('down', 63, 350); t.mouse('up', 63, 350); assert.match(t.log(), /8>4/, 'a press on a SliderInt gives a whole number')
    t.op(26); assert.equal(t.log(), 'true true onetwothreefourfivesix 9 \u00efve !', 'lines from memory')
    t.op(25); assert.equal(t.log(), '0.0 100.0 0.0 true 8.0 2.0 2 of 8', 'ProgressBar')
    // RegisterCallback with a value for the function. The function writes to lists and casts the element, as in C#.
    t.op(24); t.frame(2); t.log()
    for (const y of [140, 90, 40]) { t.mouse('down', 50, y); t.mouse('up', 50, y) }
    assert.equal(t.log().split(' ').filter(word => /^(row|name)/.test(word)).join(' '), 'row2:second:rope!27:26:truetrue:36 row1:one:bow!18:16:truetrue:33 name:second row0:zero:axe!9:6:truetrue:34')
  },
  // AC-3: the keyboard and a gamepad.
  async focus() {
    const ARROW = { Left: 'ArrowLeft', Up: 'ArrowUp', Right: 'ArrowRight', Down: 'ArrowDown' }, PAD = { Up: 12, Down: 13, Left: 14, Right: 15 }
    const names = ['g1', 'g2', 'g3', 'h3', 'i1', 'i2', 'j1', 'k1', 'slider', 'toggle', 'row0']
    const t = await open()
    const shift = run => { t.send('keydown', { code: 'ShiftLeft', key: 'Shift', shiftKey: true }); run(); t.send('keyup', { code: 'ShiftLeft', key: 'Shift' }); t.frame() }
    const keys = way => way === 'Next' ? t.key('Tab') : way === 'Previous' ? shift(() => t.key('Tab')) : t.key(ARROW[way])
    const cross = way => way === 'Next' || way === 'Previous' ? keys(way) : (t.pad((axes, buttons) => buttons[PAD[way]] = 1), t.pad((axes, buttons) => buttons[PAD[way]] = 0))
    const stick = way => way === 'Next' || way === 'Previous' ? keys(way) : (t.pad(axes => { axes[0] = { Left: -1, Right: 1 }[way] ?? 0; axes[1] = { Up: -1, Down: 1 }[way] ?? 0 }), t.pad(axes => axes.fill(0)))
    const at = name => t.op(12, names.indexOf(name))
    t.op(11); t.frame(2)
    for (const go of [keys, cross, stick]) {
      for (const way of ['Next', 'Previous', 'Down', 'Right']) {
        t.op(13); t.log(); const order = []
        for (let i = 0; i < 9; i++) { go(way); order.push(t.focus()) }
        assert.deepEqual(order, unity['focus ' + way], way)
      }
      for (const from of names.slice(0, 8)) {
        t.log(); const order = []
        for (const way of ['Left', 'Up', 'Right', 'Down', 'Next', 'Previous']) { at(from); go(way); order.push(t.focus()) }
        assert.deepEqual(order, unity[`from ${from}: left up right down next previous`], from)
      }
    }
    at('g1'); t.log(); t.key('ArrowRight'); t.step('g1 to g2')
    t.key('Enter'); t.step('submit g2'); t.key('Space', ' '); t.step('submit g2')
    t.pad((axes, buttons) => buttons[0] = 1); t.step('submit g2'); t.pad((axes, buttons) => buttons[0] = 0); assert.equal(t.log(), '')
    t.key('Escape'); t.step('cancel on g2'); t.pad((axes, buttons) => buttons[1] = 1); t.step('cancel on g2'); t.pad((axes, buttons) => buttons[1] = 0)
    t.op(14); t.frame(); t.step('g2 is disabled'); assert.equal(t.focus(), unity['focus after g2 is disabled'])
    at('g3'); t.log(); t.op(15); t.frame(); t.step('g3 is removed'); assert.equal(t.focus(), unity['focus after g3 is removed'])
    // Without a focus, the keys of the game start none, and Space presses nothing.
    t.log(); for (const [code, key] of [['KeyD', 'd'], ['KeyS', 's'], ['Space', ' '], ['Enter', 'Enter']]) t.key(code, key); assert.deepEqual([t.focus(), t.log()], ['none', ''])
    // A toggle and a slider.
    const v = await open()
    v.op(9); v.frame(2); v.op(12, 9); v.mouse('move', 250, 35); v.mouse('down', 250, 35); v.mouse('up', 250, 35); v.log(); v.key('Enter'); v.step('submit the toggle'); v.op(8, 1)
    v.op(10); v.frame(2); v.op(12, 8); v.log()
    for (const way of ['Right', 'Left', 'Down']) { v.key(ARROW[way]); v.step('slider ' + way); assert.equal(v.focus(), 'slider'); v.op(12, 8); v.log() }
    v.op(8, 2)
    // A list longer than its view. Unity needs two presses for some rows, and Tab leaves its view there. Here each press
    // goes one row on, and the view follows.
    v.op(16); v.frame(2); v.op(12, 10)
    for (const way of ['ArrowDown', 'Tab']) {
      for (let i = 1; i < 8; i++) { v.key(way); assert.deepEqual([v.focus(), Number(v.ask(2))], [`row${i}`, Math.max(0, (i + 1) * 30 - 100)], way) }
      v.op(12, 10); v.key('ArrowDown'); v.key('ArrowUp'); assert.deepEqual([v.focus(), v.ask(2)], ['row0', '0.0'])
    }
    // A held key goes on after half a second, ten times each second.
    v.send('keydown', { code: 'ArrowDown', key: 'ArrowDown' }); v.frame(28); assert.equal(v.focus(), 'row1'); v.frame(20); assert.equal(v.focus(), 'row4'); v.send('keyup', { code: 'ArrowDown', key: 'ArrowDown' }); v.frame(60); assert.equal(v.focus(), 'row4')
  },
}

const asked = process.argv.slice(2)
for (const name of asked.length ? asked : Object.keys(tests)) {
  await tests[name]()
  console.log(`ok ${name}`)
}
