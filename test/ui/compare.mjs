// Compares a picture of this engine with the picture of the real API, box by box (PRD-037, AC-7).
import { readFileSync } from 'node:fs'

// near: the share of the pixels of a box within 8 levels.
// wrong: the pixels of a box that fit no neighbor in the other picture. A soft edge may fall one pixel aside, but a missing
// border, a square corner or another color has no such neighbor. A share alone misses them: they are few pixels.
// sheet: reference, ours and the difference side by side, with the wrong pixels in red.
export async function compare(page, reference, ours, boxes) {
  const result = await page.evaluate(async ([a, b, boxes]) => {
    const load = async s => createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob(), { colorSpaceConversion: 'none' })
    const first = await load(a), second = await load(b), w = first.width, h = first.height
    if (second.width !== w || second.height !== h) throw Error(`${second.width}x${second.height}, expected ${w}x${h}`)
    const pixels = image => {
      const ctx = new OffscreenCanvas(w, h).getContext('2d', { willReadFrequently: true })
      ctx.drawImage(image, 0, 0)
      return ctx.getImageData(0, 0, w, h).data
    }
    const x = pixels(first), y = pixels(second)
    const far = new Uint8Array(w * h), wrong = new Uint8Array(w * h), diff = new ImageData(w, h)
    // True when a color of `from` is outside the colors around the same place in `to`.
    const alone = (from, to, px, py) => {
      for (let c = 0; c < 3; c++) {
        let low = 255, high = 0
        for (let ny = Math.max(0, py - 1); ny <= Math.min(h - 1, py + 1); ny++) for (let nx = Math.max(0, px - 1); nx <= Math.min(w - 1, px + 1); nx++) {
          const v = to[(ny * w + nx) * 4 + c]
          if (v < low) low = v
          if (v > high) high = v
        }
        const v = from[(py * w + px) * 4 + c]
        if (v < low - 8 || v > high + 8) return true
      }
      return false
    }
    for (let py = 0; py < h; py++) for (let px = 0; px < w; px++) {
      const i = py * w + px, k = i * 4, d = [0, 1, 2].map(c => Math.abs(x[k + c] - y[k + c]))
      if (Math.max(...d) > 8) {
        far[i] = 1
        if (alone(x, y, px, py) || alone(y, x, px, py)) wrong[i] = 1
      }
      diff.data.set(wrong[i] ? [255, 0, 0, 255] : [...d.map(v => Math.min(255, v * 8)), 255], k)
    }
    const found = {}
    for (const [path, [left, top, width, height]] of Object.entries(boxes)) {
      let count = 0, same = 0, bad = 0
      for (let py = Math.max(0, Math.round(top)); py < Math.min(h, Math.round(top + height)); py++)
        for (let px = Math.max(0, Math.round(left)); px < Math.min(w, Math.round(left + width)); px++) {
          const i = py * w + px
          count++
          same += 1 - far[i]
          bad += wrong[i]
        }
      if (count) found[path] = { near: same / count, wrong: bad }
    }
    const ctx = new OffscreenCanvas(w * 3 + 32, h + 40).getContext('2d')
    ctx.fillStyle = '#fff'
    ctx.fillRect(0, 0, ctx.canvas.width, ctx.canvas.height)
    ctx.fillStyle = '#000'
    ctx.font = '24px sans-serif'
    const scratch = new OffscreenCanvas(w, h)
    scratch.getContext('2d').putImageData(diff, 0, 0)
    for (const [i, [name, image]] of [['reference', first], ['ours', second], ['difference x8, red: wrong', scratch]].entries()) {
      ctx.fillText(name, i * (w + 16) + 4, 28)
      ctx.drawImage(image, i * (w + 16), 40)
    }
    const bytes = new Uint8Array(await (await ctx.canvas.convertToBlob()).arrayBuffer())
    let sheet = ''
    for (let i = 0; i < bytes.length; i += 32768) sheet += String.fromCharCode(...bytes.subarray(i, i + 32768))
    return { found, sheet: btoa(sheet) }
  }, [reference.toString('base64'), ours.toString('base64'), boxes])
  const failed = Object.entries(result.found).filter(([, box]) => box.near < 0.99 || box.wrong > 0).map(([path]) => path)
  return { boxes: result.found, failed, sheet: Buffer.from(result.sheet, 'base64') }
}

export const golden = screen => readFileSync(`test/golden/ui/${screen}.png`)
export const goldenBoxes = (screen, size) => JSON.parse(readFileSync('test/golden/ui/tailwind.json', 'utf8'))[screen][size]
