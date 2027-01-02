// The test of the native players. .github/workflows/platforms.yml runs it on each system. It needs no package.
//   node test/platforms.mjs draw <target> <programs> <pictures>    plays 5 seconds of the sample game, and asks the system
//   node test/platforms.mjs compare <reference> <pictures>         against the Linux pictures of the same run
//   node test/platforms.mjs ui <target | web> <programs> <pictures>   plays the menu of examples/ui with taps of the system
// test/platforms/build makes the programs. For Android and iOS, `draw` uses the running emulator or simulator.
import assert from 'node:assert/strict'
import {execFileSync, spawn, spawnSync} from 'node:child_process'
import {mkdirSync, readFileSync, writeFileSync} from 'node:fs'
import {join, resolve} from 'node:path'
import {decodePng} from '../.tools/threeblood/test/png.mjs'

const appId = name => name === 'game' ? 'com.example.gemrun' : 'org.threeblood.app'
// The clock goes on by 1/60 s in each frame, so each system draws the same moment: physics, paths and animation too.
const settings = (name, out) => ({
  STRESS_MODE: 'capture', STRESS_THREADS: '2', STRESS_FREEZE: '0', STRESS_STEP: '16.6666667', STRESS_FRAMES: name === 'game' ? '300' : '3',
  STRESS_OUT: out, STRESS_SEED: '7', STRESS_CPU_ADAPTER: '1',
})
const call = (command, ...args) => execFileSync(command, args, {maxBuffer: 1 << 28, timeout: 600000})
const adb = (...args) => call('adb', ...args), simctl = (...args) => call('xcrun', 'simctl', ...args)
const pause = seconds => new Promise(done => setTimeout(done, seconds * 1000))

// Each player gives its log. The picture goes to <pictures>/<name>.png.
async function phone(start, log) {
  start()
  for (let i = 0; i < 1200; i++) {
    const text = log()
    if (/^exit \d+$/m.test(text)) { assert.match(text, /^exit 0$/m, text.slice(-3000)); return text }
    await pause(1)
  }
  assert.fail('the app did not end: ' + log().slice(-3000))
}
const players = {
  desktop(program, name, out) {
    const run = spawnSync(join(program, 'threeblood-host'), [], {env: {...process.env, XDG_CONFIG_HOME: resolve(out, '../config'), ...settings(name, out)}, encoding: 'utf8', timeout: 600000})
    assert.equal(run.status, 0, `${name}: ${run.error ?? run.signal ?? ''} ${run.stderr}`)
    return run.stderr
  },
  async android(program, name, out, first) {
    const APP = appId(name)
    if (first) adb('install', '-r', '-g', join(program, 'threeblood.apk'))
    adb('shell', 'am', 'force-stop', APP)
    adb('shell', 'run-as', APP, 'rm', '-f', 'files/host.log')
    const text = await phone(
      () => adb('shell', 'am', 'start', '-W', '-n', APP + '/org.threeblood.app.GameActivity', ...Object.entries(settings(name, name + '.png')).flatMap(([key, value]) => ['-e', key, value])),
      () => spawnSync('adb', ['exec-out', 'run-as', APP, 'cat', 'files/host.log'], {encoding: 'utf8', maxBuffer: 1 << 28}).stdout)
    writeFileSync(out, adb('exec-out', 'run-as', APP, 'cat', `files/${name}.png`))
    return text
  },
  ios(program, name, out, first) {
    const APP = appId(name)
    if (first) simctl('install', 'booted', join(program, 'threeblood-host.app'))
    const log = resolve('ios.log')
    writeFileSync(log, '')
    return phone(() => execFileSync('xcrun', ['simctl', 'launch', '--terminate-running-process', '--stderr=' + log, 'booted', APP], {
      env: {...process.env, ...Object.fromEntries(Object.entries(settings(name, out)).map(([key, value]) => ['SIMCTL_CHILD_' + key, value]))}, timeout: 600000,
    }), () => readFileSync(log, 'utf8'))
  },
}

