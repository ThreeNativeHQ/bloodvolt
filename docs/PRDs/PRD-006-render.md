# PRD-006 — Cameras, renderers, materials and drawing

**Status:** NOT STARTED
**Priority:** P0 — Nothing is visible without it.
**Complexity:** 9 (HIGH)
**Owner:** João
**Depends on:** PRD-003, PRD-005
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-006.md)

## Context

ThreeBlood has a fast renderer with retained draw records, instancing and node materials. The Unity types that feed it do not exist.

## Solution

- `Camera` with all projections, viewport rectangles, clear flags, culling masks, depth order, target textures, and the screen, viewport and world conversions.
- `MeshRenderer`, shared and own materials, `MaterialPropertyBlock`, sorting, bounds and `isVisible`. `Material` with the property names of the Standard shader (`_Color`, `_MainTex`, `_Metallic`, `_Glossiness`, `_BumpMap`, `_EmissionColor`, …) and its keywords and modes.
- The look of the Standard shader and of `Unlit/Color`, `Unlit/Texture`, `Unlit/Transparent`, `Legacy Shaders/Diffuse`, `Sprites/Default` as ThreeBlood node materials. Fit them to measured Unity pictures and to the published formulas (GGX, Smith, Schlick, Disney diffuse). Do not read Unity shader source.
- `Graphics.DrawMesh`, `RenderMesh`, `RenderMeshInstanced`, `Blit`. `GL` immediate drawing, `Gizmos`, `LODGroup`, `QualitySettings`, `ComputeShader` and buffers with WGSL kernels.
- Objects with one mesh and one material draw as instances without a word from the author. Keep retained draw records valid between frames.

**Files this lane owns:** `src/render/`, `test/render.mjs`, `test/render/`, `test/golden/render/`, `test/render-speed.mjs`, `api/unity/checked/006.txt`

**Not in this PRD:** ShaderLab source files, surface shaders and scriptable render pipelines.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 006` — Evidence: open.
- [ ] AC-2 [local] Spheres with 5 × 5 metallic and smoothness values under one directional light match Unity on 99% of the pixels within 8 levels, browser and Linux. — proof: `node test/render.mjs` — Evidence: open.
- [ ] AC-3 [local] 20 scenes with cameras, viewports, layers, transparency order, property blocks and render modes match Unity on 99% of the pixels within 8 levels. — proof: `node test/render.mjs` — Evidence: open.
- [ ] AC-4 [local] 10,000 cubes with one material, all moving, take at most half the CPU frame time of the Unity release player. — proof: `node test/render-speed.mjs` — Evidence: open.

## Decisions

- 2026-12-29 (coordinator): The reference is the built-in pipeline and the Standard shader, because most public Unity code and training data uses them. URP comes after v1.

## Execution Phases

#### Phase 1: Camera, renderer, unlit

**Status:** NOT STARTED
**Implementation:** `Camera`, `MeshRenderer`, `Material`, unlit shaders and automatic instances.

- [ ] Camera and unlit pictures equal Unity — covers AC-3, AC-4.

#### Phase 2: Standard shader

**Status:** NOT STARTED
**Implementation:** The lit look with maps and modes.

- [ ] The sphere chart equals Unity — covers AC-2.

#### Phase 3: Graphics, GL, compute, quality

**Status:** NOT STARTED
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1.
