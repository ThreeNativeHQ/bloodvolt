import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {player} from './enemies.mjs'

const golden=JSON.parse(readFileSync('test/golden/navigation/members/values.json'))

export function memberCases(module){
  const {e,run}=player(module)
  const test=stage=>run(stage,e.members)
  const near=(got,want,allow,what)=>assert.ok(Math.abs(got-want)<=allow,`${what}: got ${got} want ${want}`)
  const values=test(0)
  assert.deepEqual(values.slice(0,9),golden['enum.NavMeshBuildDebugFlags'].map(r=>r[1]),'NavMeshBuildDebugFlags')
  assert.deepEqual(values.slice(9,15),golden['enum.NavMeshBuildSourceShape'].map(r=>r[1]),'NavMeshBuildSourceShape')
  assert.deepEqual(values.slice(15,19),golden.defaults,'defaults')
  assert.equal(values[19],127,'debug flags set and read back')
  const terrain=test(1)
  assert.deepEqual([terrain[0],terrain.slice(1,4)],golden.terrainDefaults,'terrain defaults')
  assert.deepEqual([terrain[4],terrain.slice(5,8),terrain[8]],golden.terrainSet,'terrain set')
  for(const [stage,key] of [[2,'bake0'],[3,'bake0debug'],[4,'bake1'],[5,'bake4'],[6,'bake0']]){
    const got=test(stage), ref=golden[key]
    assert.deepEqual([got[0],got[2]],[ref[0],ref[2]],key+' statuses')
    near(got[1],ref[1],0.05,key+' path')
    near(got[3],ref[3],0.05,key+' flat path')
    assert.ok(got[4]>0 && got[5]===got[4] && got[5]%3===0,key+' triangles')
    golden.terrainSamples.forEach((row,i)=>{
      assert.equal(!!got[6+i],row[1],`${key} sample ${i} hit`)
      for(let k=0;k<3;k++) near(got[12+i*3+k],row[2][k],0.1,`${key} sample ${i}[${k}]`)
    })
    for(let k=0;k<3;k++){
      near(got[30+k],golden.terrainBounds[0][k],0.01,`${key} bounds center ${k}`)
      near(got[33+k],golden.terrainBounds[1][k],0.01,`${key} bounds size ${k}`)
    }
    assert.equal(got[36],1,key+' worker threads')
  }
  const oneThread=test(7)
  assert.equal(oneThread[0],1,'maxJobWorkers 1 built on one thread')
  assert.ok(oneThread[1]>0,'maxJobWorkers 1 built triangles')
  const fourThreads=test(8)
  assert.ok(fourThreads[0]>=1 && fourThreads[0]<=4,'maxJobWorkers 4 thread limit '+fourThreads[0])
  assert.ok(fourThreads[1]>0,'maxJobWorkers 4 built triangles')
}
