# PRD-012 — Input, screen, cursor and application

**Status:** NOT STARTED
**Priority:** P1 — A game needs keys and a screen.
**Complexity:** 4 (MEDIUM)
**Owner:** João
**Depends on:** PRD-004
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-012.md)

## Context

ThreeBlood delivers key, pointer and gamepad records with each frame.

## Solution

- `Input`: keys, mouse, axes with the default input settings of a new project (gravity, sensitivity, snap, dead zone), buttons, touches, joystick, text.
- `KeyCode` with all values. `Screen`, `Cursor`, `Display`, `Resolution`, `SystemInfo`, `Application` with its events.

**Files this lane owns:** `src/input/`, `test/input.mjs`, `test/input/`, `test/golden/input/`, `api/unity/checked/012.txt`

**Not in this PRD:** The Input System package.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 012` — Evidence: open.
- [ ] AC-2 [local] A recorded key and mouse script gives the Unity values of `GetKey`, `GetKeyDown`, `GetAxis` and `GetAxisRaw` for 300 frames. — proof: `node test/input.mjs` — Evidence: open.
- [ ] AC-3 [local] Browser and Linux give the same input log for the same events. — proof: `node test/input.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Input

**Status:** NOT STARTED
**Implementation:** Keys, axes, mouse, touch.

- [ ] The script equals Unity — covers AC-2, AC-3.

#### Phase 2: Screen and application

**Status:** NOT STARTED
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1.
