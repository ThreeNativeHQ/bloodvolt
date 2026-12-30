# PRD-027 — Physics and crowds on several cores in the browser

**Status:** IN PROGRESS
**Priority:** P0 — João, 2026-12-30: "Put Box3D and the crowd code in their own Wasm module with a group of workers".
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-023, PRD-017, PRD-026
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

The browser build has two threads: the game runs in a worker and the page draws. Box3D and Detour run on one core there, because `tools/box3d/bridge.c` and `tools/recast/parallel.h` switch their threads off under `__wasm__`. Official rounds of 2026-12-30: `boxes` 0.5× and `agents` 0.3× the faster native rival. Box3D is 86% of the step.

The game reaches this C code through the 14 functions of `tools/box3d/box3d.blood` and `tools/recast/nav.blood`. They pass addresses in the memory of the app.

## Solution

- Build Box3D, Recast and Detour for the browser as one separate Wasm module with its own shared memory. The game worker calls it synchronously and is worker 0. Helper workers use the same module and memory, and sleep with `Atomics.wait` between jobs.
- The glue copies the inputs in and the results out. Copy only what a call reads or writes. Measure this copy as its own number.
- Count of workers: as on Linux, one for each two hardware threads, at most 8.
- `nav_rigs` runs Blood functions of the app, so it stays on the game thread here. PRD-028 is for that code.
- Without cross-origin isolation the build runs on one thread and gives the same results.
- Start with `step` for the boxes only and measure it. Go on with the crowd when the copy cost is known.

**Files this lane owns:** `tools/box3d/`, `tools/recast/`, `tools/web/`, `test/workers.mjs`. A change of the browser host belongs in ThreeBlood: put it in the evidence as a patch.

**Not in this PRD:** threads for Blood code (PRD-028), and a change of the Linux build.

## Acceptance Criteria

- [ ] AC-1 [local] In Chromium the end state of `boxes` and `agents` is equal bit for bit with 1 and with 8 workers, and equal to Linux as before (PRD-023 AC-4). — proof: `node test/workers.mjs`
- [ ] AC-2 [local] Without the COOP and COEP headers the game starts, runs on one thread and gives the same end state. — proof: `node test/workers.mjs`
- [ ] AC-3 [local] The physics and navigation suites pass in the browser. — proof: `node test/physics.mjs` and `node test/navigation.mjs`
- [ ] AC-4 [local] `boxes` and `agents` in the browser are at least as fast as the native build of the faster rival (PRD-026 AC-6). — proof: `tools/speed-gate --round web`
- [ ] AC-5 [local] 1,000 steps after the warm-up do not grow either memory. — proof: `node test/workers.mjs`

## Decisions

- 2026-12-30 (coordinator): Two modules and a copy, not one shared memory, because the Blood compiler cannot link shared memory today. When PRD-028 passes, measure both and keep the faster one.

## Execution Phases

#### Phase 1: Boxes on several workers

**Status:** NOT STARTED

- [ ] `physics_step` runs in the module, with the copy cost and the speed for 1, 2, 4 and 8 workers — covers AC-1.

#### Phase 2: All 14 functions

**Status:** NOT STARTED

- [ ] The suites pass and the fallback works — covers AC-2, AC-3, AC-5.

#### Phase 3: Speed

**Status:** NOT STARTED

- [ ] Official browser rounds — covers AC-4.
