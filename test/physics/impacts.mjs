import assert from 'node:assert/strict'
export function impacts(module,golden,replay){
  const e=new WebAssembly.Instance(module).exports
  e.__wasm_call_ctors()
  const ptr=e.blood_alloc(319*4,16)
  e.impacts()
  const errors={}, ramp={}
  function check(key,x,limit){
    if(['angle2','distance2','rest2'].includes(key))ramp[key]=Math.max(ramp[key]||0,x)
    if(!(x<=limit))errors[key]=Math.max(errors[key]||0,x)
  }
  for(let t=1;t<=500;t++){
    e.step()
    const ref=golden['impact'+t]
    if(!ref)continue
    e.poses(ptr,319)
    const data=new Float32Array(e.memory.buffer,ptr,319)
    replay.push(Buffer.from(data.slice(22,33).buffer))
    let fallen=0
    for(let i=0;i<29;i++){
      const [p,q,w]=ref[i], a=data.subarray(i*11,i*11+11)
      const distance=Math.hypot(...p.map((x,j)=>x-a[j]))
      const angle=2*Math.acos(Math.min(1,Math.abs(q.reduce((s,x,j)=>s+x*a[j+3],0))))*180/Math.PI
      const early=(steps,d,r)=>{if(t<=steps){check('distance'+i,distance,d);check('angle'+i,angle,r)}}
      if(i<2)early(16,.06,10)
      if(i===2)early(20,.1,5)
      if(i===3||i===4)early(12,.1,15)
      if(i===3&&t===12)check('spin direction',Math.abs(Math.sign(w[1])-Math.sign(a[8])),0)
      if(i===9||i===10)early(8,.1,15)
      if(i>=5&&i<9&&t===250)w.forEach((x,j)=>check('spin'+i,Math.abs(x-a[7+j]),.01))
      if(t!==500)continue
      if(i<4||i>=9)check('awake'+i,1-a[10],0)
      if(i<2){
        check('height'+i,Math.abs(p[1]-a[1]),.02)
        check('drift'+i,Math.hypot(p[0]-a[0],p[2]-a[2]),1)
        const [x,y,z,w]=a.subarray(3,7)
        const up=Math.max(Math.abs(2*(x*y+w*z)),Math.abs(1-2*(x*x+z*z)),Math.abs(2*(y*z-w*x)))
        check('tilt'+i,Math.acos(Math.min(1,up))*180/Math.PI,3)
      }
      if(i===2||i===3){check('rest'+i,distance,i===2?.3:.5);check('orientation'+i,angle,i===2?5:30)}
      if(i>=9&&a[1]<.5)fallen++
      if(i===28)check('last',Math.abs(p[1]-a[1]),.1)
    }
    if(t===500)check('fallen',Math.abs(fallen-ref.slice(9).filter(([p])=>p[1]<.5).length),0)
  }
  console.log({ramp})
  assert.deepEqual(errors,{})
}
