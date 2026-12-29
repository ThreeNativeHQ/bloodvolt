# PRD-016 — Canvas, RectTransform and text

**Status:** AFTER V1. João moved the 2D work that had not started out of v1 on 2026-12-29
**Priority:** P2 — Menus and a HUD need it.
**Complexity:** 6 (MEDIUM)
**Owner:** João
**Depends on:** PRD-009
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** `api/unity/api.json`, modules UI and TextRendering, and `RectTransform`

## Context

The engine has no user interface.

## Solution

- `RectTransform` layout with anchors, pivots and offsets. `Canvas` in its three modes, `CanvasGroup`, `CanvasRenderer`, `RectTransformUtility`.
- `Font`, `TextGenerator`, `TextMesh` with a free font. Link `stb_truetype` (github.com/nothings/stb, commit `2186693`, MIT or public domain, 56 KB for Wasm) for glyph metrics and images, as PRD-023 links Box3D, with no call to the host. In a test its advances equal FreeType in 6,110 of 6,110 cases after rounding to 26.6 first and then `(a + 32) >> 6`. It has no safety checks for broken fonts, so load only fonts that ship with the app. Compare glyph pixels and kerning with Unity first, because nobody has done that yet. `stb_rect_pack` can pack the glyph atlas.

**Files this lane owns:** `src/canvas/`, `test/canvas.mjs`, `test/canvas/`, `test/golden/canvas/`, `api/unity/checked/016.txt`

**Not in this PRD:** The uGUI package (`Button`, `Image`) and UI Toolkit. They come after v1.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 016` — Evidence: open, after v1.
- [ ] AC-2 [local] 40 layouts at 3 screen sizes have the Unity corners within 0.01 units. — proof: `node test/canvas.mjs` — Evidence: open, after v1.
- [ ] AC-3 [local] 8 pictures of canvases match Unity on 99% of the pixels within 8 levels, text excluded. — proof: `node test/canvas.mjs` — Evidence: open, after v1.
- [ ] AC-4 [local] A still canvas makes no new vertices. — proof: `node test/canvas.mjs` — Evidence: open, after v1.

## Decisions

- v1 is 3D only (João, 2026-12-29). Sprites were finished with PRD-009 and stay. Canvas, `RectTransform`, fonts, text, `SortingGroup` and `SpriteMask` come after v1, so v1 has no text API.

## Execution Phases

#### Phase 1: Layout and drawing

**Status:** NOT STARTED
**Implementation:** `RectTransform`, `Canvas`.

- [ ] Corners equal Unity — covers AC-2, AC-3, AC-4.

#### Phase 2: Text

**Status:** NOT STARTED
**Implementation:** Fonts and text.

- [ ] The work list is complete — covers AC-1.
