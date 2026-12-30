// The node part of the members that need a host call. The golden is test/golden/input/host.json, which the second pass
// of test/input/player/Probe.cs writes on a virtual display, with a virtual gamepad (test/input/player/pad.py).
// The wasm runs without a GPU: the test reads the window calls of each frame and answers with the records of a host.
import {readFileSync} from 'node:fs'
import assert from 'node:assert/strict'

import {screen} from '../../.tools/threeblood/host/web/gpu/screen.js'

const quality = JSON.parse(readFileSync('test/golden/render/quality/values.json'))
const unity = JSON.parse(readFileSync('test/golden/input/host.json'))
const steps = JSON.parse(readFileSync('test/input/player/pad.json'))

export async function host(start, fake, width, height) {
  const {real, textWords} = await import(new URL('../../.tools/threeblood/host/web/input.js', import.meta.url))
  let time = 0
  const open = async () => {
    const app = await start()
    const frame = () => { app.frame(time += 1000 / 60); return app.commands() }
    return {app, frame, value: op => { app.wasm.op(op, 0); return JSON.parse(app.text('values')) }}
  }
  await adapter(await open(), textWords)
  await windows(await open(), textWords)
  await cursor(await open())
  await focus(await open(), fake, width, height)
  await pads(await open(), textWords, real)
}

// The adapter as wgpu reports the card of the golden: its name, a maker from the PCI number and the backend.
async function adapter({app, frame, value}, textWords) {
  const card = unity.adapter
  app.push(30, [...textWords(card.graphicsDeviceName), ...textWords('nvidia'), ...textWords('vulkan'), ...textWords('a driver'), 0, 0, card.graphicsDeviceID, card.computeSubGroupSize, card.graphicsMemorySize])
  frame()
  const mine = value(13)
  for (const name of ['graphicsDeviceName', 'graphicsDeviceVendor', 'graphicsDeviceVendorID', 'graphicsDeviceID', 'graphicsMemorySize', 'computeSubGroupSize', 'graphicsDeviceType', 'hasTiledGPU', 'hasHiddenSurfaceRemovalOnGPU'])
    assert.equal(mine[name], card[name], name)
  // The engine answers for itself in these: WebGPU has no tessellation, and the version text names the driver.
  assert.equal(mine.graphicsDeviceVersion, 'Vulkan [a driver]')
  assert.ok(card.graphicsDeviceVersion.startsWith('Vulkan '), card.graphicsDeviceVersion)
  assert.equal(mine.graphicsShaderLevel, 45)
  // wasm without a system has no processor clock. The Linux part reads it.
  assert.equal(mine.processorFrequency, 0)
  // A browser names no backend and gives no memory: Unity reports 128 MB with WebGPU
  // (https://docs.unity3d.com/6000.5/Documentation/ScriptReference/SystemInfo-graphicsMemorySize.html).
  app.push(30, [...textWords(''), ...textWords(''), ...textWords(''), ...textWords(''), 0, 0, 0, 0])
  frame()
  assert.equal(value(13).graphicsMemorySize, 128)
  console.log('adapter values equal Unity')
}

// Record 29 with what Unity reported for a state, as the host of that screen sends it.
function report(state, modes, textWords) {
  const rate = ([, , numerator, denominator]) => Math.round(numerator / denominator * 1000)
  const [width, height] = state.currentResolution
  return [...state.mainWindowPosition.map(v => v >>> 0), ...state.size, state.fullScreen ? 1 : 0, 1000,
    width, height, rate(state.currentResolution), modes.length, ...modes.flatMap(mode => [mode[0], mode[1], rate(mode)]), ...textWords(state.mainWindowDisplayInfo[5])]
}

// The call of each step of Probe.cs, and the window calls that it must give.
const STEPS = [
  ['SetResolution 320 240 windowed', 1, [[94, 0], [93, 320, 240]]],
  ['fullScreen true', 2, [[94, 1]]],
  ['fullScreenMode windowed', 3, [[94, 0]]],
  ['SetResolution 500 300 true', 4, [[94, 1]]],
  ['SetResolution 640 360 false', 5, [[94, 0], [93, 640, 360]]],
  ['MoveMainWindowTo 30 40', 6, [[95, 30, 40]]],
  ['Activate', 7, [[94, 1]]],
]

