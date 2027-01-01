# PRD-056 — Physics in Linux, Windows, macOS and phone builds runs in Blood

**Status:** IN PROGRESS
**Priority:** P2 — a Blood port of Box3D used 20% less CPU time than Box3D in a first test on one thread (AC-3).
**Complexity:** 6 (MEDIUM)
**Owner:** João
**Depends on:** PRD-023, done
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

Measured or read on 2027-01-01:

| Fact | Source |
|---|---|
| Physics uses Box3D (C) at `804557e`, with two patches: the sleep time and the damping loop | `tools/box3d/build` |
| [bbox3d](https://github.com/Joseluk/bbox3d) (MIT, v0.2.4, `16ed1bc`) is a Blood port of the same Box3D commit | its README |
| Linux, one thread, 1,000 boxes, 500 steps, CPU time: Box3D 368 ms, bbox3d 295 ms. Busy desktop, medians of 5 | first test |
| Browser, same test: Box3D 664 ms, bbox3d 914 ms, and 722 ms with a one-line change | first test |
| The Box3D side of that test did not have our two patches, and no test used several threads | first test |
| The native build runs physics on several cores | `tools/box3d/bridge.c` |
| The browser and the Linux build must give the same result, bit for bit | PRD-023, AC-4 |

## Solution

1. Keep the functions of `tools/box3d/box3d.blood`, so `src/physics/` does not change. Only the native build gets another library behind them. The browser build keeps Box3D.
2. Carry over both patches, and everything that `bridge.c` and `jobs.c` do.
3. Pin the copy with its license and a list of changes.
4. Remove nothing from the C version: the browser still needs it.

**Main risk:** two libraries for one game. Every difference between them is a bug that appears on one platform only. AC-2 protects against it.

## Gate: a net gain or no change

Alternate both versions from the same commit, with the machine load beside each number.

- [ ] AC-1 [local] `test/physics.mjs` and the other physics tests pass without a changed limit or golden value.
- [ ] AC-2 [local] The native result with bbox3d equals the browser result with Box3D, bit for bit, in every scene of the physics tests, on one thread and on several.
- [ ] AC-3 [local] The physics step in the `boxes` speed scene takes at least 10% less median time with the normal number of workers, and p95 is not higher. Seven alternating pairs. Measure one worker too.
- [ ] AC-4 [local] The whole frame of `boxes` is not slower, and no other speed scene is slower than the spread of its own runs.
- [ ] AC-5 [local] Queries, height fields, baked meshes, joints and contacts each have a speed row, and none is more than 5% slower.
- [ ] AC-6 [local] The ARM build runs the physics tests in the Android emulator. Record the size of the Linux program and the Android package.

If a gate fails and has no small fix, record the numbers here, set the status to REJECTED and keep Box3D.

## Phases

1. Patched Box3D against bbox3d with several threads, outside the engine. Stop here if the gain is below 10%.
2. The bridge, then AC-1 and AC-2.
3. The full measurements and ARM.

## Decisions

- 2027-01-01. The browser keeps Box3D, because bbox3d was slower there.
