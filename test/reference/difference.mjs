// Runs in a page. Compares two PNG files in base64: the share of equal pixels and the worst channel.
export async function difference(images) {
  const [a, b] = await Promise.all(images.map(async base64 => {
    const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + base64)).blob())
    const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')
    context.drawImage(bitmap, 0, 0)
    return context.getImageData(0, 0, bitmap.width, bitmap.height)
  }))
  if (a.width !== b.width || a.height !== b.height) throw Error('Sizes differ')
  let same = 0, covered = 0, worst = 0
  for (let i = 0; i < a.data.length; i += 4) {
    let delta = 0, background = 0
    for (let j = i; j < i + 4; j++) {
      delta = Math.max(delta, Math.abs(a.data[j] - b.data[j]))
      background = Math.max(background, Math.abs(b.data[j] - b.data[j % 4]))
    }
    worst = Math.max(worst, delta)
    if (delta <= 2) same++
    if (background > 2) covered++
  }
  const pixels = a.width * a.height
  return {within: same / pixels, differing: pixels - same, worst, covered: covered / pixels}
}
