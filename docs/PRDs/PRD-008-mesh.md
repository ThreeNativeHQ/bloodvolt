# PRD-008 — Meshes, primitives, lines and trails

**Status:** NOT STARTED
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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 008` — Evidence: open.
- [ ] AC-2 [local] The primitives have the vertices, normals, tangents, UVs, indices and bounds of Unity. — proof: `node test/mesh.mjs` — Evidence: open.
- [ ] AC-3 [local] Recalculated normals, tangents and bounds, and combined meshes, equal Unity for 10 meshes. — proof: `node test/mesh.mjs` — Evidence: open.
- [ ] AC-4 [local] `BakeMesh` of lines and trails has the Unity vertices for 10 shapes. — proof: `node test/mesh.mjs` — Evidence: open.
- [ ] AC-5 [local] A mesh with 100,000 vertices that changes each frame uploads its bytes once and allocates nothing. — proof: `node test/mesh.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Mesh and primitives

**Status:** NOT STARTED
**Implementation:** Data model, calculations and primitives.

- [ ] Primitives equal Unity — covers AC-2, AC-3, AC-5.

#### Phase 2: Lines and trails

**Status:** NOT STARTED
**Implementation:** `LineRenderer` and `TrailRenderer`.

- [ ] The work list is complete — covers AC-1, AC-4.
