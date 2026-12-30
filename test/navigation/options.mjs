import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {player} from './enemies.mjs'
export function optionCases(module){
  const got={}
  for(const stage of [0,1,2,3,5,6,8]){
    const {e,tick,run}=player(module)
    const test=i=>run(i,e.options)
    const v=test(stage)
    if(stage<2){
      got['preserve'+stage]=v.slice(0,2).map(Boolean)
      got['region'+stage]=!!v[2]
      got['height'+stage]=v[3]
    }else if(stage<4){
      tick(240)
      const [on,drop,jump]=test(4)
      got['type'+(stage-2)]=[!!on,drop?'LinkTypeDropDown':jump?'LinkTypeJumpAcross':'LinkTypeManual']
    }else if(stage<7){
      tick(40)
      got['up'+(stage-5)]=test(7)[0]
    }else{
      got.typed=v.slice(3,5).map(Boolean)
      got.render=[v[0],v[1]?'Mesh':'']
      got.invalid=v[2]?'PathInvalid':''
    }
  }
  console.log(got)
  const ref=JSON.parse(readFileSync('test/golden/navigation/options/values.json'))
  for(const [key,value] of Object.entries(got)){
    if(typeof value==='number')assert.ok(Math.abs(value-ref[key])<.12,key+' '+value+' vs '+ref[key])
    else assert.deepEqual(value,ref[key],key)
  }
}
