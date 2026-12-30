import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {player} from './enemies.mjs'

export function buildCases(module){
  const {e,run,tick}=player(module)
  const test=i=>run(i,e.builds)
  const got={}
  for(let i=0;i<3;i++)got['links'+i]=test(i).slice(0,2)
  const [id,initial]=test(3)
  assert.equal(initial,0)
  tick(3)
  const job=cancel=>run(cancel,(c,p,n)=>e.jobState(BigInt(id),c,p,n))
  got.async=job(false).slice(0,5)
  got.cancel=job(true).filter((_,i)=>[1,3,4].includes(i))
  for(let i=0;i<3;i++)got['shape'+i]=test(4+i).slice(0,7)
  const collected=test(7)
  for(let i=0;i<3;i++){
    const index=i*11
    got['collect'+i]=collected[index]
    if(!collected[index])continue
    got['src'+i+'Sphere']=collected.slice(index+1,index+6)
    got['src'+i+'Capsule']=collected.slice(index+6,index+11)
  }
  for(let i=0;i<2;i++) got['settings'+i]=test(8+i).slice(0,5)
  const tile=test(10)
  got.tiles=tile.slice(0,3)
  got.pose=tile.slice(3,6)
  got.profiles=test(11).slice(0,4)
  tick()
  got.profiles.push(test(12)[0])
  tick(60)
  got.custom=test(13).slice(0,2)
  console.log(got)
  const expected=JSON.parse(readFileSync('test/golden/navigation/builds/values.json'))
  assert.equal(tile[6],expected.valid)
  assert.equal(tile[7],1)
  assert.deepEqual(expected.invalid,['Step height should be less than agent height.\nClamping step height to 2.0 internally when baking.'])
  for(const [key,actual] of Object.entries(got)){
    const ref=expected[key]
    if(key.startsWith('shape')){
      assert.deepEqual(actual.slice(0,4),ref.slice(0,4).map(Number),key)
      for(let i=4;i<7;i++)assert.ok(Math.abs(actual[i]-ref[i])<.36,key+' '+i)
    } else assert.deepEqual(actual,Array.isArray(ref)?ref.map(Number):ref,key)
  }
}
