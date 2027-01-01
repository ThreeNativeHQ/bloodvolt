// Compares a picture of this engine with the picture of the real API, box by box (PRD-037, AC-7).
import { readFileSync } from 'node:fs'

// near: the share of the pixels of a box within 8 levels. A pixel between two colors of the reference is not counted: where
// a soft edge falls differs between Chromium and Unity too.
// wrong: the pixels of a box that fit no neighbor in the other picture. A soft edge may fall one pixel aside, but a missing
// border, a square corner or another color has no such neighbor. A share alone misses them: they are few pixels.
// mixed: the reference mixes sRGB colors at its soft edges (a browser), and ours linear ones, which are lighter.
// sheet: reference, ours and the difference side by side, with the wrong pixels in red.
export async function compare(page, reference, ours, boxes, mixed = false) {
  const result = await page.evaluate(async ([a, b, boxes, mixed]) => {
    const load = async s => createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob(), { colorSpaceConversion: 'none' })
    const first = await load(a), second = await load(b), w = first.width, h = first.height
    if (second.width !== w || second.height !== h) throw Error(`${second.width}x${second.height}, expected ${w}x${h}`)
    const pixels = image => {
      const ctx = new OffscreenCanvas(w, h).getContext('2d', { willReadFrequently: true })
      ctx.drawImage(image, 0, 0)
      return ctx.getImageData(0, 0, w, h).data
    }
    const x = pixels(first), y = pixels(second)
    const light = v => v <= 10 ? v / 3294.6 : ((v / 255 + 0.055) / 1.055) ** 2.4, dark = v => v <= 0.0031308 ? v * 3294.6 : (1.055 * v ** (1 / 2.4) - 0.055) * 255
    const range = (from, px, py, c, r) => {
      let low = 255, high = 0
      for (let ny = Math.max(0, py - r); ny <= Math.min(h - 1, py + r); ny++) for (let nx = Math.max(0, px - r); nx <= Math.min(w - 1, px + r); nx++) {
        const v = from[(ny * w + nx) * 4 + c]
        if (v < low) low = v
        if (v > high) high = v
      }
      return [low, high]
    }
    const far = new Uint8Array(w * h), edge = new Uint8Array(w * h), wrong = new Uint8Array(w * h), diff = new ImageData(w, h)
    // True when a color of `from` is outside the colors around the same place in `to`.
    const alone = (from, to, px, py) => {
      for (let c = 0; c < 3; c++) {
        let [low, high] = range(to, px, py, c, 1)
        if (mixed) {
          // The same mix of the two colors around (a thin curved border has its full color only some pixels away), in the other kind of light.
          const [l, t] = range(x, px, py, c, 4).concat(range(y, px, py, c, 4)).reduce(([a, b], v) => [Math.min(a, v), Math.max(b, v)], [255, 0])
          // Chromium also covers less of a pixel with a thin curved line than Unity and this engine do: up to 0.3.
          const more = edge[py * w + px] * 0.3
          if (to === x && t > l) high = dark(light(l) + (light(t) - light(l)) * Math.min(1, (high - l) / (t - l) + more))
          if (to === y && t > l) low = l + (t - l) * Math.max(0, (light(low) - light(l)) / (light(t) - light(l)) - more)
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
        edge[i] = [0, 1, 2].some(c => { const [low, high] = range(x, px, py, c, 1); return high - low > 8 })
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
          same += far[i] && !edge[i] ? 0 : 1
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
  }, [reference.toString('base64'), ours.toString('base64'), boxes, mixed])
  const failed = Object.entries(result.found).filter(([, box]) => box.near < 0.99 || box.wrong > 0).map(([path]) => path)
  return { boxes: result.found, failed, sheet: Buffer.from(result.sheet, 'base64') }
}

export const golden = screen => readFileSync(`test/golden/ui/${screen}.png`)
export const goldenBoxes = (screen, size) => JSON.parse(readFileSync('test/golden/ui/tailwind.json', 'utf8'))[screen][size]

// The ink of each text: its bounds in pixels and its amount, the sum of how much of each pixel the letters cover. `linear`
// is true for a picture that mixes linear colors. texts: path to the color of the text.
export const ink = (page, plain, text, boxes, texts, linear) => page.evaluate(async ([a, b, boxes, texts, linear]) => {
  const pixels = async s => {
    const image = await createImageBitmap(await (await fetch('data:image/png;base64,' + s)).blob(), { colorSpaceConversion: 'none' })
    const ctx = new OffscreenCanvas(image.width, image.height).getContext('2d', { willReadFrequently: true })
    ctx.drawImage(image, 0, 0)
    return ctx.getImageData(0, 0, image.width, image.height)
  }
  const under = await pixels(a), over = await pixels(b), w = under.width, h = under.height
  const light = v => linear ? (v <= 10 ? v / 255 / 12.92 : ((v / 255 + 0.055) / 1.055) ** 2.4) : v / 255
  return Object.fromEntries(Object.entries(texts).map(([path, color]) => {
    const [left, top, width, height] = boxes[path]
    let amount = 0, full = 0, bounds = [w, h, 0, 0]
    for (let y = Math.max(0, Math.floor(top)); y < Math.min(h, top + height); y++) for (let x = Math.max(0, Math.floor(left)); x < Math.min(w, left + width); x++) {
      const k = (y * w + x) * 4
      // The channel with the most room between the text and what is under it.
      let c = 0
      for (let i = 1; i < 3; i++) if (Math.abs(color[i] - under.data[k + i]) > Math.abs(color[c] - under.data[k + c])) c = i
      if (Math.abs(color[c] - under.data[k + c]) < 32) continue // white on white
      const part = (light(over.data[k + c]) - light(under.data[k + c])) / (light(color[c]) - light(under.data[k + c]))
      amount += part
      full += part > 0.9
      if (part > 0.3) bounds = [Math.min(bounds[0], x), Math.min(bounds[1], y), Math.max(bounds[2], x + 1), Math.max(bounds[3], y + 1)]
    }
    return [path, { amount, full, bounds }]
  }))
}, [plain.toString('base64'), text.toString('base64'), boxes, texts, linear])
