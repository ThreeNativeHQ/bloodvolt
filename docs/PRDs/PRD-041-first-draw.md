# PRD-041 — A new material or enemy does not stop the game when it first appears

**Status:** NOT STARTED
**Priority:** P2 — the first draw of a new kind of material compiles its shader in the middle of the game (AC-1, AC-2). Nobody has measured how long that takes.
**Complexity:** 3 (LOW)
**Owner:** João
**Depends on:** None
**Lane:** branch `first-draw`. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

João, 2026-12-31: take what works well from `threenative-engine`. That engine compiles its shaders in parallel while the loading screen shows. In its forest scene the longest planning step before the first picture fell from about 885 to 390 ms.

Read in the code on 2026-12-31, not yet run:

| Fact | Source |
|---|---|
| On Linux the host makes each pipeline inside the frame, with the blocking call `deviceCreateRenderPipeline` | `host/blood/gpu.blood:601` of ThreeBlood |
| In the browser the calls do not block, but the host waits for them before it finishes the frame | `host/web/gpu/exec.js`, `settle` |
| `Shader.WarmupAllShaders()` is an empty function. The status chart counts it as checked, because the test only calls it | `src/render/shader.blood:90`, `test/render/calls/misc.blood:62` |
| ThreeBlood can make the pipelines of a scene without a draw: `renderer.compile(scene, camera, targetScene)`, as in Three.js. `targetScene` gives the lights, so the objects can come from outside the scene | `src/render/renderer.blood:366` of ThreeBlood |
| The player loads each file of `Resources` before the game starts, so the prefabs and their materials are known during the load | `src/assets/resources.blood` |

## Solution

1. **Measure first.** A test game spawns a known material, a new one and the same new one again, and reports the longest frame after each. The driver keeps compiled shaders on the disk, so the test turns that cache off.
2. **`Shader.WarmupAllShaders()` does its work:** it calls `compile` for the objects of the scene, also the inactive ones, and for the prefabs of `Resources`, with the lights and shadows of the scene.
3. **The engine calls it one time** after the first scene is made and before the first picture, so a game needs no extra line. Keep this only if AC-4 holds. If not, the game calls it, as in Unity.

A material that a script makes later can still compile in a frame. To avoid that, a game makes it at the start and calls `WarmupAllShaders()`.

## Non-Goals

- A frame that leaves out an object until its shader is ready. The object would appear late, which Unity does not do.
- `ShaderVariantCollection` files, and a loading screen.
- Parallel compilation and a pipeline cache on the disk. Both are work in ThreeBlood. Write a PRD there only if AC-4 fails because of the compile time.

## Acceptance Criteria

- [ ] AC-1 [local]: On Linux, the first enemy from a prefab of `Resources` with a material that the scene does not use adds at most 2 ms to the longest frame, against the second enemy. The report has the value before the change. — proof: `node test/first-draw.mjs linux` through `tools/gpu-lock` — Evidence: before the change, desktop (RTX 2080), load 11.7 to 12.7, three runs: the first enemy adds 89.6 ms, 99.1 ms and 87.8 ms to the longest frame (median 89.6 ms, spread 12.6% of the median). Round 1 311 ms, round 2 124 ms, round 3 34.5 ms; the p50 frame of the player is 16.6 ms (60 Hz under Xvfb). After the change: pending.
- [ ] AC-2 [local]: The same in the browser. — proof: `node test/first-draw.mjs web` through `tools/gpu-lock` — Evidence: before the change, desktop (RTX 2080), load 12.8, three new browser profiles: the first enemy adds 146.9 ms, 44.3 ms and 38.6 ms (median 44.3 ms, spread 244% of the median; the first profile of a job is slower). Round 3 is 4.5 ms, round 2 43 to 151 ms. After the change: pending.
- [ ] AC-3 [local]: After `WarmupAllShaders()` no pipeline is made in the next 300 frames, while the game spawns a static prefab, a skinned prefab, a transparent material and a shadow caster. — proof: `node test/first-draw.mjs count` — Evidence: pending.
- [ ] AC-4 [local]: The load of the sample game takes at most 10% longer, in the browser and on Linux. — proof: `node test/game-start.mjs <player of examples/game>`, and the same start time in the browser — Evidence: pending.
- [ ] AC-5 [local]: The pictures and the speed cases do not change. — proof: `node test/render.mjs && node test/lights.mjs && node test/smoke.mjs picture` — Evidence: pending.

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| Warm-up by a script | `Shader.WarmupAllShaders()` → `WebGPURenderer.compile` | Replaces the empty function | AC-3 |
| Warm-up by the engine | `assetsStart` → the same function | New call in the start of the player | AC-1, AC-2, AC-4 |

## Execution Phases

#### Phase 1: The stop is measured, on Linux and in the browser

**Status:** DONE — 2026-12-31. The cost of a first draw is 89.6 ms on Linux and 44.3 ms in the browser: above the 2 ms of the stop rule, so steps 2 and 3 of the solution both stay.
**Files:** test/first-draw.mjs (new), test/first-draw/ (new)
**Implementation:** Build the test game and record the longest frame for each spawn, three runs for each host. If a new material adds less than 2 ms on both hosts, stop: implement only step 2 of the solution, and delete AC-1 and AC-2 with a decision.

- [x] The report shows the cost of a first draw on both hosts. — proof: `node test/first-draw.mjs` — covers the red results of AC-1 and AC-2. Evidence: 2026-12-31, desktop (RTX 2080), before the change. Linux, 3 runs in measure mode with `__GL_SHADER_DISK_CACHE=0`, load 11.7 to 12.7: the longest frame of the round with the new material is 89.6 to 99.1 ms above the round with the second enemy of the same material. Browser, 3 runs with a new browser profile each, load 12.8: 38.6 to 146.9 ms above. The game runs at 60 Hz in the player under Xvfb, so the longest frame of a round is the measure, not the mean (p50 16.6 ms).

#### Phase 2: The load makes the pipelines

**Status:** NOT STARTED
**Files:** src/render/shader.blood, src/assets/resources.blood, tools/entry/entry.blood, test/first-draw.mjs
**Implementation:** Count the pipelines first (AC-3) and see the test fail. Then fill the function. Skinned models and shadow casters need their own pipelines, so include both.

- [ ] A new material appears without a stop, and the load stays short. — proof: `node test/first-draw.mjs && node test/game-start.mjs` — covers AC-1, AC-2, AC-3, AC-4, AC-5.
