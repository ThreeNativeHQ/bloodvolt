# PRD-019 — Sample game and v1 release

**Status:** NOT STARTED
**Priority:** P1 — One real game proves the parts together.
**Complexity:** 6 (MEDIUM)
**Owner:** João
**Depends on:** PRD-006, PRD-007, PRD-010, PRD-011, PRD-012, PRD-015, PRD-018
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

Each PRD tests its own part.

## Solution

- A small third-person game in Blood with this API: a character, physics objects, enemies, particles, sound, a score, win and lose. The source must read like a Unity tutorial.
- The same game in C# in Unity, for a side by side of the code and of the speed.
- The release check: a clean clone, the README steps, browser and Linux builds, and pictures.

**Files this lane owns:** `examples/game/`, `test/game.mjs`, `test/release.mjs`

## Acceptance Criteria

- [ ] AC-1 [local] A scripted play-through wins and loses in the browser and on Linux without an error. — proof: `node test/game.mjs` — Evidence: open.
- [ ] AC-2 [local] Each script of the game has the same structure as its C# twin. `docs/language.md` explains each difference. — proof: `node test/game.mjs` — Evidence: open.
- [ ] AC-3 [local] The game has a p95 frame time below 8.33 ms at 1920×1080 and below the Unity release player. — proof: `tools/speed-gate --round game` — Evidence: open.
- [ ] AC-4 [local] A clean clone builds and runs with the README steps. — proof: `node test/release.mjs` — Evidence: open.
- [ ] AC-5 [local] The status chart has no gray or amber cell in v1. — proof: `node tools/api-status.mjs --check` — Evidence: open.

## Decisions

- v1 has no text API (PRD-016 is after v1). The game shows score, win and lose with 3D objects, and its C# twin does the same (coordinator, 2026-12-29).

## Execution Phases

#### Phase 1: Game

**Status:** NOT STARTED
**Implementation:** The game and its C# twin.

- [ ] The play-through passes — covers AC-1, AC-2, AC-3.

#### Phase 2: Release

**Status:** NOT STARTED
**Implementation:** The clean clone check.

- [ ] The release check passes — covers AC-4, AC-5.
