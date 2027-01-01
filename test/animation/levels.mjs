// Levels of a skinned model (PRD-042): the triangles and the pictures at eight moments of its clips.
// test/animation.mjs runs this as its part "levels".
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { copyFileSync, cpSync, mkdirSync, mkdtempSync, rmSync, readFileSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'
import { compare, count, frames } from '../mesh/levels.mjs'

const model = '.tools/threeblood/examples/stress/assets/mannequin.glb'
const TRIANGLES = 5732 + 8012

// The distance of each of the four poses of the simplifier from each moment of the app, in seconds of clip time.
function moments() {
    const data = readFileSync(model), json = JSON.parse(data.subarray(20, 20 + data.readUInt32LE(12)))
    const clips = json.animations.map(a => ({ name: a.name, length: Math.max(...a.samplers.map(s => json.accessors[s.input].max[0])) }))
    const total = clips.reduce((sum, c) => sum + c.length, 0)
    const poses = [0, 1, 2, 3].map(k => {
        let at = (k + 0.5) / 4 * total
        for (const c of clips) { if (at < c.length) return [c.name, at]; at -= c.length }
    })
    const app = readFileSync('test/animation/levels/main.blood', 'utf8')
    const names = [...app.match(/let clips: Vec<str> = \[(.*)\]/)[1].matchAll(/"(\w+)"/g)].map(m => m[1])
    const times = app.match(/let times: Vec<f32> = \[(.*)\]/)[1].split(',').map(parseFloat)
    assert.equal(names.length, 8)
    for (const [i, name] of names.entries()) {
        const at = times[i] * clips.find(c => c.name === name).length
        for (const [clip, pose] of poses) assert.ok(clip !== name || Math.abs(pose - at) > 0.05, `moment ${i} is a pose of the simplifier`)
    }
}

export async function levels() {
    moments()
    const root = mkdtempSync(join(tmpdir(), 'ua042-skinned-'))
    try {
        const app = join(root, 'levels')
        cpSync('test/animation/levels', app, { recursive: true })
        // The copy is outside the repository, so the builds need the files of the project.
        execFileSync(resolve('tools/cli/engine'), ['init'], { cwd: app, stdio: 'ignore' })
        mkdirSync(join(app, 'assets/Resources/models'), { recursive: true })
        copyFileSync(model, join(app, 'assets/Resources/models/mannequin.glb'))
        execFileSync(resolve('tools/web/build'), [app], { cwd: root, stdio: 'inherit' })
        execFileSync(resolve('tools/native/build'), [app, join(root, 'linux')], { stdio: 'inherit' })
        const shots = process.env.MESH_SHOTS
        if (shots) mkdirSync(shots, { recursive: true })
        const save = (name, png) => { if (shots) writeFileSync(join(shots, name + '.png'), png) }
        const scenes = [], lines = []
        const results = []
        const check = (where, scene, got, triangles) => {
            results.push({ ...got, where, name: `${where} moment ${scene.moment} level ${scene.level} (${got.size[0]}x${got.size[1]} px, ${triangles} triangles): ${(100 * got.picture).toFixed(3)}% of the picture, ${(100 * got.box).toFixed(2)}% of the box of the model within 8 levels` })
        }
        await browser(join(root, 'dist'), async page => {
            await ready(page)
            const frame = frames(page)
            let at = 0, last
            const until = async n => { while (at < n) { last = await frame(); at++; await page.waitForTimeout(at < 10 ? 100 : 0) } return last }
            await until(9)
            assert.ok(scenes.length > 0, `no scene: ${await page.locator('p').textContent()}`)
            const pictures = []
            let base
            for (const [i, scene] of scenes.entries()) {
                // The first frame of the scene moves the character, and the picture of the second one is taken.
                const drew = await until(10 + i * 3 + 1)
                const shot = await page.locator('canvas').screenshot()
                save(`browser-${scene.moment}-${scene.level}-${scene.kind}`, shot)
                pictures[i] = { shot, triangles: Math.round(drew.triangles) }
            }
            // The output pass has the other draws: a forced scene draws the whole model and no more.
            base = pictures[1].triangles - TRIANGLES
            for (const [i, scene] of scenes.entries()) {
                if (scene.kind !== 'level') continue
                const triangles = pictures[i].triangles - base
                assert.equal(pictures[i + 1].triangles - base, TRIANGLES, 'forceMeshLod 0 draws the full character')
                assert.ok(triangles < TRIANGLES, `scene ${i} draws ${triangles} of ${TRIANGLES} triangles`)
                check('browser', scene, compare(pictures[i].shot, pictures[i + 1].shot), triangles)
            }
            assert.equal(await page.locator('p').textContent(), '')
        }, async page => {
            await page.setViewportSize({ width: 1280, height: 720 })
            page.on('console', m => {
                const text = m.text()
                const scene = text.match(/scene (\d+) moment (\d+) (level|forced) (\d+)/)
                if (scene) scenes[+scene[1]] = { moment: +scene[2], kind: scene[3], level: +scene[4] }
                else if (/part \d/.test(text)) console.log(text)
            })
            await hook(page)
            await count(page)
        })
        // The same pictures on Linux: one run of the player for each, at the middle frame of the scene.
        const shot = i => {
            const png = join(root, `scene-${i}.png`)
            execFileSync(join(root, 'linux/threeblood-host'), [], {
                env: { ...process.env, XDG_CONFIG_HOME: join(root, 'config'), STRESS_MODE: 'capture', STRESS_FRAMES: String(11 + i * 3), STRESS_STEP: '16', STRESS_OUT: png },
                timeout: 120000, stdio: 'ignore',
            })
            return readFileSync(png)
        }
        for (const [i, scene] of scenes.entries()) {
            if (scene.kind !== 'level') continue
            const level = shot(i), full = shot(i + 1)
            save(`linux-${scene.moment}-${scene.level}`, level)
            check('linux', scene, compare(level, full), 'the same')
        }
        const lowest = where => results.filter(r => r.where === where).reduce((a, b) => b.picture < a.picture ? b : a)
        for (const r of results) console.log(r.name)
        for (const where of ['browser', 'linux']) console.log(`lowest ${lowest(where).name}`)
        for (const r of results) assert.ok(r.picture >= 0.995, `the level changes the picture: ${r.name}`)
    } finally { rmSync(root, { recursive: true, force: true }) }
}
