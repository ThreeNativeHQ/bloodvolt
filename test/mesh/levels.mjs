// Mesh levels (PRD-042) in the browser: the draws, the triangles and the vertex memory of each frame.
// test/mesh.mjs runs this as its part "levels".
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdtempSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

// window.gpu: the draws and triangles so far, and the bytes of the vertex buffers that live now.
// window.sizes(): the size of each of these buffers.
export function count(page) {
    return page.addInitScript(() => {
        const live = new Map()
        window.gpu = { draws: 0, triangles: 0, vertexBytes: 0 }
        window.sizes = () => [...live.values()]
        if (!window.GPUDevice) return
        const make = GPUDevice.prototype.createBuffer
        GPUDevice.prototype.createBuffer = function (d) {
            const buffer = make.call(this, d)
            // A buffer that a compute pass can write is not a vertex copy of a mesh.
            if (d.usage & GPUBufferUsage.VERTEX && !(d.usage & GPUBufferUsage.STORAGE)) {
                live.set(buffer, d.size)
                window.gpu.vertexBytes += d.size
            }
            return buffer
        }
        const destroy = GPUBuffer.prototype.destroy
        GPUBuffer.prototype.destroy = function () {
            window.gpu.vertexBytes -= live.get(this) ?? 0
            live.delete(this)
            return destroy.call(this)
        }
        for (const type of [GPURenderPassEncoder, GPURenderBundleEncoder]) for (const name of ['draw', 'drawIndexed']) {
            const real = type.prototype[name]
            type.prototype[name] = function (n, instances = 1, ...rest) {
                window.gpu.draws++
                window.gpu.triangles += (n / 3) * instances
                return real.call(this, n, instances, ...rest)
            }
        }
    })
}

// One frame of the game for each call: what that frame drew.
export function frames(page) {
    let frame = 0
    return async () => {
        const at = ++frame * 16
        return page.evaluate(async time => {
            const { draws, triangles } = window.gpu
            await window.tick(time)
            return { draws: window.gpu.draws - draws, triangles: window.gpu.triangles - triangles, vertexBytes: window.gpu.vertexBytes }
        }, at)
    }
}

// The triangles of the three levels of the sphere of test/mesh/levels/.
const FULL = 64 * 128 * 2, QUARTER = FULL / 16
// The vertex buffer of each level: position and normal, 24 bytes for each vertex.
const LEVELS = [65 * 129, 33 * 65, 17 * 33].map(v => v * 24)

async function crowd() {
    const root = mkdtempSync(join(tmpdir(), 'ua042-crowd-'))
    try {
        execFileSync(resolve('tools/web/build'), [resolve('test/mesh/levels')], { cwd: root, stdio: 'inherit' })
        await browser(join(root, 'dist'), async page => {
            await ready(page)
            const frame = frames(page)
            let at = 0
            // The last frame before the step of frame `n` of the game.
            const before = async n => { let last; while (at < n - 1) { last = await frame(); at++ } return last }
            const empty = await before(4)
            const one = await before(9)
            const buffers = async () => { const sizes = await page.evaluate(() => window.sizes()); return LEVELS.map(n => sizes.filter(s => s === n).length) }
            assert.deepEqual(await buffers(), [1, 0, 0], 'one copy has the vertex buffer of the mesh')
            const many = await before(15)
            // The one copy, and each level one time. Level 0 of a script is a part of the indices, so it has its own.
            assert.deepEqual(await buffers(), [2, 1, 1], 'each level one time')
            const first = one.vertexBytes - empty.vertexBytes, all = many.vertexBytes - one.vertexBytes
            // The frame without a mesh has the draws of the output pass.
            const draws = d => d.draws - empty.draws
            const triangles = d => d.triangles - empty.triangles
            console.log(`one copy: ${first} bytes of vertices; 500 copies with 3 levels: ${draws(many)} draws, ${triangles(many)} triangles, ${all} bytes more`)
            assert.ok(first > 0, 'the one copy has no vertex buffer')
            assert.equal(draws(many), 3, 'one draw for each level')
            assert.ok(all <= 2 * first, `500 copies need ${all} bytes of vertices, one copy needs ${first}`)
            assert.ok(triangles(many) < 500 * FULL / 2, `${triangles(many)} triangles: the far copies draw all of theirs`)
            const full = await before(20)
            assert.deepEqual([draws(full), triangles(full)], [1, 500 * FULL], 'forceMeshLod 0')
            const coarse = await before(25)
            assert.deepEqual([draws(coarse), triangles(coarse)], [1, 500 * QUARTER], 'forceMeshLod 2')
            assert.equal(triangles(await before(30)), 0, 'the levels keep the old vertices')
            const back = await before(35)
            assert.deepEqual([draws(back), triangles(back)], [3, triangles(many)], 'the vertices come back')
            const cut = await before(40)
            assert.deepEqual([draws(cut), triangles(cut)], [1, 500 * FULL / 2], 'the levels keep the old triangles')
            const plain = await before(45)
            console.log(`500 copies without instancing: ${draws(plain)} draws`)
            assert.equal(triangles(plain), triangles(many), 'without instancing')
            assert.ok(draws(plain) < 50, `${draws(plain)} draws without instancing`)
            const gone = await before(50)
            // The instance matrix buffers of Unity instancing stay. The geometry of each level goes.
            assert.ok(gone.vertexBytes < many.vertexBytes)
            const kept = await buffers()
            assert.deepEqual(kept, [1, 0, 0], `the levels stay after the last renderer: ${kept}`)
            console.log(`after the last copy: buffers of the vertices of each level: ${kept}`)
            const two = await before(56)
            assert.equal(triangles(two), FULL + QUARTER, 'two cameras with two levels')
            assert.equal(await page.locator('p').textContent(), '')
        }, async page => { await hook(page); await count(page) })
    } finally { rmSync(root, { recursive: true, force: true }) }
}

export async function levels() { await crowd() }
