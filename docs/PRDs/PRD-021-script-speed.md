# PRD-021 — Script speed: normal game scripts faster than Unity

**Status:** NOT STARTED
**Priority:** P0 — Scripts are most of the CPU time of a game.
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-004, PRD-020
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

The speed test of PRD-004 uses a script that adds to its own numbers. A special packed loop runs 10,000 of them in 0.009 ms. Normal scripts do not get that loop. The coordinator measured `bench/scripts/` in Node on the threads 0-5,12-17 at load 11:

| 10,000 scripts for each frame | p50 | p95 |
|---|---:|---:|
| `Mover`: `transform.position += Vector3.up * this.speed * Time.deltaTime` | 1.637 ms | 2.017 ms |
| `Chaser`: reads its target, moves, counts down, calls another script | 7.106 ms | 10.559 ms |

## Solution

- Profile first: how often one `Update` checks a handle, looks up a row address, a state root or `Time.deltaTime`, and copies the world value.
- Look up the row of a script once for each call and keep it while nothing can move the column. The build step knows which calls can add, destroy or instantiate. After such a call, look it up again.
- Let `transform` of a script be a direct link in its row, so that `transform.position += …` is one address and one write.
- Fields that hold another object or script keep their handle, and the check of the generation is one compare.
- Inline the small functions of `src/math/`, `src/core/translation.blood` and `src/scripting/` across the packages. Check the Wasm text, not only the time.
- No special case for a script of the test. The numeric loop of PRD-004 stays only if it is a result of the general rule.
- Keep every behavior of PRD-002, 003 and 004.

**Files this lane owns:** `tools/lower/`, `src/scripting/`, `src/core/translation.blood`, `src/core/component.blood`, `bench/scripts/`, `test/script-speed.mjs`

## Acceptance Criteria

- [ ] AC-1 [local] C# twins of `Mover`, `Chaser` and three more scripts (a spinner with `transform.Rotate`, a bullet with a life time that is destroyed and spawned, a script with a `List` field and a loop) run in the Unity IL2CPP server player, with p50 and p95. — proof: `test/script-speed.mjs` — Evidence: open.
- [ ] AC-2 [local] Each of the five takes at most half the CPU time of Unity IL2CPP for 10,000 scripts, on the same threads. — proof: `node test/script-speed.mjs` — Evidence: open.
- [ ] AC-3 [local] The positions after 600 frames equal Unity within 1e-3, and frames after warm-up allocate nothing. — proof: `node test/script-speed.mjs` — Evidence: open.
- [ ] AC-4 [local] `node test/scripts.mjs`, `node test/language.mjs`, `node test/objects.mjs` and `node test/object-speed.mjs` pass with unchanged limits. — proof: the four tests — Evidence: open.
- [ ] AC-5 [local] A test destroys, adds and instantiates scripts of the same type inside `Update`, and no call uses an old address. — proof: `node test/script-speed.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Measure

**Status:** NOT STARTED
**Implementation:** The C# twins, the red test and the profile.

- [ ] The test fails with the numbers above — covers AC-1.

#### Phase 2: Direct rows

**Status:** NOT STARTED
**Implementation:** One look-up for each call, direct transform link, inlined math.

- [ ] The test passes — covers AC-2, AC-3, AC-4, AC-5.
