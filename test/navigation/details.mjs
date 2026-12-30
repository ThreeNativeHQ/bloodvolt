import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {player} from './enemies.mjs'

export function detailCases(module){
  const got={}
  for(const stage of [0,1,5,9,10,11,12,13,14,15,16,17]){
    const {e,tick,run}=player(module)
    const test=i=>run(i,e.details)
    if(stage>=5)e.level(0)
    const v=test(stage)
    if(stage<2){
      got['width'+stage]=v.slice(0,2)
      tick(20)
      test(2)
      tick(20)
      const active=!!test(3)[0]
      const x=tick(420)[0]
      got['lost'+stage]=[active,x,!!test(4)[0]]
    }else if(stage===5){
      tick(5)
      const early=test(6)[1]
      tick(40)
      got.capsule=[early,...test(6).slice(0,4)].map(Boolean)
      test(7)
      tick(4)
      const small=test(6)[1]
      test(8)
      tick(4)
      const large=test(6)[1]
      tick(40)
      got.threshold=[small,large,test(6)[1]].map(Boolean)
    }else if(stage<11){
      let drift=0,x
      for(let j=0;j<60;j++){
        const p=tick()
        x=p[0]
        drift=Math.max(drift,Math.abs(p[2]))
      }
      got['horizon'+(stage-9)]=[drift,x]
    }else if(stage<13){
      let frames=0
      while(test(4)[1] && frames<120){tick();frames++}
      got['budget'+(stage-11)]=frames
    }else if(stage===13)got.detached=v.slice(0,2).map(Boolean)
    else if(stage<16)got['cost'+(stage-14)]=v[0]
    else {
      let drift=0,x
      for(let j=0;j<75;j++){
        const p=tick()
        x=p[0]
        drift=Math.max(drift,Math.abs(p[2]))
      }
      got['velocity'+(stage-16)]=[drift,x]
    }
  }
  console.log(got)
  const ref=JSON.parse(readFileSync('test/golden/navigation/details/values.json'))
  // A search iteration expands a polygon. The two bakers split this 100 m strip differently.
  for(const data of [got,ref]){
    assert.ok(data.width1[0]<data.width0[0]-1 && data.width0[1]===-1)
    assert.ok(data.budget0>10*data.budget1 && data.budget0<120)
    assert.ok(data.horizon1[0]>data.horizon0[0]+.1)
    assert.ok(data.velocity1[0]>data.velocity0[0]+.2)
    assert.ok(data.velocity1[1]<data.velocity0[1]-.5)
  }
  for(const [key,actual] of Object.entries(got)){
    if(key==="budget0")continue
    const list=v=>Array.isArray(v)?v:[v]
    list(actual).forEach((v,i)=>{
      const expected=list(ref[key])[i]
      if(typeof v==='boolean'||key.startsWith('budget'))assert.equal(v,expected,key)
      else assert.ok(Math.abs(v-expected)<(key==="width0" && i===0 ? .04*expected : .35),key+' '+v+' vs '+expected)
    })
  }
}
