import ctypes as ct
import json
import sys
from time import perf_counter_ns

lib = ct.CDLL(sys.argv[1])
lib.populate.restype = ct.c_uint64
lib.step.argtypes = [ct.c_uint64]
lib.step.restype = ct.c_int32
system = lib.populate()
times = []
for frame in range(-30, 120):
    start = perf_counter_ns()
    count = lib.step(system)
    elapsed = perf_counter_ns() - start
    assert count == 100000
    if frame >= 0:
        times.append(elapsed / 1e6)
print(json.dumps(times))