async function windows({app, frame, value}, textWords) {
  const states = unity.screens
  // The one mode of the virtual monitor, which DisplayInfo of Unity lists. Screen.resolutions of Unity also has the
  // smaller sizes that its window library makes up.
  const modes = states.start.mainWindowDisplayInfo[7]
  // Profiles.cs puts vSyncCount at index 44. Replay the player's commands through the web scheduler.
  const canvas = Object.assign(new EventTarget(), {ownerDocument: Object.assign(new EventTarget(), {defaultView:new EventTarget()})})
  const cadence = (commands, count) => {
    const display = screen(canvas, app.push)
    for (const [code, ...args] of commands) display.run(code, args)
    const shown = Array.from({length:120}, (_, i) => display.due(i * 1000 / 120)).filter(Boolean).length
    display.dispose()
    assert.equal(shown, 120 / count)
    return commands
  }
  const startup = frame().filter(([code]) => code === 99)
  assert.deepEqual(cadence(startup, 1), [[99, quality['level' + quality.start][44]]])
  app.push(29, report(states.start, modes, textWords))
  frame()
  const compare = (name, mine) => {
    const expected = structuredClone(states[name])
    expected.resolutions = modes
    assert.deepEqual(mine, expected, name)
  }
  compare('start', value(11))
  for (const [name, step, calls] of STEPS) {
    app.wasm.op(10, step)
    assert.deepEqual(frame(), calls, name + ': window calls')
    // The host changes the window: the new size and the new record. In a full screen it has the size of the monitor.
    const state = states[name]
    const size = state.fullScreen ? state.currentResolution.slice(0, 2) : state.size
    app.resize(...size)
    app.push(29, report(state, modes, textWords))
    frame()
    const mine = value(11)
    // Unity keeps the asked size in a full screen and scales it up. The engine draws at the size of the window.
    assert.deepEqual(mine.size, size, name + ': size')
    mine.size = state.size
    compare(name, mine)
  }
  console.log('screen values equal Unity in', STEPS.length + 1, 'window states')
  // Application.OpenURL and Application.targetFrameRate give their calls. The address is its length, then its bytes.
  const address = Buffer.from('https://example.com/a?b=1')
  app.wasm.op(17, 2)
  assert.deepEqual(cadence(frame(), 2), [[99, 2]])
  app.wasm.op(19, 24)
  assert.deepEqual(frame(), [])
  const monitor = report(states.start, modes, textWords)
  monitor[8] = 120000
  app.push(29, monitor)
  frame()
  for (const n of [3, 4]) {
    app.wasm.op(17, n)
    assert.deepEqual(cadence(frame(), n), [[99, 0], [98, 120 / n]])
  }
  monitor[8] = 60000
  app.push(29, monitor)
  assert.deepEqual(frame(), [[98, 15]])
  app.wasm.op(18, 0)
  assert.deepEqual(frame(), [[99, quality.level0[44]], [98, 24]])
  app.wasm.op(17, 1)
  assert.deepEqual(frame(), [[99, 1], [98, 0xffffffff]])
  app.wasm.op(17, 0)
  assert.deepEqual(frame(), [[99, 0], [98, 24]])
  app.wasm.op(16, 30)
  const [[code, length, ...words], ...calls] = frame()
  assert.deepEqual([code, length, ...calls], [96, address.length, [98, 30]], 'OpenURL and targetFrameRate')
  // Only the declared bytes are part of the URL. The last word can contain old command bytes.
  assert.deepEqual(Buffer.from(Uint32Array.from(words).buffer).subarray(0, length), address)
}

