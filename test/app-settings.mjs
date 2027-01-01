import {drive} from './input/drive.js'
import assert from 'node:assert/strict'
import {spawnSync} from 'node:child_process'
import {X509Certificate} from 'node:crypto'
import {cpSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
import {encodePng} from '../.tools/threeblood/test/png.mjs'

const root = resolve(import.meta.dirname, '..')
const dir = mkdtempSync(join(tmpdir(), 'app-settings-'))
const game = join(dir, 'game'), config = join(dir, 'config')
const engine = join(root, 'tools/cli/engine')
const file = join(game, 'threeblood.json')
function run(command, args, env = {}) {
  const result = spawnSync(command, args, {cwd: game, encoding: 'utf8', env: {...process.env, ...env}, timeout: 600000})
  if (result.error) throw result.error
  assert.equal(result.status, 0, result.stdout + result.stderr)
  return result.stdout + result.stderr
}

function android(app) {
  app.icon = 'gem.png'
  encodePng(join(game, app.icon), {width: 180, height: 180, rgba: Buffer.alloc(180 * 180 * 4, 170)})
  writeFileSync(file, JSON.stringify({app}))
  const key = join(dir, 'test.key'), password = 'test-only'
  run('keytool', ['-genkeypair', '-keystore', key, '-storepass', password, '-alias', 'release', '-dname', 'CN=Test', '-keyalg', 'RSA', '-validity', '1'])
  run(engine, ['build', 'android'], {ANDROID_KEY: key, ANDROID_KEY_PASSWORD: password})
  const sdk = process.env.ANDROID_HOME || join(process.env.HOME, 'Android/Sdk')
  const tools = join(sdk, 'build-tools/36.0.0'), apk = 'build/android/threeblood.apk'
  const badge = run(join(tools, 'aapt2'), ['dump', 'badging', apk])
  for (const [key, value] of Object.entries({name: app.id, versionName: app.version, versionCode: app.build}))
    assert(badge.split('\n').find(line => line.startsWith('package:')).includes(`${key}='${value}'`), badge)
  assert(badge.includes(`application: label='${app.name}' icon='res/drawable`), badge)
  assert.match(badge, /^application: .*\/app_icon\.png'/m)
  assert.doesNotMatch(badge, /^application-debuggable/m)
  const cert = run('keytool', ['-exportcert', '-rfc', '-keystore', key, '-storepass', password, '-alias', 'release'])
  const digest = new X509Certificate(cert).fingerprint256.replaceAll(':', '').toLowerCase()
  const signatures = run(join(tools, 'apksigner'), ['verify', '--print-certs', apk])
  assert(signatures.includes('certificate SHA-256 digest: ' + digest), signatures)
  console.log('Android release package, icon and signing certificate passed')
}

const literal = text => JSON.stringify(text).replaceAll('$', () => '$$')
async function runtime(app, relative) {
  const folder = join(config, 'unity3d', relative)
  mkdirSync(folder, {recursive: true})
  // The previous PlayerPrefs format, one integer named score with value 37.
  writeFileSync(join(folder, 'prefs'), Buffer.from('010500000073636f726525000000', 'hex'))
  const checks = Object.entries({productName: app.name, identifier: app.id, version: app.version, companyName: app.company})
    .map(([key, value]) => `    assert Application.${key} == ${literal(value)}`).join('\n')
  const main = join(game, 'main.blood')
  const source = readFileSync(join(root, 'examples/game/main.blood'), 'utf8')
  writeFileSync(main, source.replace('    GameObject.new', () => `    checkSettings()
    if Application.platform == RuntimePlatform.LinuxPlayer {
        assert Application.persistentDataPath == ${literal(folder)}
        assert PlayerPrefs.GetInt("score") == 37
        let runs = PlayerPrefs.GetInt("runs")
        Debug.Log("settings passed \${runs}")
        PlayerPrefs.SetInt("runs", runs + 1)
        PlayerPrefs.Save()
    }
    GameObject.new`) + `
pub fn checkSettings() {
${checks}
}
`)
  // Assets can delay the first scene on the web. Check the same values directly after start.
  writeFileSync(join(game, 'settings.entry'), `namespace web
@export("settings")
pub fn settings() -> u32 {
    GAME.checkSettings()
    1
}
`)
  if (process.argv[2] !== 'linux') {
    run(engine, ['build', 'web'])
    const {wasm} = await drive(readFileSync(join(game, 'build/web/app.wasm')), 640, 360)
    assert.equal(wasm.settings(), 1)
    console.log('Web settings passed for ' + app.name)
    if (process.argv[2] === 'web') return
  }
  run(engine, ['build', 'linux'])
  const play = () => run(join(root, 'tools/gpu-lock'), ['-s', 'build/linux/threeblood-host'], {XDG_CONFIG_HOME: config, STRESS_CPU_ADAPTER: '1',
    STRESS_MODE: 'capture', STRESS_FRAMES: '30', STRESS_OUT: join(dir, 'frame.png')})
  assert.match(play(), /settings passed 0/)
  assert.match(play(), /settings passed 1/)
  console.log('Linux settings and save passed for ' + app.name)
}

try {
  cpSync(join(root, 'examples/game'), game, {recursive: true})
  run(engine, ['init'])
  const {app} = JSON.parse(readFileSync(file))
  if (process.argv[2] === 'android') android(app)
  else {
    app.name = 'Ca$h: Deluxe.'
    app.company = 'Nul.txt'
    writeFileSync(file, JSON.stringify({app}))
    await runtime(app, '%00Nul.txt/Ca$h%3A Deluxe%2E')
    rmSync(file)
    await runtime({name: 'game', company: 'DefaultCompany', version: '1.0', id: ''}, 'DefaultCompany/game')
  }
} finally {
  rmSync(dir, {recursive: true, force: true})
}
