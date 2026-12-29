# PRD-008 — Meshes, primitives, lines and trails

**Status:** IN PROGRESS. AC-1 is open: 17 members wait or differ.
**Priority:** P0 — Drawing and physics need mesh data.
**Complexity:** 5 (MEDIUM)
**Owner:** João
**Depends on:** PRD-003, PRD-005
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-008.md)

## Context

ThreeBlood has `BufferGeometry`. Unity has `Mesh` with its own data model, winding order and primitive shapes.

## Solution

- `Mesh` with all vertex channels, submeshes, index formats, topologies, blend shapes, bone weights, `RecalculateNormals`, `RecalculateTangents`, `RecalculateBounds`, `CombineMeshes`, `Optimize`, `MarkDynamic`, `UploadMeshData` and the `Set…` and `Get…` calls.
- The six primitives with the vertex data that Unity shows through its public `Mesh` getters. Make them with formulas and compare.
- One conversion to ThreeBlood geometry with the other winding order and axes. Upload only changed ranges.
- `MeshFilter`, `LineRenderer` and `TrailRenderer` with width curves, colors, corners, caps, alignment and texture modes.

**Files this lane owns:** `src/mesh/`, `test/mesh.mjs`, `test/mesh/`, `test/golden/mesh/`, `api/unity/checked/008.txt`

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 008` — Evidence: open. 2026-12-29: 221 members equal Unity, 5 have a `skip` reason, 17 are open ([Open members](#open-members)). The command exits 1.
- [x] AC-2 [local] The primitives have the vertices, normals, tangents, UVs, indices and bounds of Unity. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: the six primitives equal Unity (`pSphere` to `plQuad`).
- [x] AC-3 [local] Recalculated normals, tangents and bounds, and combined meshes, equal Unity for 10 meshes. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: 10 recalculated meshes (`m0` to `m9`) and 10 combined meshes (`c0` to `c9`) equal Unity. The UV distribution metric is not part of this criterion and differs on 6 meshes.
- [x] AC-4 [local] `BakeMesh` of lines and trails has the Unity vertices for 10 shapes. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: 71 of 71 line and trail cases, 7,651 values, equal Unity.
- [x] AC-5 [local] A mesh with 100,000 vertices that changes each frame uploads its bytes once and allocates nothing. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: 10 changes of 100,000 vertices make 0 allocations. In Chrome with WebGPU, each frame writes 2,400,000 vertex bytes once and makes no new buffer.

## Decisions

- The six primitives are byte tables in `src/mesh/shapes.blood`, not formulas. `node test/mesh/primitives.mjs` makes them from the Unity results, so they are exact.
- A conversion writes only the changed channels. A channel with the same size is written in place, in full. Part ranges of one channel are not uploaded.
- `Mesh` keeps the file `src/mesh/handle.blood` and its fields from PRD-006.
- Static texture mode gives the `Tile` result. The tested cases are equal.
- Script `List` fields cannot be passed where an array is expected. This is a limit of `tools/lower`.
- Files of other lanes that changed: `src/core/component.blood`, `src/core/primitive.blood`, `src/render/material.blood`, `src/render/renderer.blood`, `src/render/state.blood`, `src/player.blood`, `src/scripting/loop.blood`, `tools/lower/unity.blood`.

## Open members

| Members | Reason |
|---|---|
| `GetVertexBuffer`, `GetIndexBuffer`, `GetBoneWeightBuffer`, `GetBlendShapeBuffer`, `GetBlendShapeBufferRange`, `vertexBufferTarget`, `indexBufferTarget`, `BlendShapeBufferRange.startIndex` and `endIndex` | They need `GraphicsBuffer`, which is in another PRD. |
| `LineRenderer.maskInteraction`, `TrailRenderer.maskInteraction` | They need `SpriteMask` (PRD-009). |
| `GetUVDistributionMetric`, `RecalculateUVDistributionMetric`, `RecalculateUVDistributionMetrics` | Unity gives a value that depends on the triangle order, with no public formula. The engine gives the largest ratio. 6 of 10 meshes differ. |
| `Optimize`, `OptimizeIndexBuffers`, `OptimizeReorderVertexBuffer` | See below. |

**meshoptimizer is not linked.** meshoptimizer is a C library. The compiler lets a function call C code only if it declares `needs`, and each caller must declare it too. A library function cannot provide the service itself (tested on 2026-12-29). So `mesh.Optimize()` cannot keep the Unity signature. `OptimizeReorderVertexBuffer` and `Optimize` order the vertices by first use. `OptimizeIndexBuffers` does nothing. PRD-023 links Box3D in the same way, so a script that calls `Physics.Raycast` needs `needs` too (not tested).

## Open differences

- `BakeMesh` with `useTransform` true on a trail with rotation and scale differs from Unity.
- A trail with corner vertices and a turn of more than about 150 degrees differs at the corner before the turn.
- A line segment of zero length in the plane of the camera eye differs.

## Execution Phases

#### Phase 1: Mesh and primitives

**Status:** DONE
**Implementation:** Data model, calculations and primitives.

- [x] Primitives equal Unity — covers AC-2, AC-3, AC-5.

#### Phase 2: Lines and trails

**Status:** IN PROGRESS. 17 members are open.
**Implementation:** `LineRenderer` and `TrailRenderer`.

- [ ] The work list is complete — covers AC-1, AC-4.
