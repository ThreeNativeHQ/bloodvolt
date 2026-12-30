// tools/gpu-lock -s node test/input/native.mjs <app dir> <events.json>   The Linux side of test/input.mjs: the host runs
// on a virtual display and xdotool sends real X events. Prints {log, values, code} as one JSON line.
import {spawn, execFileSync} from 'node:child_process'
import {readFileSync} from 'node:fs'
import {join} from 'node:path'

const [dir, list] = process.argv.slice(2)
const wait = ms => new Promise(done => setTimeout(done, ms))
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
  host = spawn(join(dir, 'threeblood-host'), [join(dir, 'app.so')], {env, stdio: ['ignore', 'ignore', 'pipe']})
  let text = ''
  host.stderr.on('data', data => text += data)
  const ended = new Promise(done => host.once('exit', done))
  const until = async (test, what) => {
    for (let i = 0; i < 600 && !test(); i++) {
      if (host.exitCode !== null) break
      await wait(50)
    }
    if (!test()) throw Error(what + ': ' + text.slice(-2000))
  }
  await until(() => text.includes('VALUES '), 'the app did not start')
  const window = xdo('search', '--sync', '--name', 'threeblood-host').split('\n')[0]
  // Without a window manager nothing gives the window the keyboard.
  xdo('windowfocus', '--sync', window)
  await wait(1000)
  for (const event of JSON.parse(readFileSync(list, 'utf8'))) {
    const [kind, a, b] = event
    if (kind === 'move') xdo('mousemove', '--window', window, a, b)
    // By name, xdotool also presses the left key of the pair for a right one, so those go by their evdev keycodes.
    else if (kind === 'key') xdo(b ? 'keydown' : 'keyup', {Shift_R: 62, Control_R: 105, Alt_R: 108}[a] ?? a)
    else if (kind === 'button') xdo(b ? 'mousedown' : 'mouseup', a)
    else if (kind === 'wheel') xdo('click', a)
    await wait(150)
  }
  // The app quits on F10, with the exit code 3.
  xdo('keydown', 'F10')
  const code = await Promise.race([ended, wait(15000).then(() => 'still running')])
  const lines = text.split('\n')
  console.log(JSON.stringify({
    log: lines.filter(line => line.startsWith('IN ') && !line.includes(' +291')).join('\n') + '\n',
    values: lines.find(line => line.startsWith('VALUES '))?.slice(7),
    code,
  }))
} finally {
  host?.kill()
  server.kill()
}
