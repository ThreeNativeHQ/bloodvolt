// Independent double precision check of the model against the linear float target.
import {readFileSync} from 'node:fs'
import assert from 'node:assert/strict'

const rows=JSON.parse(readFileSync('test/golden/render/brdf/values.json'))
function direct(view,light,smoothness,metallic){
  const cos=deg=>Math.cos(deg*Math.PI/180)
  const nv=cos(view),nl=cos(light),nh=cos((view+light)/2),lh=cos((view-light)/2)
  const p=1-smoothness,a=Math.max(.002,p*p)
  const f0=.04+.96*metallic
  const k=2*lh*lh*p-.5
  const scatter=x=>1+k*(1-x)**5
  const diffuse=(1-f0)*scatter(nl)*scatter(nv)
  const fresnel=f0+(1-f0)*(1-lh)**5
  const ggx=a*a/(((a*a-1)*nh*nh+1)**2+1e-7)
  const visibility=.5/(nl*(nv*(1-a)+a)+nv*(nl*(1-a)+a)+1e-5)
  return nl*(diffuse+ggx*visibility*fresnel)
}
let raw=0,linear=0,count=0,peak=0
for(const [angles,row] of Object.entries(rows)){
  const [v,l]=angles.split(',').map(Number)
  row.forEach((value,i)=>{
    const m=(i%5)/4,s=Math.floor(i/5)/4
    const error=x=>Math.abs(direct(v,l,s,x)-value)
    raw+=error(m)
    const delta=error(m<=.04045?m/12.92:((m+.055)/1.055)**2.4)
    linear+=delta
    peak=Math.max(peak,delta/Math.max(1,value))
    count++
  })
}
assert.equal(count,375)
console.log({count,rawMAE:raw/count,linearMAE:linear/count,peak})
assert.ok(linear<raw && peak<.0002)