// Application.platform, SystemInfo.operatingSystemFamily and the start of SystemInfo.operatingSystem in Unity.
const SYSTEMS = {
  'linux-x64': [13, 3, 'Linux'], 'windows-x64': [2, 2, 'Windows'], 'macos-arm64': [1, 1, 'Mac OS X'],
  'android-arm64': [11, 0, 'Android OS'], 'ios-sim-arm64': [8, 0, 'iOS'],
}
async function draw(target, programs, pictures) {
  const system = SYSTEMS[target], mobile = /android|ios/.test(target), player = players[mobile ? target.split('-')[0] : 'desktop']
  assert(system, 'the target is one of ' + Object.keys(SYSTEMS))
  mkdirSync(pictures, {recursive: true})
  const run = async (name, first = true) => {
    const text = await player(join(programs, name), name, resolve(pictures, name + '.png'), first)
    writeFileSync(join(pictures, name + '.log'), text)
    assert.doesNotMatch(text, /error|panick|exception|threeblood-host:/i, name)
    return text
  }
  await run('game')
  const facts = text => Object.fromEntries([...text.matchAll(/^SYSTEM (\w+) (.*?)\r?$/gm)].map(match => match.slice(1)))
  const one = facts(await run('system')), two = facts(await run('system', false))
  console.log(target, two)
  assert.deepEqual([+two.platform, +two.family, two.mobile], [...system.slice(0, 2), String(mobile)])
  assert(two.system.startsWith(system[2]), two.system)
  assert(+two.processors >= 1 && +two.memory > 500, 'the processors and the memory')
  const folder = /^(\/|[A-Z]:\/).*\/%00Nul\.txt\/Ca\$h%3A Deluxe%2E$/
  assert.match(two.data, folder)
  assert.match(two.temporary, folder)
  assert.equal(+two.runs, +one.runs + 1, 'PlayerPrefs of the run before')
  console.log(target + ': the game plays, the system answers and a setting stays')
}

function compare(reference, pictures) {
  const a = decodePng(join(reference, 'game.png')), b = decodePng(join(pictures, 'game.png'))
  assert.deepEqual([b.width, b.height], [a.width, a.height])
  let near = 0
  const colors = new Map()
  for (let i = 0; i < a.rgba.length; i += 4) {
    if ([0, 1, 2].every(j => Math.abs(a.rgba[i + j] - b.rgba[i + j]) <= 8)) near++
    const color = b.rgba.readUInt32LE(i)
    colors.set(color, (colors.get(color) ?? 0) + 1)
  }
  const pixels = a.width * a.height, equal = near / pixels, scene = 1 - Math.max(...colors.values()) / pixels
  console.log(`game: ${(equal * 100).toFixed(2)}% within 8 levels of Linux, scene ${(scene * 100).toFixed(0)}%`)
  assert(scene > 0.2, 'the picture is blank')
  assert(equal >= 0.98, 'the picture is not the one of Linux')
}

// ---- the menu ----

