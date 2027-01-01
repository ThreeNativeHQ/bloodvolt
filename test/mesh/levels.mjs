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
export function count(page) {
    return page.addInitScript(() => {
        window.gpu = { draws: 0, triangles: 0, vertexBytes: 0 }
        if (!window.GPUDevice) return
        const live = new Map()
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

const FULL = 64 * 128 * 2

async function crowd() {
    const root = mkdtempSync(join(tmpdir(), 'ua042-crowd-'))
    try {
        execFileSync(resolve('tools/web/build'), [resolve('test/mesh/levels')], { cwd: root, stdio: 'inherit' })
        await browser(join(root, 'dist'), async page => {
            await ready(page)
            const frame = frames(page)
            const until = async n => { let last; while (n-- > 0) last = await frame(); return last }
            const empty = await until(3)
            const one = await until(5)
            const many = await until(6)
            const first = one.vertexBytes - empty.vertexBytes, all = many.vertexBytes - one.vertexBytes
            // The frame without a mesh has the draws of the output pass.
            const draws = many.draws - empty.draws
            console.log(`one copy: ${first} bytes of vertices; 500 copies with 3 levels: ${draws} draws, ${many.triangles} triangles, ${all} bytes more`)
            assert.ok(first > 0, 'the one copy has no vertex buffer')
            assert.ok(draws <= 3, `${draws} draws for 3 levels`)
            assert.ok(all <= 2 * first, `500 copies need ${all} bytes of vertices, one copy needs ${first}`)
            assert.ok(many.triangles < 500 * FULL / 2, `${many.triangles} triangles: the far copies draw all of theirs`)
        }, async page => { await hook(page); await count(page) })
    } finally { rmSync(root, { recursive: true, force: true }) }
}

export async function levels() { await crowd() }
