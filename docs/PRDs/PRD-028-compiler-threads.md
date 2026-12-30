# PRD-028 — Threads for Blood code in the browser

**Status:** NOT STARTED — starts after PRD-027 is on `main`.
**Priority:** P1 — João, 2026-12-30: "Add Wasm threads to the Blood compiler".
**Complexity:** 9 (HIGH)
**Owner:** João
**Depends on:** PRD-027
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

The Blood compiler (`anomalyco/blood`, MIT, pinned by hash in ThreeBlood) builds single-threaded Wasm. `compiler/drive_core/link_policy.blood` exports the memory and has no shared memory option. `PoolTasks` runs inline on `wasm32`. So particles, skeletons and scripts use one core in the browser. `particles` needs 24.4 ms there against 4.9 ms in Unity, measured before the faster particle code.

We cannot push to that repository. The change is a patch that ThreeBlood applies to its pinned source when it builds the compiler.

## Solution

- The smallest compiler patch: the `atomics` feature for all objects, and an imported shared memory at the link. An option of the build turns it on, and the default output stays the same.
- Each worker needs its own stack and thread-local block. Start with parallel jobs over a fixed range, as `nav_rigs` does on Linux. Full OS threads in `std` are not needed.
- First prove three risks with a small program: an atomic add from 4 workers, the allocator from 4 workers, and a trap in a worker that reaches the page.
- Then run the particle jobs and the skeleton jobs on the workers of PRD-027.

**Files this lane owns:** in ThreeBlood `tools/compiler/` (the patch and its build) and `host/web/gpu/`, on its own branch. Here `src/particles/` and `src/animation/` only where a job starts, and `test/threads.mjs`.

**Not in this PRD:** async tasks on several threads, and an upstream release of the compiler.

## Acceptance Criteria

- [ ] AC-1 [local] The patched compiler builds a program whose 4 workers share memory: atomics, the allocator and a trap work. — proof: `node test/threads.mjs` in Chromium
- [ ] AC-2 [local] Without the option the compiler output is equal byte for byte to the output of the pinned compiler. — proof: `node test/threads.mjs`
- [ ] AC-3 [local] The particle, animation and script suites pass in the browser with threads. — proof: `node test/particles.mjs`, `node test/animation.mjs`, `node test/scripts.mjs`
- [ ] AC-4 [local] `particles`, `characters` and `cubes` in the browser are at least as fast as the native build of the faster rival (PRD-026 AC-6). — proof: `tools/speed-gate --round web`
- [ ] AC-5 [local] The patch is one file that applies to the pinned hash, and a clean clone builds with it. — proof: `node test/release.mjs`

## Decisions

- 2026-12-30 (coordinator): A patch in ThreeBlood, not a fork, because the pin stays one hash and the patch stays readable.

## Execution Phases

#### Phase 1: Three risks

**Status:** NOT STARTED

- [ ] The small program passes, or the PRD names what stops it — covers AC-1, AC-2.

#### Phase 2: Jobs of the engine

**Status:** NOT STARTED

- [ ] Particles and skeletons use the workers — covers AC-3, AC-5.

#### Phase 3: Speed

**Status:** NOT STARTED

- [ ] Official browser rounds — covers AC-4.
