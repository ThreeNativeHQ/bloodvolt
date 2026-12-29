# PRD-020 — Object core speed: destroy, rotate, look up

**Status:** NOT STARTED
**Priority:** P0 — Each other part runs on this store.
**Complexity:** 7 (HIGH)
**Owner:** João
**Depends on:** PRD-003
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

PRD-003 made position changes fast: 10,000 moves take 0.14 ms, Unity takes 0.46 ms. The coordinator then measured the other daily operations in Node (`bench/objects/`, load 9 to 12, 24 threads):

| Operation | Time |
|---|---:|
| Destroy 10,000 objects in one frame | 1,575.8 ms |
| Set and read 10,000 rotations | 1.24 ms |
| Spawn and destroy 200 objects with 10,000 alive | 1.48 ms |
| 10,000 times `transform` and `gameObject` | 0.80 ms |

`destroy` moves all later rows of a column for each object, renumbers their slots, and searches the list of root objects. `world().edit` copies the whole `World` value in and out for each call.

## Solution

- Destroy in one pass: mark the rows, then compact each touched column once at the end of the frame. Iteration stays in creation order. `DestroyImmediate` and later reads in the same frame see the object as gone.
- Remove from a list of children without a search over all root objects.
- Keep rotation, scale and the world matrix as near to the transform row as the position is now. No copy of the store for one read or write.
- `transform`, `gameObject` and `GetComponent` as one load after the check of the handle.
- Keep the public contract of PRD-003: registration, hooks, handles, callback order. Other lanes build on it now.

**Files this lane owns:** `src/core/`, `bench/objects/`, `test/object-speed.mjs`

## Acceptance Criteria

- [ ] AC-1 [local] Unity release player numbers for the four operations, measured on this machine with the player of PRD-018. — proof: `test/object-speed.mjs` — Evidence: open.
- [ ] AC-2 [local] Each of the four operations takes at most half the CPU time of the Unity release player. Destroying twice as many objects takes at most 2.5 times as long. — proof: `node test/object-speed.mjs` — Evidence: open.
- [ ] AC-3 [local] The results of PRD-003 stay: `node test/objects.mjs` and `node test/transform-speed.mjs` pass with unchanged limits. — proof: both tests — Evidence: open.
- [ ] AC-4 [local] 10,000 frames that spawn and destroy 200 objects do not grow the memory. — proof: `node test/object-speed.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Measure

**Status:** NOT STARTED
**Implementation:** Unity numbers and the red test.

- [ ] The test fails with the numbers above — covers AC-1.

#### Phase 2: The store

**Status:** NOT STARTED
**Implementation:** Batch destroy, child lists, rotation rows, direct look-ups.

- [ ] The test passes — covers AC-2, AC-3, AC-4.