async function cursor({app, frame}) {
  frame()
  const call = step => { app.wasm.op(12, step); return frame() }
  // X has one 0xAARRGGBB word for each pixel, rows from the top. The host takes RGBA bytes.
  const [width, height, x, y, pixels] = unity.cursor.picture
  const rgba = pixels.map(p => ((p & 0xff00ff00) | ((p & 0xff) << 16) | ((p >>> 16) & 0xff)) >>> 0)
  assert.deepEqual(call(0), [[92, width, height, x, y, ...rgba]])
  // Unity shows an empty picture for a hidden cursor, and the same picture again after it.
  assert.deepEqual(unity.cursor.hidden[4], [0])
  assert.deepEqual(unity.cursor.shown, unity.cursor.picture)
  assert.deepEqual(call(1), [[91, 0]])
  assert.deepEqual(call(2), [[91, 1]])
  assert.deepEqual(call(3), [[92, 0, 0, 0, 0]])
  console.log('cursor picture equals the picture that Unity gives X')
}

async function focus({app, frame}, fake, width, height) {
  const page = fake(app, width, height)
  const send = (type, fields = {}) => page.window.dispatchEvent(Object.assign(new Event(type), fields))
  const state = () => { frame(); app.wasm.op(15, 0) }
  frame()
  page.event(['key', 'w', 1])
  state()
  send('blur')
  state()
  send('focus')
  state()
  const marks = app.text('marks').trim().split('\n')
  assert.deepEqual(marks, unity.focus.map(line => line.replace(/^(before|blurred|focused) /, 'state ')))
  console.log('focus gives the events and the keys of Unity')
}

// Record 28 as a host sends it for the virtual pad: the standard layout of the Gamepad API.
const BUTTON = {304: 0, 305: 1, 307: 2, 308: 3, 310: 4, 311: 5, 314: 8, 315: 9, 317: 10, 318: 11, 316: 16}

async function pads({app, frame, value}, textWords, real) {
  const axes = [0, 0, 0, 0], buttons = Array(17).fill(0)
  const send = connected => {
    const pressed = buttons.reduce((bits, on, i) => bits | (on << i), 0)
    app.push(28, [0, connected, 1, axes.length, buttons.length, pressed >>> 0, ...axes.flatMap(real), ...buttons.flatMap(real),
      ...textWords('UnityEngine test pad')])
  }
  const unit = v => Math.max(-1, Math.min(1, v / 32767))
  frame()
  send(1)
  frame()
  const rows = unity.pad
  for (const [i, [name, ...words]] of steps.entries()) {
    for (let k = 0; k < words.length; k += 3) {
      const [type, code, v] = words.slice(k, k + 3)
      if (type === 1) buttons[BUTTON[code]] = v
      else if (code === 2) buttons[6] = v / 255
      else if (code === 5) buttons[7] = v / 255
      else if (code === 16) [buttons[14], buttons[15]] = [+(v < 0), +(v > 0)]
      else if (code === 17) [buttons[12], buttons[13]] = [+(v < 0), +(v > 0)]
      else axes[[0, 1, undefined, 2, 3][code]] = unit(v)
    }
    if (words.length) send(1)
    frame()
    const mine = value(14), expected = {...rows[i]}
    assert.equal(expected.step, name)
    delete expected.step
    // Unity keeps the guide button held after its release, until the right stick button: a fault of its pad library.
    if (['guide up', 'l3', 'l3 up'].includes(name)) {
      mine.keys = mine.keys.filter(k => k !== 338 && k !== 358)
      expected.keys = expected.keys.filter(k => k !== 338 && k !== 358)
      mine.anyKey = expected.anyKey
    }
    for (const axis of ['Horizontal', 'Vertical']) {
      for (const k of [0, 1]) assert.ok(Math.abs(mine[axis][k] - expected[axis][k]) < 1e-4, `${name} ${axis} ${mine[axis]} ${expected[axis]}`)
      mine[axis] = expected[axis]
    }
    assert.deepEqual(mine, expected, name)
  }
  send(0)
  frame()
  assert.deepEqual(value(14).names, rows.at(-1).names, 'removed')
  console.log('gamepad axes, buttons and names equal Unity in', steps.length, 'states')
}
