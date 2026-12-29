# PRD-003 — Objects, components, transforms and scenes

**Status:** NOT STARTED
**Priority:** P0 — Each other type hangs on GameObject and Transform.
**Complexity:** 9 (HIGH)
**Owner:** João
**Depends on:** PRD-001
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-003.md)

## Context

The player has an empty ThreeBlood scene and no Unity objects.

## Solution

- Handles with a generation: `Object`, `GameObject`, `Component`, `Behaviour`, `Transform`. A destroyed object compares as null, and a member call on it reports what Unity reports. `Destroy` acts at the end of the frame, `DestroyImmediate` at once.
- Component storage: one packed column store for each component type, with add, remove, find by GameObject and iterate in creation order. Other PRDs and game scripts register their types with one function in `src/core/component.blood`. Publish its signature in the PRD on the first day, because PRD-002, 004, 006 and 010 use it.
- `Transform`: local and world position, rotation, scale, Euler angles, matrices, parenting with and without the world pose, sibling order, `LookAt`, `Rotate`, `TransformPoint` and the others. Left-handed axes as in Unity. World matrices are computed only for changed branches.
- The bridge to ThreeBlood: a drawn object gets its world matrix in the right-handed axes of ThreeBlood in one packed pass, without an `Object3D` walk for each object.
- `Instantiate` with deep copies and remapped references, `Find`, tags, layers, `SetActive` rules, `SendMessage`, `DontDestroyOnLoad`, `SceneManager` with scenes made in code, `CreatePrimitive`.

**Files this lane owns:** `src/core/`, `src/player.blood`, `tools/entry/`, `test/objects.mjs`, `test/objects/`, `test/golden/objects/`, `test/transform-speed.mjs`, `api/unity/checked/003.txt`

**Not in this PRD:** Scene files of the Unity Editor.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 003` — Evidence: open.
- [ ] AC-2 [local] 200 random edits of a tree with 50 objects (parent, move, rotate, scale, order, destroy, activate) give the same poses, order and active states as Unity after each edit. — proof: `node test/objects.mjs` — Evidence: open.
- [ ] AC-3 [local] Destroyed objects compare as null and report errors as in Unity. A stale handle never reaches another object. — proof: `node test/objects.mjs` — Evidence: open.
- [ ] AC-4 [local] 10,000 moving transforms at depth 1 and depth 8 take at most half the CPU time of the Unity release player. No memory growth in 10,000 frames. — proof: `node test/transform-speed.mjs` — Evidence: open.
- [ ] AC-5 [local] A tree of colored cubes draws at the Unity places in the browser and on Linux. — proof: `node test/objects.mjs` — Evidence: open.

## Decisions

- 2026-12-29 (coordinator): The CPU time of Unity comes from a release player that PRD-018 builds. Until it exists, record the number of this engine and leave AC-4 open.

## Execution Phases

#### Phase 1: Handles, storage and registration

**Status:** NOT STARTED
**Implementation:** The state table, handles, component columns and the registration function.

- [ ] The signature is in this PRD, and two test components use it — covers AC-3.

#### Phase 2: Transform

**Status:** NOT STARTED
**Implementation:** All of `Transform` with the changed-branch update and the bridge to ThreeBlood.

- [ ] Random edits equal Unity — covers AC-2, AC-4, AC-5.

#### Phase 3: GameObject and scenes

**Status:** NOT STARTED
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1.
