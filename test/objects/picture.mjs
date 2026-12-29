import assert from 'node:assert/strict'
import { execFileSync, spawnSync, spawn } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { browser } from '../reference/browser.mjs'
import { hook, ready } from '../reference/gpu.mjs'

import {once} from "node:events"
let lock
const root = mkdtempSync(join(tmpdir(), 'ua003-cubes-')), png = join(root, 'linux.png')
try {
  execFileSync(resolve('tools/web/build'), [resolve('test/objects/cubes')], { cwd: root, stdio: 'inherit' })
  execFileSync('tools/native/build', ['test/objects/cubes', join(root, 'linux')], { stdio: 'inherit' })
  lock=spawn("flock",["-s","/tmp/threeblood-gpu.lock","sh","-c","echo ready; cat >/dev/null"])
  await once(lock.stdout,"data")
  const run = spawnSync(join(root, 'linux/threeblood-host'), [join(root, 'linux/app.so')], { encoding: 'utf8', timeout: 60000,
    env: { ...process.env, STRESS_MODE: 'capture', STRESS_FREEZE: '1', STRESS_FRAMES: '3', STRESS_OUT: png } })
  assert.equal(run.status, 0, run.stderr)
  await browser(join(root, 'dist'), async page => {
    await ready(page)
    for (const time of [0, 16, 32]) await page.evaluate(time => window.tick(time), time)
    const web = (await page.locator('canvas').screenshot()).toString('base64')
    const reference=readFileSync('test/golden/objects/cubes.png').toString('base64')
    for(const [name,image] of [['browser',web],['Linux',readFileSync(png).toString('base64')]]){
      const match=await page.evaluate(async ([a,b])=>{
        async function pixels(s){
          const bitmap=await createImageBitmap(await (await fetch('data:image/png;base64,'+s)).blob())
          const ctx=new OffscreenCanvas(640,360).getContext('2d')
          const width=bitmap.height*640/360
          ctx.drawImage(bitmap,(bitmap.width-width)/2,0,width,bitmap.height,0,0,640,360)
          return ctx.getImageData(0,0,640,360).data
        }
        const x=await pixels(a),y=await pixels(b)
        let same=0
        for(let i=0;i<x.length;i+=4)if([0,1,2].every(j=>Math.abs(x[i+j]-y[i+j])<=8))same++
        return same/(640*360)
      },[reference,image])
      console.log(name,match)
      assert.ok(match>=.99)
    }
  },hook)
}finally{lock?.stdin.end();rmSync(root,{recursive:true,force:true})}
