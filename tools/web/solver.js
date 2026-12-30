// One instance per worker, with a private stack and a shared C heap.
function instance(module, memory) {
  // No filesystem, OS threads or wall clock in the solver.
  const badFd = () => 8
  const wasi = {
    fd_close:badFd, fd_fdstat_get:badFd, fd_prestat_get:badFd,
    fd_prestat_dir_name:badFd, fd_seek:badFd, fd_write:badFd,
    proc_exit(code) { throw Error('Solver exited with ' + code) }
  }
  return new WebAssembly.Instance(module, {
    env:{memory}, wasi_snapshot_preview1:wasi, wasi:{'thread-spawn':() => -1}
  }).exports
}

export async function instantiate(app) {
  const imports = WebAssembly.Module.imports(app)
  if (imports.some(entry => entry.module !== 'solver')) throw Error('Unexpected Wasm import')
  if (!imports.length) return (await WebAssembly.instantiate(app)).exports
  const module = await WebAssembly.compileStreaming(fetch('./solver.wasm'))
  const memory = new WebAssembly.Memory({initial:1024, maximum:32768, shared:true})
  const s = instance(module, memory)
  s.__wasm_call_ctors()
  const count = crossOriginIsolated ? Math.max(1, Math.min(8, navigator.hardwareConcurrency >> 1)) : 1
  const signal = s.init(count)
  await Promise.all(Array.from({length:count-1}, () => new Promise((resolve,reject) => {
    const worker = new Worker(new URL('./helper.js',import.meta.url), {type:'module'})
    worker.onmessage = resolve
    worker.onerror = reject
    const stack = s.malloc(1<<20)
    if (!stack) throw Error('Solver stack allocation failed')
    worker.postMessage({module,memory,signal,stack:stack+(1<<20)})
  })))

  let game, local, shared, events=0, capacity=0, pending=0
  const buffers = [], sizes = []
  function reserve(i,n) {
    if (n > (sizes[i] ?? 0)) {
      s.free(buffers[i] ?? 0)
      buffers[i] = s.malloc(n)
      if (!buffers[i]) throw Error('Solver allocation failed')
      sizes[i] = n
    }
    return buffers[i] ?? 0
  }
  function views() {
    if (local?.buffer !== game.memory.buffer) local = new Uint8Array(game.memory.buffer)
    if (shared?.buffer !== memory.buffer) shared = new Uint8Array(memory.buffer)
  }
  // Reuse the views of the packed rows, especially the 300 agent reads
  // from the same scratch address. A heap growth invalidates the view.
  const reads = [], writes = []
  function span(cache,slot,bytes,at,n) {
    const v = cache[slot]
    if (v?.buffer === bytes.buffer && v.byteOffset === at && v.byteLength === n) return v
    return cache[slot] = new Uint8Array(bytes.buffer,at,n)
  }
  function input(slot,p,n) {
    if (!n) return 0
    const at = reserve(slot,n)
    views()
    shared.set(span(reads,slot,local,Number(p),n),at)
    return at
  }
  function output(p,at,n,slot=0) {
    if (!n) return
    views()
    local.set(span(writes,slot,shared,at,n),Number(p))
  }
  // Both path calls place the polygon corridor after the 1024 corners
  // and the query filter, at word 3112 of navScratch().
  function path(out,at,n) {
    output(out,at,Math.abs(n)*12)
    const offset=3112*4
    const polys=new Uint32Array(memory.buffer,at+offset,1)[0]
    output(Number(out)+offset,at+offset,4+polys*4)
  }
  const solver = {
    nav_step:s.nav_step,
    nav_free:s.nav_free,
    nav_build(b,v,count,i,n,a,volumes,m) {
      return s.nav_build(BigInt(input(0,b,64)),BigInt(input(1,v,count*12)),count,
        BigInt(input(2,i,n*12)),n,BigInt(input(3,a,n*4)),BigInt(input(4,volumes,m*56)),m)
    },
    nav_query(id,kind,mask,p,out) {
      const at=reserve(1,kind ? 28 : 4140*4)
      const r=s.nav_query(id,kind,mask,BigInt(input(0,p,156)),BigInt(at))
      if (r && !kind) path(out,at,r)
      else if (r) output(out,at,28)
      return r
    },
    nav_obstacle(id,old,shape,p) {
      return s.nav_obstacle(id,old,shape,p ? BigInt(input(0,p,shape===2 ? 32 : shape ? 28 : 20)) : 0n)
    },
    nav_link(id,key,p,area,both) {
      return s.nav_link(id,key,p ? BigInt(input(0,p,32)) : 0n,area,both)
    },
    nav_agent(id,slot,cmd,p) {
      const at=reserve(0,4140*4)
      if (cmd===0) input(0,p,180)
      if (cmd===1 || cmd===5) input(0,p,12)
      if (cmd===9) {
        const n=new Float32Array(game.memory.buffer,Number(p)+12,1)[0]
        if (!(n>0 && n<=256)) return 0
        input(0,p,20+n*4)
      }
      if (cmd===10) input(0,p,4)
      if (cmd===11) {
        views()
        shared.set(local.subarray(Number(p)+4096,Number(p)+4104),at+4096)
      }
      const r=s.nav_agent(id,slot,cmd,BigInt(at))
      if (r>=0 && cmd===2) output(p,at,60,1)
      if (r>0 && (cmd===6 || cmd===7)) output(p,at,28)
      if (r>0 && cmd===11) output(p,at,20)
      if (r>0 && cmd===12) path(p,at,r)
      return r
    },
    nav_triangles(id,v,a) {
      const n=s.nav_triangles(id,0n,0n)
      if (!v || !n) return n
      const vertices=reserve(0,n*36), areas=reserve(1,n*4)
      s.nav_triangles(id,BigInt(vertices),BigInt(areas))
      output(v,vertices,n*36)
      output(a,areas,n*4)
      return n
    },
    physics_step(b,n,f,m,j,k,i,l,dt,t,passes) {
      const bp=input(0,b,Number(n)*80), fp=input(1,f,Number(m)*104)
      const jp=input(2,j,Number(k)*152), ip=input(3,i,Number(l)*8)
      const r=s.physics_step(BigInt(bp),n,BigInt(fp),m,BigInt(jp),k,BigInt(ip),l,dt,t,passes)
      if (dt) {
        output(b,bp,Number(n)*80)
        output(j,jp,Number(k)*152,2)
        pending=Number(r)*92
      }
      return r
    },
    physics_contacts() {
      const at=s.physics_contacts()
      if (pending>capacity) {
        if (events) game.blood_free(events,capacity)
        events=game.blood_alloc(pending,16)
        if (!events) throw Error('Contact allocation failed')
        capacity=pending
      }
      output(events,Number(at),pending,3)
      return BigInt(events)
    },
    physics_query(i,o,n) {
      const hits=reserve(1,Number(n)*36)
      const r=s.physics_query(BigInt(input(0,i,84)),BigInt(hits),n)
      output(o,hits,r*36,4)
      return r
    },
    physics_height(p,n,c,r,x,y,z) { return s.physics_height(input(0,p,n*4),n,c,r,x,y,z) },
    physics_bake(p,n,i,m,c,o) {
      const points=input(0,p,Number(n)*12)
      const indices=c ? 0 : input(1,i,Number(m)*4)
      return s.physics_bake(BigInt(points),n,BigInt(indices),m,c,o)
    }
  }
  game=(await WebAssembly.instantiate(app,{solver})).exports
  return game
}

export function work({module,memory,signal,stack}) {
  const s=instance(module,memory)
  s.__stack_pointer.value=stack
  const word=new Int32Array(memory.buffer,signal,1)
  postMessage('ready')
  for (;;) Atomics.wait(word,0,s.drain())
}
