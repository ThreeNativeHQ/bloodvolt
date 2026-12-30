"""python3 drive.py <app.so> <case number> <out.json> [seconds]   Runs one case of main.blood on Linux without a
window, as the headless server player of Unity does, and writes its times. The GPU commands of a frame are dropped.
A frame is one call into the app. `script` is the step of the case, `main` is the step and the frame."""
import ctypes as C
import json
import os
import sys
import time

BOXES = 4
# The cases with the walking mannequin: stress and characters.
MODELS = (6, 7)
MODEL = os.path.join(os.path.dirname(__file__), "../../.tools/threeblood/examples/stress/assets/mannequin.glb")
STEPS = 500
WORDS = 1 << 18


def stat(values):
    if not values:
        return None
    ordered = sorted(values)
    return {"p50": ordered[int(0.5 * len(ordered))], "p95": ordered[int(0.95 * len(ordered))]}


def main(app_so, case, out, seconds=5.0):
    app_lib = C.CDLL(app_so)
    u64, f64 = C.c_uint64, C.c_double
    for name, result, args in (("start", u64, [f64] * 4), ("frame", C.c_uint32, [u64, f64, C.c_void_p, u64]),
                               ("seed_math", None, [C.c_uint32] * 4), ("bench_build", None, [C.c_uint32]),
                               ("bench_model", None, [C.c_char_p, C.c_size_t]), ("bench_step", None, []), ("bench_value", f64, [C.c_uint32])):
        function = getattr(app_lib, name)
        function.restype, function.argtypes = result, args
    words = (C.c_uint32 * WORDS)()
    began = time.perf_counter_ns()
    clock = lambda: (time.perf_counter_ns() - began) / 1e6
    app_lib.seed_math(1, 2, 3, 4)
    app = app_lib.start(1280, 720, 0, 1)
    assert app, "start failed"
    app_lib.bench_build(case)
    if case in MODELS:
        # No host serves the file here.
        with open(MODEL, "rb") as handle:
            data = handle.read()
        app_lib.bench_model(data, len(data))
    frames, script, main_thread = [], [], []
    count, measuring, start, last = 0, False, 0.0, 0.0
    while True:
        now = clock()
        delta, last = now - last, now
        # Warm up: caches and the first frames of the scene are not measured.
        if not measuring and now >= 3000 and count >= 100:
            measuring, start = True, now
        elif measuring:
            frames.append(delta)
        if measuring and (len(script) >= STEPS if case == BOXES else now - start >= seconds * 1000 and len(frames) >= 300):
            break
        stepped = measuring or case != BOXES
        before = time.perf_counter_ns()
        if stepped:
            app_lib.bench_step()
        between = time.perf_counter_ns()
        app_lib.frame(app, clock(), words, WORDS)
        after = time.perf_counter_ns()
        assert words[0] == 4, "not a frame header"
        count += 1
        if measuring:
            if stepped:
                script.append((between - before) / 1e6)
            main_thread.append((after - before) / 1e6)
    elapsed = clock() - start
    row = {"frames": len(frames), "fps": 1000 * len(frames) / elapsed, "frame": stat(frames), "script": stat(script),
           "main": stat(main_thread), "render": None, "gpu": None, "graphics": "headless", "screen": "1280x720",
           "values": [app_lib.bench_value(i) for i in range(6)]}
    with open(out, "w") as handle:
        json.dump(row, handle)


if __name__ == "__main__":
    main(sys.argv[1], int(sys.argv[2]), sys.argv[3], *map(float, sys.argv[4:]))
