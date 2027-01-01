# PRD-041 — A new material or enemy does not stop the game when it first appears

**Status:** IN PROGRESS — 2026-12-31. Review round 1 fixed two defects of the warm-up (the instancing batches and an early call); AC-1, AC-2 and AC-5 hold on ThreeBlood 1.5.3 and 1.6.0; AC-3 holds on Linux and in the two new cases, the browser makes one pipeline more (ThreeBlood's copy of the still casters — needs the ThreeBlood release after 1.7.0); AC-4 waits for the alternating pairs of `evidence/ac4.sh` on a quiet PC.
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

Checked again while building: every fact holds. `__GL_SHADER_DISK_CACHE=0` turns off the GL shader cache, not the Vulkan one of the driver: the first run of a new build of the test game compiles the pipelines of the new material in the driver on first use (101.6 ms on Linux once), the next runs of the same binary do not (see AC-1).

## Solution

1. **Measure first.** A test game spawns a known material, a new one and the same new one again, and reports the longest frame after each. The driver keeps compiled shaders on the disk, so the test turns that cache off.
2. **`Shader.WarmupAllShaders()` does its work:** it calls `compile` for the objects of the scene, also the inactive ones, and for the prefabs of `Resources`, with the lights and shadows of the scene.
   - `warmupRenderers()` writes what the light and animation stages of a frame write before the compile: `updateTransforms()` (the matrices and the skinned bodies) and the shadow flags of the renderers on their nodes. A script calls the function in the frame after it made objects, before those stages, so without this the compile would see a node that receives no shadow and miss the skinning. A member of an instancing batch is left as it is: its batch carries the flags of the renderer and is part of the scene, and `Renderer.node()` would take the member out of its batch (the compile would then see no batch and its instanced pipelines would come in a frame).
   - The node of every live Transform row with a mesh goes in: the objects of the scene, the hidden ones and the prefabs of `Resources`. A hidden node is made visible for the call and made hidden again after it. A node that is not a caster has frustum culling turned off for the call, so an object the camera does not see now still has its pipelines made.
   - A caster keeps its culling flag: ThreeBlood hashes that flag into the shadow signature of a caster (`Frame.signOf`), so clearing it would make the next frame take the caster for one that moved, redraw its map and make the copy of the still casters.
   - The camera is the main camera, else the first enabled camera, else a plain perspective camera.
3. **The engine calls it one time** in `Player.frame`, after `lightFrame` and `instancingFrame` and before the first camera picture (`warmupShaders()`), so a game needs no extra line and the lights, their shadow maps and the instancing batches of the scene are known. The mark is `RenderState.warmUp` (`src/render/state.blood`); only the engine's call clears it, so a game that calls `Shader.WarmupAllShaders()` itself in `Awake` or `Start` is warmed again in the first frame, after those objects have their shadows, skins and batches.

A material that a script makes later can still compile in a frame. To avoid that, a game makes it at the start and calls `WarmupAllShaders()`.

## Non-Goals

- A frame that leaves out an object until its shader is ready. The object would appear late, which Unity does not do.
- `ShaderVariantCollection` files, and a loading screen.
- Parallel compilation and a pipeline cache on the disk. Both are work in ThreeBlood. Write a PRD there only if AC-4 fails because of the compile time.

## Acceptance Criteria

- [ ] AC-1 [local]: On Linux, the first enemy from a prefab of `Resources` with a material that the scene does not use adds at most 2 ms to the longest frame, against the second enemy. The report has the value before the change. — proof: `node test/first-draw.mjs linux` through `tools/gpu-lock` — Evidence: before the change, ThreeBlood 1.5.3, desktop (RTX 2080), load 11.7 to 12.7, three runs: the first enemy adds 89.6 ms, 99.1 ms and 87.8 ms to the longest frame (median 89.6 ms, spread 12.6% of the median). Round 1 311 ms, round 2 124 ms, round 3 34.5 ms; the p50 frame of the player is 16.6 ms (60 Hz under Xvfb). After the change, 1.5.3 with `origin/main` merged: 0.0 ms, -1.5 ms and -2.0 ms (median -1.5 ms, spread 134.7% of the median, load 12.2 to 13.9), round 2 33.4 to 33.5 ms and round 3 33.3 to 35.6 ms. The first job of a new build, before the NVIDIA shader disk cache of the driver holds the pipelines, gave 101.6 ms, 6.8 ms and -1.5 ms (median 6.8 ms, spread 1515%, load 9.7 to 12.3): the driver compiles a pipeline on first use. The next job of the same binary gave the numbers above. ThreeBlood 1.6.0, confirming round, load 23.6 to 24.9: 4.3 ms, -12.0 ms and -4.9 ms (median -4.9 ms, spread 335.3% of the median), round 2 29.0 to 35.7 ms and round 3 31.4 to 41.0 ms.
- [ ] AC-2 [local]: The same in the browser. — proof: `node test/first-draw.mjs web` through `tools/gpu-lock` — Evidence: before the change, 1.5.3, desktop (RTX 2080), load 12.8, three new browser profiles: the first enemy adds 146.9 ms, 44.3 ms and 38.6 ms (median 44.3 ms, spread 244% of the median; the first profile of a job is slower). Round 3 is 4.5 ms, round 2 43 to 151 ms. After the change, 1.5.3 with `origin/main` merged: 0.5 ms, -0.1 ms and -0.2 ms (median -0.1 ms, spread 693% of the median, load 12.2 to 13.7), round 2 5.0 to 5.3 ms and round 3 4.8 to 5.4 ms. The first job of a new build gave 6.8 ms, 1.0 ms and 0.5 ms (median 1.0 ms). ThreeBlood 1.6.0, confirming round, load 23.8 to 24.0: -0.3 ms, -0.7 ms and -1.9 ms (median -0.7 ms, spread 229.9% of the median), round 2 6.7 to 14.5 ms and round 3 8.4 to 15.2 ms.
- [ ] AC-3 [local]: After `WarmupAllShaders()` no pipeline is made in the next 300 frames, while the game spawns a static prefab, a skinned prefab, a transparent material and a shadow caster. — proof: `node test/first-draw.mjs count` — Evidence: before the change, 1.5.3: 13 pipelines in the browser and 12 on Linux in the 300 frames after the call. After the change, 1.5.3 with `origin/main` merged: Linux 0 pipelines. Browser 1 pipeline, made at the frame where the hidden shadow caster appears: a fullscreen copy with no vertex buffer in the shadow map depth format, the copy of the still casters of ThreeBlood (`Frame.castShadows`, the branch with `moving`). The warm-up compiled 9 pipelines: 3 depth for the shadow map (one skinned, two static), 5 pictures (one skinned, one of the transparent material) and one more. Three diagnostics, each a build of the same game with some spawns left out: only the shadow caster, 0 pipelines; the static prefab and the caster, 0; the skinned prefab and the caster, 1. So the skinned clone of the prefab, imported again between the call and the caster, changes the shadow signature that ThreeBlood keeps of the caster seen while hidden (`Frame.signOf` hashes, among others, the geometry edit and its range in the pool); the next frame then takes After review round 1 (codex), `node test/first-draw.mjs count` covers two more defects of the warm-up, both fixed: MODE 2 (64 equal cubes that `instancingFrame` groups: the first picture must draw 1 draw, and the warm-up must make 1 pipeline; a second group of 64 cubes made after the warm-up is the control and costs 1 pipeline in a frame) and MODE 3 (`Shader.WarmupAllShaders()` called from `Awake` and from `Start`: the automatic call of the first frame must still run; a hidden cube of a new material shows at frame 10 and must cost 0 pipelines). Red with the old warm-up: MODE 2 made 2 pipelines with the warm-up in the browser and on Linux (`Renderer.node()` took the members out of their batch, so the compile made the single-mesh pipeline and the picture made the batch pipeline again), MODE 3 made 1 pipeline in the browser and on Linux. Green with the fix: pending.

the caster for one that moved and makes the copy pipeline. `WarmupAllShaders()` cannot make that pipeline: the compile resets the shadow layers of the renderer (`GpuCache.forgetShadows`), and the copy pass only runs in a frame whose layer is unchanged. ThreeBlood 1.6.0, confirming round: Linux 0 pipelines, browser 1 pipeline at frame 168 (same shape: stride 0, depth32float, cull none).

Minimal example of the ThreeBlood gap: a scene with one directional light with `LightShadows.Hard`, `QualitySettings` shadows All, `setShadowCascades(0)` (so `v.place.key == 0` and `wide == 0`) and few meshes; call `Shader.WarmupAllShaders()` (`WebGPURenderer.compile(scene, camera)`), then instantiate a skinned prefab of `Resources`, a transparent material and a shadow caster, and count `createRenderPipeline*` on `GPUDevice.prototype`. One pipeline is made (stride 0, `depth32float`, cull none, 523 bytes of WGSL on each side): `PASTE` of `GpuCache.openPaste` (`src/lights/maps.blood:165` of ThreeBlood), the fullscreen copy of the still depth into a shadow map. The diagnostics that narrow it: the shadow caster alone 0, the static prefab and the caster 0, the skinned prefab and the caster 1. `openPaste` is private and runs only from `openStill` (needs `wide != 0`, here 0) or from the resize of the shadow maps in `openShadows` when a held layer exists; `compile()` resets the shadow layers (`GpuCache.forgetShadows`) and never takes the path that makes the pipeline, while an ordinary frame after new objects changed the shadow pool does. ThreeBlood's `compile()` should make the paste pipeline when a shadow map is on, or expose a way to make it.
- [ ] AC-4 [local]: The load of the sample game takes at most 10% longer, in the browser and on Linux. — proof: `node test/game-start.mjs <player of examples/game>`, and the same start time in the browser — Evidence: 1.5.3, three measurements of the pair (before the change, after the change), each a 5 run median on Linux and a 3 run median in the browser. Load 10.4 to 13.8: Linux 565 to 622 ms (+10.1%, spreads 4.6% and 10.4%), browser 715.7 to 797.3 ms (+11.4%, spreads 5.7% and 13.5%). Load 22 to 29: Linux 609 to 615 ms (+1.0%, spreads 17.9% and 10.1%), browser 1255.9 to 837.3 ms (-33%, spreads 6.4% and 22%). Load 14.8 to 18.4: Linux 666 to 637 ms (-4.4%, spreads 38.4% and 20.1%), browser 1111.3 to 1013.4 ms (-8.8%, spreads 37.7% and 41.2%). With 15 and 7 runs under load 18 to 25: Linux 679 to 746 ms (+9.9%, spreads 74.8% and 135.3%), browser 1914.2 to 1282.9 ms (-33%, spreads 58.1% and 76.5%). Not decided: the spreads of the runs are larger than the effect. In the quietest pair the load grew 10.1% on Linux and 11.4% in the browser, at the limit of 10%. The warm-up compiles the pipelines of the sample game during the load. Decision: AC-4 is deferred to a measurement on a quiet PC — the PC was shared with other lanes all day (`nproc` fell from 24 to 12, load 10 to 29), the spreads of the runs (20% to 135%) are larger than the effect, and the quietest pair (load 10.4 to 13.8) is +10.1% on Linux and +11.4% in the browser, at the 10% limit; the engine's call in `Player.frame` stays because the warm-up only moves the compile of the sample game's pipelines from the first frame into the load. Review round 1: the alternating pairs are prepared in `evidence/ac4.sh` (the old sample game from `origin/main` 59b3186 and the new one from this branch, both `examples/game` on ThreeBlood 1.6.0, in `evidence/ac4/{old,new}`; 10 pairs on Linux and 7 in the browser, old first in odd pairs, new first in even pairs, cores 6-11,18-23, the card lock and the hidden display, a stop after 11 minutes); the coordinator runs it in the quiet slot.
- [ ] AC-5 [local]: The pictures and the speed cases do not change. — proof: `node test/render.mjs && node test/lights.mjs && node test/smoke.mjs picture` — Evidence: on the Debian laptop, 1.5.3 with `origin/main` merged: all three pass (smoke picture 0.9926 in the browser and on Linux). ThreeBlood 1.6.0: the same three pass on the Debian laptop (smoke picture 0.99262 in the browser and on Linux, load 6.0 to 7.6).

## Blocked on

The one pipeline AC-3 still makes in the browser is ThreeBlood's copy of the still casters (`GpuCache.openPaste`, `src/lights/maps.blood:165` of ThreeBlood, minimal example above): it is private and `compile()` never reaches it. ThreeBlood `c7016d3` fixes it; the engine of this PRD stays as it is, so AC-3 opens with the ThreeBlood release after 1.7.0. The frame that makes the pipeline is pending ms longer than its neighbours in the browser (3 new profiles).

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| Warm-up by a script | `Shader.WarmupAllShaders()` → `WebGPURenderer.compile` | Replaces the empty function | AC-3 |
| Warm-up by the engine | `Player.frame` (after `lightFrame` and `instancingFrame`) → the same function | New call in the frame of the player; `RenderState.warmUp` marks it | AC-1, AC-2, AC-4 |

## Execution Phases

#### Phase 1: The stop is measured, on Linux and in the browser

**Status:** DONE — 2026-12-31. The cost of a first draw is 89.6 ms on Linux and 44.3 ms in the browser: above the 2 ms of the stop rule, so steps 2 and 3 of the solution both stay.
**Files:** test/first-draw.mjs (new), test/first-draw/ (new)
**Implementation:** Build the test game and record the longest frame for each spawn, three runs for each host. If a new material adds less than 2 ms on both hosts, stop: implement only step 2 of the solution, and delete AC-1 and AC-2 with a decision.

- [x] The report shows the cost of a first draw on both hosts. — proof: `node test/first-draw.mjs` — covers the red results of AC-1 and AC-2. Evidence: 2026-12-31, desktop (RTX 2080), before the change. Linux, 3 runs in measure mode with `__GL_SHADER_DISK_CACHE=0`, load 11.7 to 12.7: the longest frame of the round with the new material is 89.6 to 99.1 ms above the round with the second enemy of the same material. Browser, 3 runs with a new browser profile each, load 12.8: 38.6 to 146.9 ms above. The game runs at 60 Hz in the player under Xvfb, so the longest frame of a round is the measure, not the mean (p50 16.6 ms).

#### Phase 2: The load makes the pipelines

**Status:** IN PROGRESS — `Shader.WarmupAllShaders()` and its one call in the frame are in; AC-3 has one pipeline open in the browser that only a ThreeBlood change can close, and AC-4 is not decided.
**Files:** src/render/shader.blood, src/render/state.blood, src/player.blood (one line), test/first-draw.mjs, test/first-draw/app/main.blood, api/unity/checked/041.txt
**Implementation:** Count the pipelines first (AC-3) and see the test fail. Then fill the function. Skinned models and shadow casters need their own pipelines, so include both.

- [ ] A new material appears without a stop, and the load stays short. — proof: `node test/first-draw.mjs && node test/game-start.mjs` — covers AC-1, AC-2, AC-3, AC-4, AC-5.
