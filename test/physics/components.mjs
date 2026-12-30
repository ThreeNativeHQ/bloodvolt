import assert from 'node:assert/strict'
export function components(module,golden){
  function call(name,arg){
    const e=new WebAssembly.Instance(module).exports
    e.__wasm_call_ctors()
    const at=e.blood_alloc(80000,16)
    const n=e[name](...arg,at,20000)
    return [new Float32Array(e.memory.buffer,at,20000),Number(n)]
  }
  function compare(a,keys){
    let i=0
    for(const key of keys)for(const v of [golden[key]].flat(Infinity)){
      const x=v==='UseGlobal'?1:Number(v)
      assert.ok(Math.abs(a[i]-x)<=1e-6+1e-5*Math.abs(x),key+'['+i+'] '+a[i]+' vs '+x)
      i++
    }
  }
  assert.deepEqual([...call('components',[2])[0].slice(0,2)],[1,1],'kinematic capsule after creation and movement')
  compare(call('components',[0])[0],['controller','controllerHit'])
  compare(call('components',[1])[0],['closest','ray','line','penetration','ignore','layers','sweep','point','forces','sleep','wake','scene','wheel','layersConst','queryDefaults'])
  for(let i=0;i<20;i++){
    const [row,n]=call('events',[i])
    assert.deepEqual([...row.slice(0,n)],golden['events'+i], 'events'+i)
    if(i===0)compare(row.slice(32),['collision','velocity','articulationPair'])
  }
  compare(call('more',[])[0],['queryArgs','empty','geometry','material','hitExtra','scope','reset','explosion','stages','move1','move2'])
  compare(call("fixed",[])[0],["loop"])
  const [surface]=call('surface',[])
  compare(surface,['disposed','constructed','interpolate','resetPose','release','rebuild','callbacks','ccdEvent','articulation'])
  assert.equal(surface[31],Number(golden.integration[2]))
  const [constraints]=call('constraints',[])
  golden.constraints.forEach((y,i)=>assert.ok(Math.abs(y-constraints[i])<.01,'constraint '+i+' '+constraints[i]+' vs '+y))
  compare(call('forms',[])[0],['world','local','mask','stageOptions'])
  const [rag]=call('rag',[])
  compare(rag.slice(18012),['articulationJoint'])
  for(const step of [500,2000])assert.deepEqual([...rag.slice((step-500)*12,(step-500)*12+3)],golden['rag'+step].slice(0,3).map(Number))
  for(let i=1;i<=1500;i++)assert.deepEqual(rag.subarray(i*12,i*12+12),rag.subarray(0,12))
  console.log('Controller, body, scene, 20 event traces and 30 s ragdoll rest passed')
}
