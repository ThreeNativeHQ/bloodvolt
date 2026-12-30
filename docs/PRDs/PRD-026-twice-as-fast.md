# PRD-026 — At least twice as fast as Unity and Godot

**Status:** IN PROGRESS
**Priority:** P0 — João, 2026-12-29: "make sure this engine is substantially faster than Unity and Godot".
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-018. The last round also needs PRD-006, PRD-011, PRD-014 and PRD-017
**Lane:** Sonnet 5.6 high for phases 1 and 2, Astra 6.3 medium for phase 3. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

PRD-018 measures Unity only, and most limits of the other PRDs are "half of Unity". Godot has no arm here. State on 2026-12-29, most numbers from a loaded machine:

| Case | This engine | Unity | Godot 4.7.1 | Now |
|---|---:|---:|---:|---|
| Stress scene, FPS | 951 (ThreeBlood alone, not yet through the Unity API) | 478 | 436 | 2.0× and 2.2× |
| 10,000 `Mover` scripts, ms | 0.08 | 0.75 | not measured | 9× |
| 10,000 `Bullet` scripts, ms | 0.64 | 1.16 | not measured | 1.8× |
| 10,000 transforms, depth 1 and 8, ms | 0.136, 0.210 | 0.170, 0.324 | not measured | 1.2×, 1.5× |
| 1,000 falling boxes, ms | 1.63 | 2.46 (same load) | not measured | 1.5× |
| 10,000 moving cubes, ms | 4.12 | 3.76 (same load) | not measured | **slower** |
| 120 animated characters, ms | 1.49 | 0.55 | not measured | **slower** |
| 100,000 particles, 300 agents | not built | 4.81, 0.66 | not measured | open |

