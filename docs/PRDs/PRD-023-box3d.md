# PRD-023 — Physics on Box3D

**Status:** NOT STARTED
**Priority:** P0 — A finished engine is faster than our own solver and has more features.
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-010
**Replaces:** the open part of [PRD-022](PRD-022-physics-speed.md)
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

João on 2026-12-29: "lets not reinvent the wheel". The coordinator measured the pile of `bench/physics/Pile.cs` (1,000 and 5,000 boxes, 500 steps of 0.02 s, one thread, threads 0-5,12-17, exclusive lock, load 2 to 4, medians of the runs):

| Engine | 1,000 boxes p50 / p95 ms | 5,000 boxes p50 ms | License |
|---|---:|---:|---|
| Unity IL2CPP on Linux (PhysX, native, load 12) | 0.972 / 1.153 | 6.21 | – |
| **Box3D, native** | **0.785 / 0.948** | **3.52** | MIT, C17 |
| **Box3D, own Wasm build** | **1.682 / 2.006** | **7.18** | MIT, C17 |
| PhysX 5, npm Wasm | 2.507 / 2.981 | 10.89 | BSD-3, C++ |
| Rapier 0.21, npm Wasm SIMD | 2.978 / 4.344 | 15.93 | Apache-2.0, Rust |
| Our solver (PRD-022), Wasm | 4.000 / 4.641 | 17.50 | – |
| Jolt 1.1.2, npm Wasm, active steps 50 to 200 | 17.0 / 25.1 | 67.6 | MIT, C++ |

The Jolt package is built without SIMD, so its row does not show what Jolt can do. Box3D ends at a height of 9.5298 m on Linux and in Wasm, Unity at 9.5365 m. A Blood program with Box3D linked into the same Wasm module runs in Node with the same height. The working prototype and its build recipe are in `~/.cache/herdr-prd-fleet/unity-api/box3d-proto/`.

Box3D is version 0.1.0 and its author calls it alpha. Pin the commit.

## Solution

- `tools/box3d/`: a build script that fetches Box3D at commit `804557e`, checks its hash, and builds one static library for Linux and one for Wasm. Remove the last import (`poll_oneoff`), because the hosts do not supply it. Users of the engine need no C tools: publish both libraries with their hashes, or build them on the first use with the clang that ThreeBlood already needs.
- One C file with a flat interface: create and change bodies and shapes, step, and copy moved poses, events and query results through packed buffers. One call for each step, not one for each body.
- Keep the Unity API of `src/physics/` and its tests. Delete our grid, manifold, solver, packed rows, geometry and query code that Box3D replaces.
- Map: box, sphere, capsule, convex hull, triangle mesh and height field shapes, sensors for triggers, contact events, layers and ignored pairs as filters, friction and bounce combine modes through the mixing callbacks, `isBullet` for continuous detection, motion locks for constraints, Box3D joints for `HingeJoint`, `FixedJoint`, `SpringJoint`, `CharacterJoint` and `ConfigurableJoint`, the capsule mover for `CharacterController`.
- Unity's 6 solver iterations map to 4 substeps.
- License text of Box3D in the repository and in the release.

**Files this lane owns:** `src/physics/`, `tools/box3d/`, `bench/physics/`, `test/physics.mjs`, `test/physics/`, `test/physics-speed.mjs`, `api/unity/checked/010.txt`

## Acceptance Criteria

- [ ] AC-1 [local] Linux: 1,000 falling boxes through the Unity API take at most 0.972 ms median and 1.153 ms p95 for each step. — proof: `node test/physics-speed.mjs` — Evidence: open.
- [ ] AC-2 [local] Wasm: the same step takes at most 1.9 ms median through the Unity API, so the API adds at most 13% to Box3D. The 0.972 ms of the native Unity player is printed next to it. — proof: `node test/physics-speed.mjs` — Evidence: open.
- [ ] AC-3 [local] `node test/physics.mjs` passes against the Unity values with unchanged limits. A limit that Box3D cannot meet stays open with its numbers. — proof: that test — Evidence: open.
- [ ] AC-4 [local] The browser and Linux give the same positions, bit for bit. — proof: `node test/physics.mjs` — Evidence: open.
- [ ] AC-5 [local] Convex and triangle mesh colliders work, and the members left open in PRD-010 are checked. — proof: `node tools/api-status.mjs --prd 010` — Evidence: open.
- [ ] AC-6 [local] A clean clone builds the example with physics in the browser and on Linux, and the Wasm module has no new imports. — proof: `node test/build.mjs` — Evidence: open.
- [ ] AC-7 [local] A sleeping pile of 1,000 boxes costs at most 0.02 ms for each step, and steps allocate nothing after warm-up. — proof: `node test/physics-speed.mjs` — Evidence: open.

## Decisions

- Box3D over PhysX: 1.5 times faster in Wasm and plain C, which Blood links directly. PhysX is the engine of Unity, but C++ needs a C++ runtime in the module.
- Box3D over Rapier: 1.8 times faster in Wasm in this test, and the pile comes to rest closer to Unity.

## Execution Phases

#### Phase 1: Link and step

**Status:** NOT STARTED
**Implementation:** Library builds, the C file, bodies, box, sphere and capsule shapes, poses.

- [ ] The pile runs through the Unity API in Node and on Linux — covers AC-1, AC-2, AC-4, AC-6, AC-7.

#### Phase 2: The rest of the API

**Status:** NOT STARTED
**Implementation:** Events, queries, joints, controller, mesh shapes, and removal of the old solver.

- [ ] The Unity cases pass — covers AC-3, AC-5.