// The menu of examples/ui sets no id of its own.
const APP = appId('ui')
// Each way to play gives log(), tap(x, y) in pixels of the app, picture(file) and end().
const menus = {
  // A virtual display, so that the tap never goes to the desktop of a person.
  async 'linux-x64'(program) {
    const server = spawn('Xvfb', ['-displayfd', '3', '-screen', '0', '1280x720x24', '-nolisten', 'tcp'], {stdio: ['ignore', 'ignore', 'ignore', 'pipe']})
    const number = await new Promise((done, fail) => { server.stdio[3].once('data', data => done(data.toString().trim())); server.once('exit', code => fail(Error('Xvfb ended with ' + code))) })
    assert.match(number, /^\d+$/)
    const env = {...process.env, DISPLAY: ':' + number, WAYLAND_DISPLAY: ''}, xdo = (...args) => execFileSync('xdotool', args.map(String), {env}).toString().trim()
    const app = desktop(program, env)
    return {
      ...app, end() { app.end(); server.kill() },
      tap(x, y) { const window = xdo('search', '--sync', '--name', 'threeblood-host').split('\n')[0]; xdo('mousemove', '--window', window, Math.round(x), Math.round(y)); xdo('mousedown', 1); xdo('mouseup', 1) },
      picture: file => execFileSync('import', ['-window', 'root', file], {env}),
    }
  },
  'windows-x64'(program) {
    const app = desktop(program, process.env)
    const script = (act, ...args) => call('powershell', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', 'test/platforms/ui/windows.ps1', act, String(app.pid), ...args.map(String))
    return {...app, tap: (x, y) => script('tap', Math.round(x), Math.round(y)), picture: file => script('picture', file)}
  },
  'macos-arm64'(program) {
    const app = desktop(program, process.env)
    return {...app, tap: (x, y, density, height) => console.log(String(call('swift', 'test/platforms/ui/mac.swift', String(app.pid), ...[x, y, height].map(v => String(v / density))))), picture: file => call('screencapture', '-x', file)}
  },
  'android-arm64'(program) {
    adb('install', '-r', '-g', join(program, 'threeblood.apk'))
    adb('shell', 'am', 'force-stop', APP)
    // A cutout that the emulator imitates, and a phone that the test turns.
    adb('shell', 'cmd', 'overlay', 'enable', 'com.android.internal.display.cutout.emulation.tall')
    adb('shell', 'settings', 'put', 'system', 'accelerometer_rotation', '0')
    // Android explains its full screen once, in a window over the game.
    adb('shell', 'settings', 'put', 'secure', 'immersive_mode_confirmations', 'confirmed')
    const turn = (rotation, side) => () => {
      adb('shell', 'cmd', 'window', 'user-rotation', 'lock', rotation)
      return sides => {
        // `dumpsys display` has the cutout of the upright phone, also after a turn.
        const cut = adb('shell', 'dumpsys', 'window', 'displays').toString().match(/DisplayCutout\{insets=Rect\((\d+), (\d+) - (\d+), (\d+)\)/)?.slice(1).map(Number)
        return cut?.[side] > 0 && sides[side] >= cut[side]
      }
    }
    turn('0', 1)()
    spawnSync('adb', ['shell', 'run-as', APP, 'rm', '-f', 'files/host.log'])
    // The emulator of CI has only a software card.
    adb('shell', 'am', 'start', '-W', '-n', APP + '/.GameActivity', '-e', 'STRESS_CPU_ADAPTER', '1')
    return {
      density: Number(adb('shell', 'wm', 'density').toString().match(/\d+/g).at(-1)) / 160,
      log: () => spawnSync('adb', ['exec-out', 'run-as', APP, 'cat', 'files/host.log'], {encoding: 'utf8', maxBuffer: 1 << 28}).stdout,
      tap: (x, y) => adb('shell', 'input', 'tap', String(Math.round(x)), String(Math.round(y))),
      picture: file => writeFileSync(file, adb('exec-out', 'screencap', '-p')),
      // The cutout is at the top, and at the left after a turn.
      notch: {portrait: turn('0', 1), landscape: turn('1', 0)},
      state: () => adb('shell', 'dumpsys', 'window', 'displays').toString().match(/mCurrentRotation=\S+|mUserRotation=\S+|mLastOrientation=\S+|mCurrentFocus=.*|DisplayCutout\{insets=[^}]*/g)?.join('\n'),
      end() {
        adb('shell', 'am', 'force-stop', APP)
        adb('shell', 'cmd', 'window', 'user-rotation', 'lock', '0')
        adb('shell', 'cmd', 'overlay', 'disable', 'com.android.internal.display.cutout.emulation.tall')
      },
    }
  },
  'ios-sim-arm64'(program) {
    simctl('install', 'booted', join(program, 'threeblood-host.app'))
    const log = resolve('ios-ui.log'), booted = JSON.parse(simctl('list', 'devices', 'booted', '-j')), {udid} = Object.values(booted.devices).flat()[0]
    writeFileSync(log, '')
    simctl('launch', '--terminate-running-process', '--stderr=' + log, 'booted', APP)
    return {
      log: () => readFileSync(log, 'utf8'),
      // simctl has no tap. axe sends one through the simulator, in points of the screen held upright.
      // It can stop before the touch arrives. False: look at the screen, then tap again.
      tap(x, y, density) {
        try { call(process.env.AXE ?? 'axe', 'tap', '-x', String(Math.round(x / density)), '-y', String(Math.round(y / density)), '--udid', udid) }
        catch (stopped) { console.log(String(stopped.stderr)); return false }
      },
      picture: file => simctl('io', 'booted', 'screenshot', file),
      end: () => simctl('terminate', 'booted', APP),
    }
  },
  // A phone with three pixels for each point, and a finger.
  async web(program) {
    const {browser} = await import('./reference/browser.mjs')
    let page, close, text = ''
    const over = new Promise(done => close = done)
    const open = new Promise((done, fail) => browser(join(program, 'dist'), async it => { page = it; done(); await over }, null, {viewport: {width: 844, height: 390}, deviceScaleFactor: 3, hasTouch: true, isMobile: true},
      async it => {
        it.on('console', message => text += message.text() + '\n')
        // A slow network: the size and the density of the page arrive before the files of the game.
        await it.route('**/assets/**', async route => { await pause(2); await route.continue() })
      }).catch(fail))
    await open
    const phone = (insets, width, height) => async () => {
      await page.setViewportSize({width, height})
      await (await page.context().newCDPSession(page)).send('Emulation.setSafeAreaInsetsOverride', {insets})
      return sides => sides.every((v, i) => v === Object.values(insets)[i] * 3)
    }
    return {density: 3, log: () => text, tap: (x, y, density) => page.touchscreen.tap(x / density, y / density), picture: file => page.screenshot({path: file}), end: close,
      // The insets of an iPhone.
      notch: {
        landscape: phone({left: 47, top: 0, right: 47, bottom: 21}, 844, 390),
        portrait: phone({left: 0, top: 47, right: 0, bottom: 34}, 390, 844),
      }}
  },
}
function desktop(program, env) {
  const run = spawn(resolve(program, 'threeblood-host'), [], {env: {...env, STRESS_CPU_ADAPTER: process.env.STRESS_CPU_ADAPTER ?? '1', XDG_CONFIG_HOME: resolve('ui-config')}, stdio: ['ignore', 'ignore', 'pipe']})
  let text = ''
  run.stderr.on('data', data => text += data)
  return {pid: run.pid, log: () => text + (run.exitCode === null ? '' : `\nthe app ended with ${run.exitCode}`), end: () => run.kill()}
}

// Where the button is, from the numbers of its classes: a column in the middle of the screen. Width, height, and how far
// its top is below the middle.
const PLACES = {play: [238, 56, 6], again: [256, 48, 22]}

async function ui(target, programs, pictures) {
  mkdirSync(pictures, {recursive: true})
  const app = await menus[target](join(programs, 'ui'))
  // The place of the button, after it stood still for a second.
  const shown = async name => {
    for (let i = 0, last = '', same = 0; i < 600; i++) {
      const line = app.log().split('\n').findLast(line => /^(.* )?UI \w+ /.test(line)) ?? ''
      assert.doesNotMatch(app.log(), /error|panick|exception|the app ended/i)
      same = line === last ? same + 1 : 0
      last = line
      const [, found, ...rest] = line.match(/UI (\w+) (.*)/)?.[0].split(' ') ?? []
      if (found === name && same >= 10) return rest.map(Number)
      await pause(0.1)
    }
    assert.fail(`no ${name} screen: ` + app.log().slice(-2000))
  }
  const press = async name => {
    const [x, y, w, h, width, height, density, title] = await shown(name), [wide, high, below] = PLACES[name]
    const expected = [(width / density - wide) / 2, height / density / 2 + below, wide, high], got = [x, y, w, h].map(v => v / density)
    console.log(target, name, {pixels: [width, height], density, title, points: got.map(v => +v.toFixed(2)), expected})
    assert.ok(!app.density || Math.abs(density - app.density) < 0.01, `the system has ${app.density} pixels for each point`)
    assert.ok(got.every((v, i) => Math.abs(v - expected[i]) <= 1), name + ' is at another place')
    assert.ok(title > 100, 'the screen has no text')
    app.picture(resolve(pictures, `ui-${name}.png`))
    // A busy simulator refused five taps of two screens in a row. The tool sends nothing then, so more tries hide no fault of the game.
    for (let go = 0; go < 20 && await app.tap(x + w / 2, y + h / 2, density, height) === false; go++) {
      await pause(3)
      if (!app.log().match(/UI \w+/g).at(-1).endsWith(name)) break
    }
    await shown('hud')
    await app.picture(resolve(pictures, 'ui-hud.png'))
  }
  // The HUD stays off the notch, also after the phone turned.
  const notch = async way => {
    const inset = await app.notch[way]()
    for (let i = 0; ; i++) {
      const numbers = (app.log().match(/SAFE [-\d. ]+/g) ?? []).at(-1)?.split(' ').slice(1).map(Number) ?? []
      const [left, top, right, bottom, x, y, w, h, width, height] = numbers
      if (width && (width > height) === (way === 'landscape') && inset([left, top, right, bottom])) {
        console.log(target, 'notch', way, {safe: [left, top, right, bottom], hud: [x, y, w, h], screen: [width, height]})
        const box = [left, top, width - left - right, height - top - bottom]
        assert.ok([x, y, w, h].every((v, k) => Math.abs(v - box[k]) <= 1.5), 'the HUD is not inside the safe area')
        await app.picture(resolve(pictures, `ui-notch-${way}.png`))
        return
      }
      assert.ok(i < 300, `no safe area for ${way}: ${numbers}\n${app.state?.()}\n` + app.log().slice(-800))
      await pause(0.1)
    }
  }
  try {
    await press('play')
    await press('again')
    for (const way of Object.keys(app.notch ?? {})) await notch(way)
    console.log(target + ': a tap on PLAY starts the game, and a tap on PLAY AGAIN starts it again')
  } catch (wrong) {
    await Promise.resolve().then(() => app.picture(resolve(pictures, 'ui-wrong.png'))).catch(() => {})
    throw wrong
  } finally {
    writeFileSync(join(pictures, 'ui.log'), app.log())
    await app.end()
  }
}

const [mode, ...args] = process.argv.slice(2)
await {draw, compare, ui}[mode](...args)