The stress numbers of ThreeBlood and Godot come from its [official round](https://github.com/ThreeNativeHQ/threeblood/blob/main/docs/performance/README.md). The Unity one is one quiet run of PRD-018.

## Solution

**"Substantially faster" is a factor of 2 against the faster of the two rivals, on the same PC, with the same work.** This PRD adds limits. It does not loosen one of another PRD.

- `rivals/godot/`: one Godot 4.7.1 release project with the 9 cases of `rivals/unity/Assets/Runtime/Cases.cs` and the stress scene. Use what a good Godot developer uses: Jolt for physics, `MultiMesh` or the `RenderingServer` for many equal objects, `GPUParticles3D`, `NavigationAgent3D`, the separate render thread if it is faster. Scripts are GDScript, because the installed Godot has no C#. Say so beside the number. The stress scene starts from João's own `~/projects/threerust/rivals/godot/stress.gd` (read only, copy it).
- `bench/cases/`: the same cases in Blood through the Unity API only. Not through `three.*`, because a game measures the API it uses.
- `tools/speed-gate --round <case>`: runs Unity, Godot and this engine in turn (A B C A B C A B C) under the exclusive lock, on the same threads, with the quiet rule of PRD-018. It compares medians and prints the factor. `--table` shows the three engines side by side.
- Then the campaign: take the case with the worst factor, profile with symbols, remove its largest cost, measure again. A cost inside ThreeBlood is fixed there (the coordinator does it, or gives the change to the lane), so both projects gain.

**Files this lane owns:** `rivals/godot/`, `bench/cases/`, `tools/speed-gate`, `test/speed.mjs`, `docs/performance/`

**Not in this PRD:** Unity DOTS and Burst jobs, or C++ modules for Godot. The table names this.

## Acceptance Criteria

- [ ] AC-1 [local] One command builds the Godot release project and runs its 9 cases and the stress scene. Each case does the same work as the Unity case: counts, sizes and end state agree, and the picture of the stress scene has the same content. — proof: `tools/speed-gate godot --all` — Evidence: open, waits for a quiet PC: the full run of three runs a case runs in the speed campaign. 2026-12-29: `tools/speed-gate godot --all --now --runs 1` built the release project and ran 15 of 15 runs (5 headless, 10 window), each with the counts, sizes and end state of the Unity case (boxes top 9.41 m, Unity 9.51 m; 300 agents moving, Unity 297; stress random state 1380539740). `tools/speed-gate godot stress --picture`: beside the ThreeBlood picture, 79.0% of the pixels are within 8 levels and 97.7% within 32 (close view 96.2% and 99.8%). No time is valid: the PC was loaded.
- [x] AC-2 [local] The 9 cases and the stress scene exist in Blood through the Unity API, on Linux and in the browser. — proof: `tools/speed-gate blood --all` — Evidence: after merging cc1b368, ua026b checked all 10 Linux workloads with the headless player loop (120 fixed frames each, 500 for boxes). The two new cases also ran 300 measured frames each through drive.py and Chromium on NVIDIA. Both had 100000 particles. Agents moving out of 300 were 300 on Linux and 299 in Chromium. Zero Wasm imports. Content only. The other 7 cases and the stress scene pass. 2026-12-29 on the Debian laptop (Intel Iris Xe, content only, no time counts): `tools/speed-gate blood --all --now --runs 1` ran 20 of 20 runs (4 headless, 8 native window, 8 Chromium), each with the counts, sizes and end state of the Unity case (boxes top 9.53 m, 120 characters, stress 4000, 6000, 120, 600, 120 walkers, random state 1380539740). `tools/speed-gate blood stress --picture`: beside the ThreeBlood picture of the crowd, 86.8% of the pixels are within 8 levels and 98.5% within 32, on Linux and in the browser (`docs/performance/stress-compare-blood.png`). Wasm has 0 imports.
- [ ] AC-3 [local] CPU cases on Linux (transforms1, transforms8, updates, boxes, agents): at most half the median time of the faster rival, three valid runs each. Unity counts with its IL2CPP player. — proof: `tools/speed-gate --round cpu` — Evidence: Official rounds on the quiet desktop, 2026-12-30, p50 against the faster rival: `updates` 8.2× and `transforms8` 2.2× pass. `transforms1` 1.9× (0.096 ms, Unity 0.184), `boxes` 1.5× (0.620 ms, Unity 0.870 with runs 17.6% apart) and `agents` 1.0× (0.350 ms, Godot 0.341, all three engines 6 to 8% apart) are open. [the table](../performance/README.md). Reasons: the Box3D step and Detour (68% of the `agents` cost) are most of the time of the last two. ua026g follow-up rounds missed 2×. Boxes 1.58× (0.595 ms, Unity 0.9379, v1.1.9), agents 1.13× (0.3253 ms, Godot 0.367, v1.2.0). [Library profiles](../performance/learnings.md#crowd-and-pose-workers-2026-12-30-ua026g). ua026i, three alternating CachyOS pairs, median p50 ms against base only. Agents 1.1578 → 1.0933, transforms1 0.1789 → 0.1660, boxes mixed at 2.0662 → 2.0631. No new rival factor. Round 2, desktop agents main p50 ms, scalar → SIMD at six workers 0.4041 → 0.3898 and SIMD six → twelve workers 0.3731 → 0.3278 in separate series. CachyOS boxes script p50 2.0715 → 2.0266. No reliable transforms1 gain.
- [ ] AC-4 [local] Drawn cases on Linux (cubes, characters, particles): at most half the main thread time of the faster rival, and not more GPU time. — proof: `tools/speed-gate --round drawn` — Evidence: Official rounds on the quiet desktop, 2026-12-30, main thread p50: `cubes` 1.1× (0.603 ms, Godot 0.650, Unity 2.385), `characters` 1.7× (0.310 ms, Unity 0.497 with runs 5.7% apart), `particles` 23.2 ms against 4.9 ms in Unity. Godot needs 0.089 ms there, because its particles run on the graphics card and a script cannot read them back. [the table](../performance/README.md). ua026g follow-up on v1.2.0 passed characters at 2.58× (0.1964 ms, Unity 0.5075 ms). GPU 0.2479 ms versus 0.6538 ms in Unity and 0.5900 ms in Godot. [Three runs](../performance/learnings.md#native-host-v120). Cubes and particles stay open. [ua026f pairs](../performance/learnings.md#native-draw-profiles-and-trials-ua026f-2026-12-30) Cubes main p50 fell from 0.5525 to 0.4415 ms with two threads. Target 0.325 ms. [ua026h Linux pairs](../performance/learnings.md#native-uploads-and-graph-edits-ua026h-2026-12-30) Main p50 in ms, particles 2.8495 → 1.9591 (all three under 2.4), cubes 0.4607 → 0.4331, characters 0.2038 → 0.1971. Open. Cubes exceed half of Godot and its GPU particle path still has a much lower main time. No new rival round.
- [ ] AC-5 [local] The stress scene through the Unity API has at least twice the frames per second of the faster rival at 1280×720, with a lower p95 frame time. — proof: `tools/speed-gate --round stress` — Evidence: Official rounds on the quiet desktop, 2026-12-30, three valid runs each: 1.4× the faster rival (frame p50 1.471 ms, Unity 2.081, Godot 2.602). The p95 is lower than both, 1.739 against 2.399 ms. Main thread 1.44 ms and GPU 1.34 ms, so both must fall. [the table](../performance/README.md). Lane 026f. [ua026f pairs](../performance/learnings.md#native-draw-profiles-and-trials-ua026f-2026-12-30) Two threads gave 711.60 FPS, frame p50 1.3800 ms and p95 1.6989 ms across three runs. GPU p50 1.3324 ms still exceeds half the Unity frame time. [ua026h Linux pairs](../performance/learnings.md#native-uploads-and-graph-edits-ua026h-2026-12-30) Stress main p50 0.8402 → 0.7919 ms, 690.36 FPS and 1.7718 ms frame p95. Open. GPU p50 1.3681 ms, with 6,597,120 moving caster triangles per frame. Target about 938 FPS.
- [ ] AC-6 [local] The browser build is at least as fast as the native build of the faster rival in every case. — proof: `tools/speed-gate --round web` — Evidence: Official rounds on the quiet desktop, 2026-12-30, Chromium against the faster native rival: `updates` 2.7×, `transforms8` 1.4× and `transforms1` 1.1× pass. `stress` 1.0× (runs 11.8% apart), `characters` 0.8×, `cubes` 0.7×, `boxes` 0.5×, `agents` 0.3×, `particles` 24.4 ms against 4.9 ms are open. [the table](../performance/README.md). `boxes` and `agents` have one thread in the browser, and Box3D is 86% of the step in Wasm. Worker threads there need `SharedArrayBuffer` and two headers of the web server: after v1.
- [ ] AC-7 [local] The sample game of PRD-019 has at least twice the frames per second of its Unity twin. — proof: `tools/speed-gate --round game` — Evidence: Official rounds on the quiet desktop, 2026-12-30, valid runs with both startup fixes: 1.4× (frame p50 0.384 ms, Unity 0.551). GPU 0.324 ms, main thread 0.246 ms. The earlier 1.51× is void: the host drew faulty frames. [GPU profile](../performance/learnings.md#sample-game-startup-and-gpu-timing-2026-12-30-ua026e). Lane 026f. [ua026f pairs](../performance/learnings.md#native-draw-profiles-and-trials-ua026f-2026-12-30) After the 1.1.9 rebase, the four-range shader reduced GPU p50 from 0.3277 to 0.3215 ms and frame p50 from 0.3845 to 0.3760 ms. With that shader the native default then improved the game from 2506.49 to 2628.31 FPS and 0.3755 to 0.3630 ms frame p50. Target 0.2755 ms. [ua026h Linux pairs](../performance/learnings.md#native-uploads-and-graph-edits-ua026h-2026-12-30) Game 2538.75 → 2563.91 FPS, main p50 0.1650 → 0.1990 ms. Open. GPU p50 0.3194 ms exceeds the 0.2755 ms frame budget. Target about 3496 FPS.

A case that misses the factor after the campaign stays open with its numbers, its profile and the reason. No text of this project says "faster than Unity" or "faster than Godot" for a case without a valid run.

## Decisions
- 2026-12-30, ua026k round 3. [Shadow cascade caster culling](../performance/learnings.md#shadow-cascade-caster-culling-ua026k-2026-12-30). ThreeBlood `gpu-cascades` sweeps each caster's bounding sphere along the light against the receiver band of every cascade. Stress shadow draws per frame: cascade 1 87 → 1 instances, cascade 2 241 → 33, cascade 3 241 → 229, cascade 4 unchanged. Pass timestamp p10 fell 16 to 19% whole in three alternating probe pairs and captures stay byte-identical; the lights picture case 100 and the skinned behind-view test fail without the sweep or the skinned cull. AC-5 and AC-7 stay open for the coordinator's quiet round.
- 2026-12-30, ua026k. Keep AC-5 and AC-7 open. The [pass profile](../performance/learnings.md#gpu-pass-checkpoint-ua026k-2026-12-30) puts game color at 297 µs and stress color at 505 µs under load. Profile the fragment work before selecting a redesign.
- 2026-12-30, ua026k round 2. [GPU fragment and base costs](../performance/learnings.md#gpu-fragment-and-base-costs-ua026k-2026-12-30). Game color is 112 µs base and about 150 µs lit fragments: light loop 114 (shadow filter 47, BRDF and setup 67), ambient 33. Stress color is 362 µs base, including 600 individual prop draws, and 126 µs lit raster and fragments; cascades 2 to 4 are about 205 each with 60 to 70 µs of paste. Reject back-face skip, singleton cascade specialisation, dot-product skinning and picture-pass pose culling. No renderer change. Keep AC-5 and AC-7 open; the next levers are per-instance material data for the prop draws and fewer repeated walker draws in the shadow maps.

- 2026-12-30, ua026i round 2. [Linux CPU profiles and alternating pairs](../performance/learnings.md#linux-cpu-round-two-ua026i-2026-12-30). Pack circle obstacles for SIMD and use up to twelve Linux crowd workers including the caller. Keep Box3D worker counts and defer unchanged dense contact events until read. Reject the extra root flag branch because depth-eight times regressed. AC-3 stays open for the coordinator's rival rounds.

- 2026-12-30, ua026i. [Linux CPU profiles and two trials](../performance/learnings.md#linux-cpu-profiles-and-alternating-pairs-ua026i-2026-12-30). Hold the list handle across the transform loops and skip losing Detour candidates before obstacle tests. Keep Box3D unchanged. AC-3 stays open pending three valid rival runs per case below load five.

- 2026-12-30, ua026h. Keep the in-place graph edit and stage existing native buffer writes from 1 MiB on ThreeBlood `host-upload` (019266d, merged with upstream documentation at 24b8d38). A 64 KiB threshold slowed all three cube runs. Keep full caster meshes and current culling until animated bounds are reliable. Both trials matched the five baseline captures. Leave the pin unchanged and AC-4, AC-5 and AC-7 open for the coordinator.

- 2026-12-30, ua026j. ThreeBlood v1.2.2 leaves out skinned meshes whose posed bounds are outside a shadow cascade: 8.1% less frame time in the stress scene, in all three pairs. Particle motion in the shader was 46% slower and is not in the code. [Pairs](../performance/learnings.md#measured-pairs-coordinator-2026-12-30).

- 2026-12-30, ua026f. Use the [same two-thread native default](../performance/learnings.md#native-default-and-shadow-costs) for every window, measurement and capture. The gate leaves the choice to the shipped host. Allow one thread for debugging. Accept one extra frame to presentation in the input probe. Keep the full shadow restore because moving draws cost more in all four cascades. ThreeBlood frame-stress b85f731 includes 8505fdf on 1.1.9 and awaits integration outside this pin. The official e8436ae rows remain the rival reference. The two trials leave AC-4, AC-5 and AC-7 open.

- 2026-12-30, ua026g. Share one initialization guard across crowd and pose jobs. The Linux agent player used 11 threads instead of 26 in all three pairs. Keep the worker interface unchanged. Use blocks of four after three desktop wins per case on ThreeBlood v1.1.9. Reject spinning. [Profiles and pairs](../performance/learnings.md#crowd-and-pose-workers-2026-12-30-ua026g). Navigation matched all 300 positions bit for bit after 120 frames, physics replays matched twice on each platform and the lowest of 14 rig picture scores was 99.61%. AC-3 and AC-4 remain open.

- 2026-12-30, ua026e. Reject runs with WebGPU validation errors. Normalize out-of-tolerance rotations at the Box3D boundary. Keep the measured host resize and cascade changes on ThreeBlood `frame-gpu` for coordinator integration. Leave the dependency pin and all quality settings unchanged.

- 2026-12-30, ua026d. Keep uniform packing on ThreeBlood `frame-game` (bef4bbf) for coordinator review. The window counters fell in both pairs. Capture counters were inconclusive. Keep the pin, scene, quality settings and speed gate unchanged.

- 2026-12-29, ua026b. Use live counts from the player loop. Prewarm with five seconds of Simulate, then simulate each delta once and refill expired slots before drawing. Keep the 100000 limit exact. Use Unlit/Color until the particle shader is available. Report the alpha gap in the gate.
- 2026-12-29, ua026b. Reuse the case RNG seeded at 4242 for the crowd. Collect 101 box colliders, sample both endpoints and reassign goals below one metre. The existing moving-agent tolerance stays unchanged.
- 2026-12-29, ua026b. Keep only changes that reduced instructions or cycles in repeated content-checked runs. The coordinator assigned drawRig, Frame.mesh and GpuCache.choose to ub026. Keep this PRD open pending the quiet rounds and PRD-019.

- 2026-12-29, ua026b. Box3D and the crowd of Detour run on one worker for each core of the process, at most 8, as the job threads of the rivals. The browser build keeps one thread, and both give the same results bit for bit.
- 2026-12-29, ua026b. Box3D keeps one substep per solver iteration (6). Fewer substeps change the motion.
- 2026-12-29, ua026b. The gate accepts a particle count 10 short: Unity reported 99,999 in one run.
- 2026-12-29, ua026b. Unity's particle material is opaque (`test/speed/unity`), so per-particle alpha is no parity gap for the speed case. The Godot particles are opaque too.
- 2026-12-29 (coordinator): The factor is 2, because "substantially" needs a number and most existing limits are already "half of Unity".
- 2026-12-29 (coordinator): The rival number is always the best configuration that we find for that rival, not its default.
- 2026-12-29 (lane ua026a): The CPU cases of this engine run without a window (`bench/cases/drive.py`), as the headless server player of Unity does. The GPU commands of a frame are dropped. `script` is the step of the case, `main` is the step and the frame.
- 2026-12-29 (lane ua026a): This engine has no prefab yet, so the walkers of `characters` and of the stress scene are one loaded `mannequin.glb`, imported 120 times with `GameObject.ImportRig` (PRD-011) under an object that the case moves. The load uses `three.GLTFLoader`, the one call of the cases outside the Unity API besides the harness: the Unity load API is PRD-015. `drive.py` has no host that serves files, so it passes the bytes to the app. The two parts of each walker get `Standard` materials with the glTF values: the material that `ImportRig` keeps takes no light here (PRD-011), and the walkers drew black.
- 2026-12-29 (lane ua026a): This engine has no `Graphics.RenderMeshInstanced` yet, and its `StaticBatchingUtility.Combine` is wrong (PRD-006): `combine` in `src/core/primitive.blood` puts all parts in one `three.MeshBasicMaterial` and keeps only their colors, so a batch draws unlit and casts no shadow. So the stress scene draws each tree, rock, house and prop on its own: the same picture, more draw calls. PRD-006 must keep each material in the batch. The meshes are `Mesh.new()` data that `bench/cases/meshes.mjs` makes from the glTF file, because `Resources.Load` waits for PRD-015.
- 2026-12-29 (lane ua026a): A factor does not count while this engine draws less than the rivals. Cubes, characters and stress: no 4x MSAA (`QualitySettings.antiAliasing`, PRD-006). Stress: also no `QualitySettings.shadowCascade4Split`.
- 2026-12-29 (lane ua026a): `Light.shadowCustomResolution` gives each cascade of this engine the whole size. Unity gives each of four cascades a quarter of it: `light.shadowCustomResolution = 4096` draws 4096×4096 per cascade here and 2048×2048 in Unity. For the owner of PRD-007. The stress case leaves the default.
- 2026-12-29 (lane ua026a): Godot 4.7.1 has no manual physics step, so the boxes run with `--fixed-fps 50`: one step for each frame, and `script` is the time from the end of the last frame to `process_frame`. The agents run with `--fixed-fps 60`.
- 2026-12-29 (lane ua026a): A headless Godot main loop sleeps 6,900 µs after each frame by default. The case sets `OS.low_processor_usage_mode_sleep_usec` to 0.
- 2026-12-29 (lane ua026a): Godot uses a `MultiMesh` for the 10,000 cubes (one buffer upload per frame) and for trees, rocks and town, in 45 m cells as the Unity stress scene. The separate render thread is not measured yet: the first quiet round compares `GODOT_ARGS="--render-thread separate"` and keeps the faster one.
- 2026-12-29, lane ua026a: a run with `--now` takes the picture lock of the graphics card (`tools/gpu-lock -s`), not the speed lock. Its row is marked busy, so it is not a speed number, and it no longer holds the desktop queue while it waits for other projects.

## Execution Phases

#### Phase 1: Godot

**Status:** IN PROGRESS
**Implementation:** The Godot project, its cases and its stress scene.

- [x] The table has a Godot column — covers AC-1. 2026-12-29: `docs/performance/README.md`, section "Three engines". Each time of that day has the mark † (not valid).

#### Phase 2: Same cases in Blood

**Status:** IN PROGRESS
**Implementation:** The cases through the Unity API, and the round of three engines.

- [ ] The table shows the factor of each case — covers AC-2. — Open: waits for a quiet PC. A factor needs valid runs of the three engines on one machine. All cases now participate. `tools/speed-gate --round` is checked with stubbed runs (`node test/speed.mjs round`), not yet with Unity.

#### Phase 3: Campaign

**Status:** IN PROGRESS
**Implementation:** The worst factor first.

- [ ] The rounds pass — covers AC-3, AC-4, AC-5, AC-6, AC-7. Open. See [the rounds, the levers and the profiles](../performance/learnings.md).
