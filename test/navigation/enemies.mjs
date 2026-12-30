import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

export function player(module) {
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  const game=e.game(), ptr=e.blood_alloc(4096,16)
  const read=()=>new Float32Array(e.memory.buffer,ptr,80)
  function tick(n=1){
    for(let i=0;i<n;i++) e.tick(game,ptr,1024)
    return read()
  }
  function run(stage,fn=e.enemy){fn(stage,ptr,1024);return [...read()]}
  return {e,tick,run}
}

export function enemyCases(module){
  const got={}
  for(const stage of [0,2,3,4,6,7,8,9,10,11,12,13,18,19,20,21,22,24,25]){
    const {e,tick,run}=player(module)
    if(stage<10 || stage>=20)e.level(0)
    const start=run(stage)
    if(stage===0){
      got.create=start.slice(0,3).map(Boolean)
      got.remove=[!!start[3],start[4]]
      got.names=start.slice(6,6+start[5]).map(i=>['Walkable','Not Walkable','Jump'][i])
      tick(60)
      const v=run(1)
      got.turn=v.slice(0,7).map(Boolean)
      got.sample=[...v.slice(7,10).map(Boolean),v[10],!!v[11],v[12]]
    }else if(stage<=3){
      let max=-6,approach=0
      for(let i=0;i<210;i++){
        const x=tick()[0]
        max=Math.max(max,x)
        if(x<-.25)approach=run(23)[0]
      }
      got['brake'+(stage-2)]=[max,approach]
    }else if(stage===4){
      let x
      for(let i=0;i<15;i++){run(5);x=tick()[0]}
      got.manual=[x>-5,x< -4]
    }else if(stage<10 || stage>=18 && stage<23){
      let drift=0,clearance=10,p
      for(let i=0;i<(stage===18||stage===19?160:180);i++){
        p=tick()
        drift=Math.max(drift,Math.abs(p[2]))
        clearance=Math.min(clearance,Math.hypot(p[0]-p[3],p[2]-p[5]))
      }
      if(stage<10 || stage>=20) got['avoid'+(stage<10?stage-6:stage-16)]=[drift,clearance,p[0]]
      else got['height'+(stage-18)]=[drift,p[0],p[4]]
    }else if(stage===10){
      let next=false
      for(let i=0;i<240;i++){
        tick()
        const [valid,on]=run(14)
        next ||= !!valid
        if(on)break
      }
      const d=run(15)
      got.link=[!!start[0],next,...d.slice(0,6).map(Boolean),d[6],!!d[7]]
      got.toggle=d.slice(8,10).map(Boolean)
      tick(8)
      got.finish=run(16).slice(0,3).map(Boolean)
    }else if(stage===11)got.auto=tick(355)[0]>7
    else if(stage>=24){
      tick(20)
      const [stale]=run(26)
      tick(50)
      const [later,path,status,x]=run(27)
      got['stale'+(stage-24)]=[!!stale,!!later,!!path,status,x]
    }else{
      tick(180)
      run(17)
      const x=tick(300)[0]
      got['repath'+(stage-12)]=[x>2,x,!!run(23)[1]]
    }
  }
  console.log(got)
  const unity=JSON.parse(readFileSync('test/golden/navigation/enemies/values.json'))
  for(const [key,value] of Object.entries(unity)){
    const actual=got[key]
    const limits={avoid:[.21,.16,.7],height:[.35,1.1,.1],brake:[.05,.5],stale:[0,0,0,0,.1],repath:[0,.2,0]}
    const tolerance=limits[key.slice(0,-1)]
    if(!tolerance)assert.deepEqual(actual,value,key)
    else value.forEach((v,i)=>{
      if(tolerance[i])assert.ok(Math.abs(actual[i]-v)<=tolerance[i],key+'['+i+'] '+actual[i]+' vs '+v)
      else assert.equal(actual[i],v,key)
    })
  }
}
