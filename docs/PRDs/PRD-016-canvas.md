# PRD-016 — Canvas, RectTransform and text

**Status:** NOT STARTED
**Priority:** P2 — Menus and a HUD need it.
**Complexity:** 6 (MEDIUM)
**Owner:** João
**Depends on:** PRD-009
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-016.md)

## Context

The engine has no user interface.

## Solution

- `RectTransform` layout with anchors, pivots and offsets. `Canvas` in its three modes, `CanvasGroup`, `CanvasRenderer`, `RectTransformUtility`.
- `Font`, `TextGenerator`, `TextMesh` with a free font. The glyph images come from the host once for each font and size.

**Files this lane owns:** `src/canvas/`, `test/canvas.mjs`, `test/canvas/`, `test/golden/canvas/`, `api/unity/checked/016.txt`

**Not in this PRD:** The uGUI package (`Button`, `Image`) and UI Toolkit. They come after v1.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 016` — Evidence: open.
- [ ] AC-2 [local] 40 layouts at 3 screen sizes have the Unity corners within 0.01 units. — proof: `node test/canvas.mjs` — Evidence: open.
- [ ] AC-3 [local] 8 pictures of canvases match Unity on 99% of the pixels within 8 levels, text excluded. — proof: `node test/canvas.mjs` — Evidence: open.
- [ ] AC-4 [local] A still canvas makes no new vertices. — proof: `node test/canvas.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Layout and drawing

**Status:** NOT STARTED
**Implementation:** `RectTransform`, `Canvas`.

- [ ] Corners equal Unity — covers AC-2, AC-3, AC-4.

#### Phase 2: Text

**Status:** NOT STARTED
**Implementation:** Fonts and text.

- [ ] The work list is complete — covers AC-1.
