# PRD-015 — Resources, JSON and saved data

**Status:** NOT STARTED
**Priority:** P1 — A game loads content and saves state.
**Complexity:** 4 (MEDIUM)
**Owner:** João
**Depends on:** PRD-004
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-015.md)

## Context

ThreeBlood loads glTF, pictures and sound from the `assets` folder of an app.

## Solution

- `Resources.Load`, `LoadAsync`, `LoadAll` for textures, audio, text and models from `assets/Resources`. The build step writes a list, so that `Load` can answer at once.
- A glTF file loads as a prefab `GameObject` with meshes, materials, skins and clips.
- `JsonUtility` for script and plain structs. `PlayerPrefs` in browser storage and in a file on Linux. `TextAsset`.

**Files this lane owns:** `src/assets/`, `test/assets.mjs`, `test/assets/`, `test/golden/assets/`, `api/unity/checked/015.txt`

**Not in this PRD:** Unity `.prefab`, `.unity` and `.asset` files.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 015` — Evidence: open.
- [ ] AC-2 [local] `JsonUtility` writes the same text as Unity for 15 types and reads it back. — proof: `node test/assets.mjs` — Evidence: open.
- [ ] AC-3 [local] A glTF character loads as a prefab, and 100 copies share meshes and materials. — proof: `node test/assets.mjs` — Evidence: open.
- [ ] AC-4 [local] `PlayerPrefs` survives a restart in the browser and on Linux. — proof: `node test/assets.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Data

**Status:** NOT STARTED
**Implementation:** JSON, preferences, text.

- [ ] Text equals Unity — covers AC-2, AC-4.

#### Phase 2: Resources and prefabs

**Status:** NOT STARTED
**Implementation:** Loading and glTF prefabs.

- [ ] The work list is complete — covers AC-1, AC-3.
