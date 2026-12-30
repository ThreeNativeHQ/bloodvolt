"""Pass the speed test library for simulation or the bench/cases library for uploads."""
import ctypes as ct
import hashlib
import os
import subprocess
import sys


def states(lib):
    lib.populate.restype = lib.snapshot.restype = ct.c_uint64
    lib.snapshot.argtypes = lib.step.argtypes = [ct.c_uint64]
    system = lib.populate()
    for _ in range(60):
        assert lib.step(system) == 100000
    return ct.string_at(lib.snapshot(system), 100000 * 12 * 4)


def uploads(lib):
    lib.start.argtypes = [ct.c_double] * 4
    lib.start.restype = ct.c_uint64
    lib.frame.argtypes = [ct.c_uint64, ct.c_double, ct.c_void_p, ct.c_uint64]
    lib.seed_math(1, 2, 3, 4)
    app = lib.start(1280, 720, 0, 1)
    lib.bench_build(8)
    header = (ct.c_uint32 * (1 << 18))()
    digest = hashlib.sha256()
    for step in range(1, 21):
        lib.bench_step()
        lib.frame(app, step * 1000 / 60, header, len(header))
        # ThreeBlood v4 command stream. Inspect writeMemory payloads before the next frame.
        assert header[0] == 4
        commands = (ct.c_uint32 * header[12]).from_address(header[10] | header[11] << 32)
        at, sizes = 0, []
        while at < len(commands):
            words = commands[at] >> 8
            assert 0 < words <= len(commands) - at
            if commands[at] & 255 == 16 and commands[at + 5] >= 1200000:
                sizes.append(commands[at + 5])
                address = commands[at + 3] | commands[at + 4] << 32
                digest.update(ct.string_at(address, sizes[-1]))
            at += words
        assert sorted(sizes) == [100000 * 12, 100000 * 64], sizes
    return digest.digest()


if len(sys.argv) == 2:
    cpus = os.sched_getaffinity(0)
    assert len(cpus) >= 4, "need at least four logical CPUs for two workers"

    def replay(mask):
        return subprocess.check_output([sys.executable, __file__, sys.argv[1], "child"],
                                       preexec_fn=lambda: os.sched_setaffinity(0, mask))

    assert replay({min(cpus)}) == replay(cpus)
    print("100000 particles match bit for bit across CPU affinities")
else:
    library = ct.CDLL(sys.argv[1])
    sys.stdout.buffer.write(uploads(library) if hasattr(library, 'bench_build') else states(library))
