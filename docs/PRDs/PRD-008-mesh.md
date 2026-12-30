# PRD-008 — Meshes, primitives, lines and trails

**Status:** IN PROGRESS. AC-1 is open: 3 members wait or differ.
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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 008` — Evidence: open. 2026-12-30: 233 of 236 members accounted for, 3 are open ([Open members](#open-members)). No call form is missing. The command exits 1.
- [x] AC-2 [local] The primitives have the vertices, normals, tangents, UVs, indices and bounds of Unity. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: the six primitives equal Unity (`pSphere` to `plQuad`).
- [x] AC-3 [local] Recalculated normals, tangents and bounds, and combined meshes, equal Unity for 10 meshes. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: 10 recalculated meshes (`m0` to `m9`) and 10 combined meshes (`c0` to `c9`) equal Unity. The UV distribution metric is not part of this criterion and differs on 6 meshes.
- [x] AC-4 [local] `BakeMesh` of lines and trails has the Unity vertices for 10 shapes. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: 71 of 71 line and trail cases, 7,651 values, equal Unity.
- [x] AC-5 [local] A mesh with 100,000 vertices that changes each frame uploads its bytes once and allocates nothing. — proof: `node test/mesh.mjs` — Evidence: 2026-12-29: 10 changes of 100,000 vertices make 0 allocations. In Chrome with WebGPU, each frame writes 2,400,000 vertex bytes once and makes no new buffer.

## Decisions

- 2026-12-30 (ua006d). The Unity 6000.7 mesh buffer case and Node Wasm agree on 10 rows (177 values). Compare the target bits of both mesh properties and the returned views, one/two/four-bone data, inclusive sparse ranges, default and explicit shape order, and vertex offsets plus deltas. The fixture uses one frame per shape. Multiple frames, empty ranges, arbitrary weight truncation and device-side mutation of a mesh view remain unverified. Unity rejected Unlimited on the four-bone mesh. This engine returns an invalid handle for unsupported layouts.
- For the UV metric, a separate oracle probe with equal UV areas and ascending surface ratios 1 through 5 returned 4.618034 in both orders. Ratios 1 through 12 returned 9.791288. Neither the maximum nor a single mean plus standard deviation fits the existing ten meshes. Keep the six mismatches visible in the test totals and the three APIs open.

- The six primitives are byte tables in `src/mesh/shapes.blood`, not formulas. `node test/mesh/primitives.mjs` makes them from the Unity results, so they are exact.
- A conversion writes only the changed channels. A channel with the same size is written in place, in full. Part ranges of one channel are not uploaded.
- `Mesh` keeps the file `src/mesh/handle.blood` and its fields from PRD-006.
- Static texture mode gives the `Tile` result. The tested cases are equal.
- Script `List` fields cannot be passed where an array is expected. This is a limit of `tools/lower`.
- Files of other lanes that changed: `src/core/component.blood`, `src/core/primitive.blood`, `src/render/material.blood`, `src/render/renderer.blood`, `src/render/state.blood`, `src/player.blood`, `src/scripting/loop.blood`, `tools/lower/unity.blood`.
- Call forms and `Optimize` also changed `src/core/query.blood`, `src/textures/`, `src/package.blood`, `tools/lower/`, `tools/workspace`, `tools/native/build` and `tools/web/build`.

## Call forms and levels of detail

`node test/mesh-forms.mjs` compares 1,641 numbers and the console lines with Unity 6000.7. These rules are measured:

- A submesh is one block of indices. The block holds the levels of detail in level order, and the descriptor counts the whole block.
- A mesh with levels of detail takes only the triangle topology.
- A larger `lodCount` gives each new level the indices of level 0. A smaller one cuts each submesh after the last level that stays.
- A write to a level that shares its indices keeps the shared data and inserts the new indices after the lower levels.
- Writable mesh data keeps the levels of detail.
- `Optimize` uses the meshoptimizer library (`tools/meshopt/`, linked as `tools/box3d/` links Box3D). The order of the indices is not the order of Unity. The test compares the vertex count, the triangles of each submesh and the number of vertex transforms: at most 1.1 times that of Unity.

Two results differ from Unity, because Unity gives wrong values:

- `GetIndices(list, submesh, meshLod)`: Unity gives the list the size of level 0 and logs an error. The engine gives the indices of the level.
- A write after a smaller `lodCount`: Unity reads old data. The engine does not.

## Open members

| Members | Reason |
|---|---|
| `GetUVDistributionMetric`, `RecalculateUVDistributionMetric`, `RecalculateUVDistributionMetrics` | Unity gives a value that depends on the triangle order, with no public formula. The engine gives the largest ratio, without thin triangles (angles below 5 degrees) and ratios below 0.001. The 66 values of `test/particles/more.mjs` for simple meshes are equal. 6 of 10 larger meshes in `test/mesh.mjs` differ (u4 to u9), so the members stay open. |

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

**Status:** IN PROGRESS. 3 members are open.
**Implementation:** `LineRenderer` and `TrailRenderer`.

- [ ] The work list is complete — covers AC-1, AC-4.
