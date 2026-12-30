// The first scene of a new user: a primitive has the collider and the lit material of Unity, and Debug.Log reaches
// the browser console and the terminal.
import assert from 'node:assert/strict'
import {execFileSync, spawnSync} from 'node:child_process'
import {mkdtempSync, readFileSync, rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join, resolve} from 'node:path'
import {browser} from './reference/browser.mjs'
import {hook, ready} from './reference/gpu.mjs'

const golden = JSON.parse(readFileSync('test/golden/first-use/values.json'))
// The place at rest can differ by 0.02: Box3D lets a body sink into the floor by another small depth than PhysX.
function check(lines, where) {
    const got = Object.fromEntries(lines.filter(l => l.includes('|')).map(l => [l.split('|')[0], l.split('|').slice(1)]))
    for (const [name, [parts, ...rest]] of Object.entries(golden)) {
        assert.ok(got[name], where + ' has no line for ' + name)
        if (name === 'rest') {
            const numbers = list => list.join(' ').split(' ').map(Number)
            const want = numbers([parts, ...rest])
            numbers(got[name]).forEach((v, i) => assert.ok(Math.abs(v - want[i]) < 0.02, where + ' rest ' + got[name] + ', Unity ' + want))
        } else if (name === 'names') assert.deepEqual(got[name], [parts, ...rest].slice(0, 8), where + ' names')
        else if (name === 'bounds' || name === 'bases' || name === 'sky') assert.deepEqual(got[name], [parts, ...rest], where + ' ' + name)
        else assert.deepEqual(got[name], [parts.split(' ').find(p => p.endsWith('Collider')) + ' ' + rest[0], ...rest.slice(1)], where + ' ' + name)
    }
}
const root = mkdtempSync(join(tmpdir(), 'first-use-')), png = join(root, 'linux.png')
try {
    execFileSync(resolve('tools/web/build'), [resolve('test/first-use/app')], {cwd: root, stdio: 'inherit'})
    execFileSync('tools/native/build', ['test/first-use/app', join(root, 'linux')], {stdio: 'inherit'})
    const run = spawnSync('tools/gpu-lock', ['-s', join(root, 'linux/threeblood-host'), join(root, 'linux/app.so')], {encoding: 'utf8', timeout: 400000,
        env: {...process.env, STRESS_MODE: 'capture', STRESS_FRAMES: '3', STRESS_OUT: png}})
    assert.equal(run.status, 0, run.stderr)
    const lines = run.stderr.split('\n')
    check(lines, 'Linux')
    assert.ok(lines.includes('a warning') && lines.includes('an error'), run.stderr)
    const heard = []
    await browser(join(root, 'dist'), async page => {
        await ready(page)
        for (const time of [0, 16, 32]) await page.evaluate(time => window.tick(time), time)
        check(heard.map(([, text]) => text), 'the browser')
        const kind = text => heard.filter(h => h[1] === text).map(h => h[0])
        assert.deepEqual([kind('a warning'), kind('an error')], [['warning'], ['error']], 'each line once, with its level')
        const images = {browser: (await page.locator('canvas').screenshot()).toString('base64'), Linux: readFileSync(png).toString('base64')}
        for (const [where, image] of Object.entries(images)) {
            const same = await page.evaluate(async images => {
                const [a, b] = await Promise.all(images.map(async s => {
                    const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob())
                    const ctx = new OffscreenCanvas(1280, 720).getContext('2d')
                    ctx.drawImage(bitmap, 0, 0, 1280, 720)
                    return ctx.getImageData(0, 0, 1280, 720).data
                }))
                let same = 0
                for (let i = 0; i < a.length; i += 4) if ([0, 1, 2].every(j => Math.abs(a[i + j] - b[i + j]) <= 8)) same++
                return same / 921600
            }, [readFileSync('test/golden/first-use/scene.png').toString('base64'), image])
            console.log(where, 'equals Unity on', same)
            assert.ok(same >= 0.99, where + ' differs from the picture of Unity')
        }
    }, async page => {
        await hook(page)
        page.on('console', m => heard.push([m.type(), m.text()]))
    })
} finally { rmSync(root, {recursive: true, force: true}) }
