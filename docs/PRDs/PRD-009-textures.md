# PRD-009 — Textures, render textures and sprites

**Status:** NOT STARTED
**Priority:** P1 — Materials and 2D games need them.
**Complexity:** 5 (MEDIUM)
**Owner:** João
**Depends on:** PRD-006
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-009.md)

## Context

ThreeBlood loads and uploads textures. The Unity types do not exist.

## Solution

- `Texture2D` with formats, mipmaps, `SetPixels`, `GetPixels`, `Apply`, `ReadPixels`, `LoadImage`, `EncodeToPNG`. `Cubemap`, `Texture3D`, `Texture2DArray`.
- `RenderTexture` with descriptors, depth, anti-aliasing, `GetTemporary` and `active`. Rows start at the bottom, as in Unity.
- `Sprite` and `SpriteRenderer`: rectangles, pivots, borders, sliced and tiled modes, sorting layers and orders, masks.

**Files this lane owns:** `src/textures/`, `test/textures.mjs`, `test/textures/`, `test/golden/textures/`, `api/unity/checked/009.txt`

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 009` — Evidence: open.
- [ ] AC-2 [local] Pixels after set, get, mipmaps, filter and wrap modes equal Unity within 1 level. — proof: `node test/textures.mjs` — Evidence: open.
- [ ] AC-3 [local] 12 pictures with sprites and render textures match Unity on 99% of the pixels within 8 levels, browser and Linux. — proof: `node test/textures.mjs` — Evidence: open.
- [ ] AC-4 [local] 1,000 sprites with one texture draw in at most 4 draw calls. — proof: `node test/textures.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Textures

**Status:** NOT STARTED
**Implementation:** Data, upload, read back and render textures.

- [ ] Pixels equal Unity — covers AC-2.

#### Phase 2: Sprites

**Status:** NOT STARTED
**Implementation:** Sprites and their renderer.

- [ ] The work list is complete — covers AC-1, AC-3, AC-4.
