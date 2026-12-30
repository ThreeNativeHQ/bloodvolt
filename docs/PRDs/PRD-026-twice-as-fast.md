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
- [ ] AC-3 [local] CPU cases on Linux (transforms1, transforms8, updates, boxes, agents): at most half the median time of the faster rival, three valid runs each. Unity counts with its IL2CPP player. — proof: `tools/speed-gate --round cpu` — Evidence: open. First quiet round, 2026-12-29, p50, factor over the faster rival: `transforms1` 1.15×, `transforms8` 1.44×, `updates` 9.9×, `boxes` 0.72×, `agents` 0.36×. No row is valid yet (one engine of each had runs more than 5% apart). After that round Box3D and the crowd of Detour moved to worker threads: A/B of this engine alone, `boxes` 1.34 → 0.84 ms (about 1.1× Unity), `agents` 1.04 → 0.46 ms (about 0.8× Godot). `boxes` cannot reach 2× as built: `b3World_Step` alone takes about 0.55 ms of the 0.48 ms budget. [Profiles of both cases](../performance/learnings.md#profiles-after-the-threads-2026-12-29). Valid paired runs on a small laptop (i5-7300U, 2 cores, 4 threads, headless, three runs each): `updates` 16.55× (passes), `boxes` 1.02×, `agents` 0.65× ([table](../performance/learnings.md#paired-rounds-without-drawing-on-a-small-quiet-machine-2026-12-29)). `transforms1` and `transforms8` not run there. The next official round waits: another project measures on this PC (NIGHT). 2026-12-30, same laptop, paired: `transforms1` 4.6× and `transforms8` 2.9× pass there. `agents` stays at 0.65× Godot (0.732 against 1.120 ms): the main thread is 68% Detour and 20% engine, so 2× (0.366 ms) is out of reach even without the engine code.
- [ ] AC-4 [local] Drawn cases on Linux (cubes, characters, particles): at most half the main thread time of the faster rival, and not more GPU time. — proof: `tools/speed-gate --round drawn` — Evidence: open. First quiet round, p50 main thread: `cubes` 0.45× (valid: Unity 2.57 ms, Godot 0.65 ms, this engine 1.43 ms), `characters` 1.20× (not valid: Unity 5.0% and Godot 6.2% apart). `particles` stopped on a Unity count of 99,999 before the gate allowed 10 short. All three draw with 4x MSAA now, and the particle materials are opaque in all three engines.
- [ ] AC-5 [local] The stress scene through the Unity API has at least twice the frames per second of the faster rival at 1280×720, with a lower p95 frame time. — proof: `tools/speed-gate --round stress` — Evidence: open, no round yet: the load was too high, then NIGHT. 4x MSAA and four 2048² cascades with the splits of Unity are checked in Chromium.
- [ ] AC-6 [local] The browser build is at least as fast as the native build of the faster rival in every case. — proof: `tools/speed-gate --round web` — Evidence: open, no round yet (NIGHT). `tools/speed-gate --round web:<case>` runs one case per desk job. 2026-12-30, small laptop, Chromium against the native rivals: `transforms1` 0.94×, `transforms8` 0.88×, `updates` 1.81×, `boxes` 0.38×, `agents` 0.22× ([table](../performance/learnings.md#browser-cpu-cases-first-numbers-2026-12-30-cpu-lane-commit-0e868ee)).
- [ ] AC-7 [local] The sample game of PRD-019 has at least twice the frames per second of its Unity twin. — proof: `tools/speed-gate --round game` — Evidence: open. ua026e invalidated the earlier 1.51× because the host failed to resolve the picture. After both startup fixes 20/20 launches passed. Direct shadow redraw reduced the median GPU time from 0.5448 to 0.3236 ms and the frame from 0.5964 to 0.3788 ms across three pairs. The 0.261 ms target remains open. [GPU profile](../performance/learnings.md#sample-game-startup-and-gpu-timing-2026-12-30-ua026e). NIGHT blocks a valid Unity round and PRD-019 AC-3. After 0e868ee the windowed game used 6234.49 → 6076.28 M instructions and 4583.59 → 4550.45 M cycles per 4,000 frames with the pending ThreeBlood change. Four 1080p captures matched byte for byte. [Profile and limits](../performance/learnings.md#sample-game-cpu-profile-2026-12-30-ua026d).

A case that misses the factor after the campaign stays open with its numbers, its profile and the reason. No text of this project says "faster than Unity" or "faster than Godot" for a case without a valid run.

## Decisions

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
