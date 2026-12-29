# PRD-017 — Navigation mesh and agents

**Status:** NOT STARTED
**Priority:** P2 — Enemies need paths.
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-010, PRD-023 (the way to link a C library)
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-017.md)

## Context

The engine has no path search.

## Solution

- Use [Recast and Detour](https://github.com/recastnavigation/recastnavigation) (zlib license), pinned to one commit. Its README names Unity as a user. Do not write our own.
- Recast builds the navigation mesh at run time from colliders and meshes. Detour answers `NavMesh` queries, paths, areas and costs, links. DetourTileCache carves for `NavMeshObstacle`. DetourCrowd moves the agents.
- Link it as PRD-023 links Box3D: one static library for each host and one file with a flat C interface. The coordinator compiled all 26 source files of commit `b4acaf0` for Linux with `-fno-exceptions -fno-rtti`. They need C functions, `operator delete` and `__cxa_pure_virtual`, and no C++ library. The Wasm link is not tested yet.
- `NavMeshAgent` keeps the Unity rules for speed, acceleration, stopping distance and auto braking on top of DetourCrowd.

**Files this lane owns:** `src/ai/`, `test/navigation.mjs`, `test/navigation/`, `test/golden/navigation/`, `api/unity/checked/017.txt`

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 017` — Evidence: open.
- [ ] AC-2 [local] Paths on 5 levels have a length within 3% of Unity and the same status. — proof: `node test/navigation.mjs` — Evidence: open.
- [ ] AC-3 [local] 20 agents reach their goals within 10% of the Unity time and do not overlap by more than 5 cm. — proof: `node test/navigation.mjs` — Evidence: open.
- [ ] AC-4 [local] 300 agents take at most the CPU frame time of the Unity release player. — proof: `node test/navigation.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Mesh and queries

**Status:** NOT STARTED
**Implementation:** Build, path, sample, raycast.

- [ ] Paths equal Unity — covers AC-2.

#### Phase 2: Agents

**Status:** NOT STARTED
**Implementation:** Steering, avoidance, obstacles.

- [ ] The work list is complete — covers AC-1, AC-3, AC-4.
