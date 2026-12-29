import ctypes as C
from pathlib import Path
from statistics import median
from subprocess import run
from sys import argv
from time import perf_counter_ns

work = Path(argv[1])
lib = C.CDLL(str(work / 'speed.so'))
u = C.c_uint64
for name, result, args in [
    ('direct',None,[u]), ('offsets',None,[u]), ('advance',None,[u]), ('draw',None,[u]), ('submit',C.c_uint32,[u]),
    ('start',u,[C.c_char_p,u]), ('frame',C.c_float,[u]), ('data',u,[u]),
    ('bytes',u,[u]), ('sample',C.c_double,[u,C.c_double,u])
]:
    f = getattr(lib,name)
    f.restype, f.argtypes = result, args
model = Path('.tools/threeblood/examples/stress/assets/mannequin.glb').read_bytes()
crowd = lib.start(model,len(model))
assert crowd
print('ThreeBlood key bytes',lib.bytes(crowd),flush=True)
out = (C.c_double * (65*12)).from_address(lib.data(crowd))
def pose(time):
    lib.sample(crowd,time,1)
    return (C.c_float * len(out))(*out)

def bench(name, call):
    for i in range(80):
        call(i)
    samples = []
    for i in range(360):
        before = perf_counter_ns()
        call(i)
        samples.append((perf_counter_ns()-before)/1000000)
    print(name,'ms median',median(samples),'p95',sorted(samples)[341],flush=True)

triangles=lib.frame(crowd)
print("triangles",triangles,flush=True)
assert triangles>0
keys = b''.join(bytes(pose(i/30)) for i in range(41))
encoded = run([str(work/'pack')],input=keys,capture_output=True,check=True).stdout
(work/'clip.bin').write_bytes(encoded)
acl = C.CDLL(str(work/'acl.so'))
acl.input_ptr.restype = C.c_void_p
acl.output_ptr.restype = C.POINTER(C.c_float)
acl.decompress.argtypes = [C.c_float,C.c_int]
acl.decompress.restype = C.c_float
C.memmove(acl.input_ptr(),encoded,len(encoded))
actual = acl.output_ptr()
def error(t):
    ref = pose(t)
    acl.decompress(t,1)
    worst = 0
    for i in range(0,len(out),12):
        sign = -1 if sum(actual[i+j]*ref[i+j] for j in range(4))<0 else 1
        worst=max(worst,*(abs(actual[i+j]-(sign if j<4 else 1)*ref[i+j]) for j in range(12) if j not in (7,11)))
    return worst
print('ACL bytes',len(encoded),'max local TRS error',max(error(i/120) for i in range(161)),flush=True)
bench('Linux bare mixers',lambda i:lib.direct(crowd))
lib.offsets(crowd)
bench('Linux staggered mixers',lambda i:lib.direct(crowd))
bench('Linux Animator only',lambda i:lib.advance(crowd))
bench('Linux fused update + render commands',lambda i:lib.frame(crowd))
bench('Linux ThreeBlood sampler',lambda i:lib.sample(crowd,i/80,120))
bench('Linux ACL',lambda i:acl.decompress(i/80,120))

for stage in [lib.advance,lib.draw,lib.submit]:
    timings=[]
    for _ in range(100):
        for call in [lib.advance,lib.draw,lib.submit]:
            before=perf_counter_ns()
            result=call(crowd)
            if call==stage: timings.append((perf_counter_ns()-before)/1e6)
    print(stage.__name__,median(timings),'ms',flush=True)
print('commands',result)
