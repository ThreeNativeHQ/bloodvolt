# PRD-002 — Language layer: write Blood like C# for Unity

**Status:** NOT STARTED
**Priority:** P0 — Every game file and every other test program uses this spelling.
**Complexity:** 9 (HIGH)
**Owner:** João
**Depends on:** PRD-001
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

Blood 0.0.23 has no operator overloads, no function overloads, no inheritance, no `dyn`, no nested types and no property setters. The Unity API uses all of them on every line. ThreeBlood has a build step (`tools/lower/`, copied here) that rewrites property syntax in app files and keeps the error lines right.

## Solution

- Start with small compiler probes in `bench/language/`. Write in its README what Blood can express and what the build step must do.
- Extend `tools/lower/` for game files: bare names of `UnityEngine`, operators on Unity structs (`a + b`, `v * 2`, `q * v`, `==`, `-v`, `+=`), overload choice by argument count and types, nested types (`ParticleSystem.MainModule`), enum flags (`A | B`), numeric literals in `f32` slots, and chained property writes (`transform.position += v`, `transform.position.x` as in C#: reading works, writing a field of a struct property is an error in C#).
- Inherited members: `rigidbody.transform`, `camera.gameObject.name`, `boxCollider.enabled`. A handle of a derived type is accepted where the base type is expected.
- Generic calls: `GetComponent<T>()`, `AddComponent<T>()`, `Instantiate(prefab)` return the type `T`.
- The spelling of a script: a struct with public fields and the methods `Awake`, `Start`, `Update` and so on, without a registration call by the author. The build step writes what PRD-004 needs to call it.
- The spelling of `out`, `ref`, `null`, `as`, `is`, `yield return` and lambdas. Choose the form nearest to C# that Blood parses.
- Errors of the build step name the line and the column of the game file and the Unity member.

**Files this lane owns:** `tools/lower/`, `tools/workspace`, `bench/language/`, `test/language.mjs`, `test/language/`, `docs/language.md`

**Not in this PRD:** Full C# support. Only what a Unity game script needs.

## Acceptance Criteria

- [ ] AC-1 [local] A test game file with each spelling of the API rules table builds and gives the values that the same C# file gives in Unity. — proof: `node test/language.mjs` — Evidence: open.
- [ ] AC-2 [local] `docs/language.md` has one table with C# and Blood side by side for every construct above, each with a test. — proof: `node test/language.mjs` — Evidence: open.
- [ ] AC-3 [local] Ten wrong game files give an error with the right line, column and member name. — proof: `node test/language.mjs` — Evidence: open.
- [ ] AC-4 [local] The build step adds at most 1 s to a build of a game with 3,000 lines, and the rewritten code makes no allocation and no copy that hand-written calls do not make. — proof: `node test/language.mjs` — Evidence: open.
- [ ] AC-5 [local] The API rules table in ROADMAP.md has the final spelling of scripts, `out` and `null`. — proof: `grep -c 'PRD-002 fixes' ROADMAP.md` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Probes and decisions

**Status:** NOT STARTED
**Implementation:** Probe the compiler, fix the spelling of each construct, write `docs/language.md`.

- [ ] Each construct has a decision with a probe — covers AC-2.

#### Phase 2: Names, operators, overloads, inheritance

**Status:** NOT STARTED
**Implementation:** The rewrite step with its tests. Use small stand-in structs and handles in `test/language/`, because PRD-003 and PRD-005 run at the same time.

- [ ] Values equal the C# file — covers AC-1, AC-3.

#### Phase 3: Scripts and generic calls

**Status:** NOT STARTED
**Implementation:** The script spelling and the generated glue. Agree on the glue with PRD-003: `src/core/component.blood` there has the registration function.

- [ ] A script file builds — covers AC-1, AC-4, AC-5.
