import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {player} from './enemies.mjs'

export function trafficCases(module){
  const actual=[]
  for(let mode=0;mode<2;mode++){
    const {e,tick,run}=player(module)
    e.level(0)
    const goals=run(mode,e.traffic)
    let frame=0,gap=Infinity
    while(frame<600){
      const p=tick()
      frame++
      let arrived=true
      for(let i=0;i<20;i++){
        const x=p[3*i],z=p[3*i+2]
        if(Math.hypot(x-goals[2*i],z-goals[2*i+1])>.25)arrived=false
        for(let j=0;j<i;j++)gap=Math.min(gap,Math.hypot(x-p[3*j],z-p[3*j+2]))
      }
      if(arrived)break
    }
    actual.push([frame,gap])
  }
  console.log({traffic:actual})
  const {traffic0,traffic1}=JSON.parse(readFileSync('test/golden/navigation/traffic/values.json'))
  assert.ok(actual[0][1]<.5 && traffic0[1]<.5,'without avoidance the routes collide')
  assert.ok(actual[1][1]>=.95,'more than 5 cm overlap')
  assert.ok(actual[1][0]<600 && traffic1[0]<600 && Math.abs(actual[1][0]/traffic1[0]-1)<=.10,'arrival')
}
