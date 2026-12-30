# PRD-017 — Navigation mesh and agents

**Status:** IN PROGRESS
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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 017` — Evidence: Round 1 checked 80 of 172. The inventory exits 1 with 92 open. The exceptions below are outstanding work.
- [x] AC-2 [local] Paths on 5 levels have a length within 3% of Unity and the same status. — proof: `node test/navigation.mjs` — Evidence: Passed. Four complete paths and one partial path. Lengths in meters (Wasm / Unity) were 24 / 24, 24.573772 / 24.573772, 25.807812 / 25.807814, 27.624836 / 27.624840 and 10.5 / 10.5. Maximum relative error below 0.00002%.
- [x] AC-3 [local] 20 agents reach their goals within 10% of the Unity time and do not overlap by more than 5 cm. — proof: `node test/navigation.mjs` — Evidence: Passed in Player.frame. All 20 transforms arrived in 394 frames versus Unity’s 373 (+5.63%). Minimum center separation 1.900 m versus 2.000 m, with 0.5 m radii. No overlap. A separate agent stopped at x = −7.133336 in both runs.
- [ ] AC-4 [local] 300 agents take at most the CPU frame time of the Unity release player. — proof: `node test/navigation.mjs` — Evidence: waits for a quiet PC. The coordinator removed the diagnostic from the desktop queue before it started. No speed result.

## Decisions

- Pin Recast Navigation at `b4acaf060c35b1358733a6476f511097c87743f8`. The flat bridge links all four libraries, uses the existing Box3D WASI sysroot and ships the zlib license. Use placement new and C allocation. The native linker needed `-fno-threadsafe-statics` for Detour’s local constant. Wasm needed sized delete.
- Keep mesh inputs in Blood. Rebuild the combined active instances on add, update and remove. Obstacle changes use DetourTileCache, with uncompressed layers to avoid a second codec. A tile layer stores dimensions in bytes, so cap the internal tile width at 255 cells. Use the default humanoid profile. The bridge currently supports 512 agents, 512 obstacles, 256 links and 16 different simultaneous crowd filter profiles. Crowd polygon flags address 16 areas, while path queries use all 32.
- Reserve the next two component columns after the existing built-ins. Run navigation before Update. Test the real player loop with 60 Hz steps, including the transforms of 20 agents on parallel routes. Measure the closest pair on every frame. Arrival means every transform is within 25 cm of its target.
- Keep AC-4 open for a quiet desktop. The diagnostic uses 300 agents, 60 warm-up frames and 180 process CPU samples from Wasm and the Linux Mono release player. Run with `node test/navigation.mjs --speed` through the desktop queue.

## AC-1 exceptions

The inventory tracks only compared behavior. The following members stay out of `017.txt`. These are limitations of this implementation or its tests. They are still useful in Blood, so they do not qualify for `skip`.

| AI type | Members | Reason |
|---|---|---|
| NavMesh | CreateSettings, RemoveSettings, GetAreaNames | Only the built-in Humanoid and named default areas are modeled. The oracle checks name lookup, not the full area list or project settings edits. |
| NavMesh | IsLinkOccupied | Only an empty link was observed. Occupancy during traversal needs a moving-agent comparison. |
| NavMesh | avoidancePredictionTime, onPreUpdate, pathfindingIterationsPerFrame | Detour drives avoidance and work budgets internally. The pre-update callback and control of those budgets are absent. |
| NavMeshAgent | ActivateCurrentOffMeshLink, CompleteOffMeshLink, autoTraverseOffMeshLink, currentOffMeshLinkData, nextOffMeshLinkData, isOnOffMeshLink | Crowd owns traversal. The oracle exercises link routing and the off-link state, without manual completion or a live traversal event. |
| NavMeshAgent | SamplePathPosition, SetPath, path, isPathStale, autoRepath | The agent replans from the supplied endpoint. The stop test covers a straight path only. Retaining a supplied corridor, sampling it and tracking its invalidation remain open. |
| NavMeshAgent | agentTypeID, navMeshOwner, updateUpAxis | The combined surface assumes Y up and a single agent profile. It does not retain an owner per polygon. |
| NavMeshAgent | angularSpeed, autoBraking, baseOffset, height, radius, obstacleAvoidanceType, avoidancePriority | The arrival test uses default body dimensions, turn rate and braking. It does not isolate changes to them. Crowd uses one avoidance preset or none and lacks individual priorities. |
| NavMeshAgent | destination, nextPosition, velocity | The tests compare reads during movement. Direct assignments need separate transform comparisons. |
| NavMeshAgent, NavMeshObstacle | new | Components are attached with AddComponent. The oracle does not construct unattached components. |
| NavMeshBuilder | Cancel, UpdateNavMeshDataAsync | Builds run synchronously. A cancellable job and completion event are absent. |
| NavMeshBuildMarkup | applyToChildren, area, generateLinks, ignoreFromBuild, overrideArea, overrideGenerateLinks, overrideIgnore, root | The collider case collects without markup. Hierarchy conflicts and automatic link generation lack a comparison. |
| NavMeshBuildSettings | agentClimb, agentHeight, agentRadius, agentSlope, agentTypeID | The default settings match. Mutating each setting needs separate stairs, clearance and slope cases and a second agent type. |
| NavMeshBuildSettings | overrideTileSize, overrideVoxelSize, tileSize, voxelSize, minRegionArea, preserveTilesOutsideBounds | Internal voxel and tile dimensions have limits. Region pruning, partial rebuilds and custom resolutions lack equivalent Unity cases. |
| NavMeshBuildSettings | ValidationReport, buildHeightMesh, debug, ledgeDropHeight, maxJobWorkers, maxJumpAcrossDistance | The synchronous layer bake lacks Unity diagnostics, detail height baking, worker selection and generated jumps. |
| NavMeshBuildDebugSettings, NavMeshBuildDebugFlags | flags, values | Intermediate Recast debug stages are not exposed. |
| NavMeshBuildSource | generateLinks | Only explicit links are built. |
| NavMeshData | position, rotation, sourceBounds | Placement through AddNavMeshData is tested. Direct data edits and the exact source extent after clipping remain unverified. |
| NavMeshHit | distance, normal, position | The tests compare query success and area masks. Voxel surface height and edge normals need coordinate comparisons. |
| NavMeshLinkData | agentTypeID, bidirectional, costModifier, width | Only forward travel on point links with area costs is compared. Width currently affects endpoint search radius. Per-link cost overrides and other agent types are unsupported. |
| NavMeshObstacle | carvingMoveThreshold, carvingTimeToStationary, center, height, radius, velocity | The oracle carves a stationary box immediately. It does not cover delayed carving, offsets or capsule dimensions. Moving obstacle velocity is unsupported. |
| NavMeshQueryFilter | agentTypeID | Only the default type is routed. |
| OffMeshLinkData | activated, endPos, linkType, owner, startPos, valid | The adapter does not expose a live off-mesh traversal record. |
| NavMeshBuildSourceShape, NavMeshCollectGeometry, NavMeshObstacleShape, NavMeshPathStatus, ObstacleAvoidanceType, OffMeshLinkType | values | Each enum counts as one member. The oracle covers selected variants. It lacks terrain, render collection, capsule carving, invalid paths, all avoidance levels and generated link types. |

## Execution Phases

#### Phase 1: Mesh and queries

**Status:** DONE
**Implementation:** Build, path, sample, raycast.

- [x] Paths equal Unity within AC-2 limits. A runtime box obstacle changed 24 m to 25.536 m (Unity 25.847 m). Removing it restored 24 m. A link completed the split level. Raising its area cost selected the longer 27.633 m route.

#### Phase 2: Agents

**Status:** IN PROGRESS
**Implementation:** Steering, avoidance, obstacles.

- [ ] The work list is complete — 80 checked, 92 exceptions listed above. AC-3 passed. AC-4 waits for a quiet PC.
