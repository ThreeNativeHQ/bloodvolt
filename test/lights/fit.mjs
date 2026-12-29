import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

const rows=JSON.parse(readFileSync('test/golden/lights/values.json'))
const srgb=x=>255*(x<=.0031308?12.92*x:1.055*x**(1/2.4)-.055)
const linear=x=>x<=.04045?x/12.92:((x+.055)/1.055)**2.4
let falloff=0,peak=0
for(const type of ['Point','Spot']){
  assert.equal(rows[type].length,51)
  rows[type].forEach((value,i)=>{
    const r=type==='Point'?(Math.max(.01,.1*i)/5)**2:.04
    const u=type==='Point'?0:Math.tan(i*.65*Math.PI/180)/Math.tan(Math.PI/6)
    const cookie=Math.max(0,Math.min(1,1.064-.17*u,3.347-3.825*u))
    const expected=rows.direct*cookie*Math.min(1,(1-r)/.36)/(1+25*Math.max(0,r-1/2048))
    falloff=Math.max(falloff,Math.abs(srgb(expected)-srgb(value)))
  })
}
for(const angle of [0,30,60]){
  const grazing=(1-Math.cos(angle*Math.PI/180))**5
  for(let i=0;i<25;i++){
    const m=linear(i%5/4),smooth=Math.floor(i/5)/4
    const f0=.04+.96*m
    const ambient=linear(.5)*(1-f0)
    const reflection=(f0+(Math.min(1,f0+smooth)-f0)*grazing)/(1+Math.max(.002,(1-smooth)**2)**2)
    peak=Math.max(peak,Math.abs(ambient-rows['ambient'+angle][i]),Math.abs(reflection-rows['reflection'+angle][i]))
  }
}
console.log({falloff,peak})
assert.ok(falloff<=2 && peak<.0002)
