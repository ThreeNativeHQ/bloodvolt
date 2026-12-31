// tools/gpu-lock -s node test/input/native.mjs <app dir> <events.json>   The Linux side of test/input.mjs: the host runs
// on a virtual display and xdotool sends real X events. Prints {log, values, code} as one JSON line.
import {spawn, execFileSync} from 'node:child_process'
import {readFileSync} from 'node:fs'
import {join} from 'node:path'

const [dir, list] = process.argv.slice(2)
const wait = ms => new Promise(done => setTimeout(done, ms))
// -r: no auto-repeat. X repeats a key held longer than 660 ms and types its character again.
// -r: no auto-repeat. X repeats a key held longer than 660 ms and types its character again.
const server = spawn('Xvfb', ['-r', '-displayfd', '3', '-screen', '0', '1280x720x24', '-nolisten', 'tcp'], {stdio: ['ignore', 'ignore', 'ignore', 'pipe']})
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
  // An event and a round trip after it: the X server has handled the event and the host's connection holds it before
  // the frames are counted. Without it an event sent while the host draws a slow frame lands in the next step.
  const send = (...args) => xdo(...args, 'getmouselocation')
  host = spawn(join(dir, 'threeblood-host'), [join(dir, 'app.so')], {env, stdio: ['ignore', 'ignore', 'pipe']})
  let text = ''
  host.stderr.on('data', data => text += data)
  const ended = new Promise(done => host.once('exit', done))
  const until = async (test, what) => {
    for (let i = 0; i < 600 && !test(); i++) {
      if (host.exitCode !== null) break
      await wait(50)
    }
    if (!test()) throw Error(what + ` (host exit ${host.exitCode} ${host.signalCode}): ` + text.replaceAll('FRAME\n', '').slice(-2000))
  }
  // The log of AC-3, without the F10 that ends the app.
  const logged = () => text.split('\n').filter(line => line.startsWith('IN ') && !line.includes(' +291'))
  // The app writes FRAME at the start of each frame. After two more, it has the last event, also on a loaded PC.
  const frames = () => text.split('FRAME').length
  const processed = async () => { const seen = frames(); await until(() => frames() >= seen + 2, 'the app draws no frames') }
  await until(() => text.includes('VALUES '), 'the app did not start')
  const window = xdo('search', '--sync', '--name', 'threeblood-host').split('\n')[0]
  // Without a window manager nothing gives the window the keyboard.
  xdo('windowfocus', '--sync', window)
  await wait(1000)
  let pad
  // The number of log lines before the first event and after each one.
  await processed()
  const steps = [logged().length]
  for (const event of JSON.parse(readFileSync(list, 'utf8'))) {
    const [kind, a, b] = event
    if (kind === 'move') send('mousemove', '--window', window, a, b)
    // By name, xdotool also presses the left key of the pair for a right one, so those go by their evdev keycodes.
    else if (kind === 'key') send(b ? 'keydown' : 'keyup', {Shift_R: 62, Control_R: 105, Alt_R: 108}[a] ?? a)
    else if (kind === 'button') send(b ? 'mousedown' : 'mouseup', a)
    else if (kind === 'wheel') send('click', a)
    // Waits for the answer number b of the kind a, so that a slow frame never takes two questions at once.
    else if (kind === 'until') await until(() => text.split(a + ' ').length > b, `no ${a} line ${b}`)
    // Where X has the window now.
    else if (kind === 'geometry') text += '\nGEOMETRY ' + xdo('getwindowgeometry', window).match(/Position: (-?\d+),(-?\d+)/).slice(1).join(' ') + '\n'
    else if (kind === 'rel') send('mousemove_relative', '--', a, b)
    // A virtual gamepad: an empty line of events adds it, "quit" removes it.
    else if (kind === 'pad') {
      if (!pad) { pad = spawn('python3', ['test/input/player/pad.py'], {stdio: ['pipe', 'ignore', 'inherit']}); await wait(3000) }
      if (a) pad.stdin.write(a + '\n')
      await wait(500)
    }
    await processed()
    steps.push(logged().length)
  }
  // The app quits on F10, with the exit code 3.
  xdo('keydown', 'F10')
  const code = await Promise.race([ended, wait(15000).then(() => 'still running')])
  const lines = text.split('\n')
  console.log(JSON.stringify({
    log: logged(),
    steps,
    values: lines.find(line => line.startsWith('VALUES '))?.slice(7),
    code,
    memory: lines.find(line => line.startsWith('MEMORY '))?.slice(7),
    quit: lines.filter(line => /^EVENT (wantsToQuit|OnApplicationQuit|quitting )/.test(line)).map(line => line.slice(6)),
    host: lines.map(line => line.replace(/^EVENT /, '')).filter(line => /^(WINDOW|PAD|LOOK|GEOMETRY) /.test(line)),
  }))
} finally {
  host?.kill()
  server.kill()
}
