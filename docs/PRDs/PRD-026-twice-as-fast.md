# PRD-026 — At least twice as fast as Unity and Godot

**Status:** NOT STARTED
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

- [ ] AC-1 [local] One command builds the Godot release project and runs its 9 cases and the stress scene. Each case does the same work as the Unity case: counts, sizes and end state agree, and the picture of the stress scene has the same content. — proof: `tools/speed-gate godot --all` — Evidence: open.
- [ ] AC-2 [local] The 9 cases and the stress scene exist in Blood through the Unity API, on Linux and in the browser. — proof: `tools/speed-gate blood --all` — Evidence: open.
- [ ] AC-3 [local] CPU cases on Linux (transforms1, transforms8, updates, boxes, agents): at most half the median time of the faster rival, three valid runs each. Unity counts with its IL2CPP player. — proof: `tools/speed-gate --round cpu` — Evidence: open.
- [ ] AC-4 [local] Drawn cases on Linux (cubes, characters, particles): at most half the main thread time of the faster rival, and not more GPU time. — proof: `tools/speed-gate --round drawn` — Evidence: open.
- [ ] AC-5 [local] The stress scene through the Unity API has at least twice the frames per second of the faster rival at 1280×720, with a lower p95 frame time. — proof: `tools/speed-gate --round stress` — Evidence: open.
- [ ] AC-6 [local] The browser build is at least as fast as the native build of the faster rival in every case. — proof: `tools/speed-gate --round web` — Evidence: open.
- [ ] AC-7 [local] The sample game of PRD-019 has at least twice the frames per second of its Unity twin. — proof: `tools/speed-gate --round game` — Evidence: open, waits for PRD-019.

A case that misses the factor after the campaign stays open with its numbers, its profile and the reason. No text of this project says "faster than Unity" or "faster than Godot" for a case without a valid run.

## Decisions

- 2026-12-29 (coordinator): The factor is 2, because "substantially" needs a number and most existing limits are already "half of Unity".
- 2026-12-29 (coordinator): The rival number is always the best configuration that we find for that rival, not its default.

## Execution Phases

#### Phase 1: Godot

**Status:** NOT STARTED
**Implementation:** The Godot project, its cases and its stress scene.

- [ ] The table has a Godot column — covers AC-1.

#### Phase 2: Same cases in Blood

**Status:** NOT STARTED
**Implementation:** The cases through the Unity API, and the round of three engines.

- [ ] The table shows the factor of each case — covers AC-2.

#### Phase 3: Campaign

**Status:** NOT STARTED
**Implementation:** The worst factor first.

- [ ] The rounds pass — covers AC-3, AC-4, AC-5, AC-6, AC-7.
