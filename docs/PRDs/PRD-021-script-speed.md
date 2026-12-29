# PRD-021 — Script speed: normal game scripts faster than Unity

**Status:** BLOCKED on AC-2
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

- [x] AC-1 [local] C# twins of `Mover`, `Chaser` and three more scripts (a spinner with `transform.Rotate`, a bullet with a life time that is destroyed and spawned, a script with a `List` field and a loop) run in the Unity IL2CPP server player, with p50 and p95. — proof: `test/script-speed.mjs` — Evidence: Unity 6000.7.0f1 IL2CPP Server returned all five timing pairs and 40,000 floats per case. See the table below.
- [ ] AC-2 [local] Each of the five takes at most half the CPU time of Unity IL2CPP for 10,000 scripts, on the same threads. — proof: `node test/script-speed.mjs` — Evidence: Open after the direct-row redesign. Bullet and PathSum fail both percentiles. The other three pass.
- [x] AC-3 [local] The positions after 600 frames equal Unity within 1e-3, and frames after warm-up allocate nothing. — proof: `node test/script-speed.mjs` — Evidence: All positions matched exactly. Maximum forward X error 9.78e-6. All five measured zero heap allocations and zero bytes of growth over frames 201–600.
- [x] AC-4 [local] `node test/scripts.mjs`, `node test/language.mjs`, `node test/objects.mjs` and `node test/object-speed.mjs` pass with unchanged limits. — proof: the four tests — Evidence: All four exited 0 with unchanged limits. Scripts matched 2,990 lifecycle events. Objects matched 200 edits × 50 objects. Language took 589.5 ms at load1 10.67. Object medians at load1 9.81 were 0.140/0.040/0.043/0.902 ms for rotate/getc/churn/wipe, ratio 2.049. During concurrent IL2CPP compilation at load1 24.44 language and object-speed initially failed at 1,442.6 ms and 0.260 ms rotate. Both passed in isolation.
- [x] AC-5 [local] A test destroys, adds and instantiates scripts of the same type inside `Update`, and no call uses an old address. — proof: `node test/script-speed.mjs` — Evidence: The mutation export returned 66 after 64 same-type additions and deferred destroys, an Instantiate and clone destruction. The clone saw 65 before the final source write.

### Final run of `node test/script-speed.mjs` (exit 1)

| 10,000 scripts | Unity p50/p95 ms | Wasm p50/p95 ms | Half-Unity limit ms | Load 1/5/15 |
|---|---:|---:|---:|---:|
| Mover | 0.7881/1.4086 | 0.0760/0.0967 | 0.3941/0.7043 | 9.97/14.34/11.91 |
| Chaser | 1.3633/4.0414 | 0.2494/0.3323 | 0.6817/2.0207 | 9.97/14.34/11.91 |
| Spinner | 1.0641/1.3295 | 0.3116/0.3290 | 0.5321/0.6648 | 9.97/14.34/11.91 |
| Bullet | 1.2265/4.9762 | 2.1370/3.3432 | 0.6133/2.4881 | 9.81/14.23/11.89 |
| PathSum | 0.9454/1.4066 | 0.5940/0.7586 | 0.4727/0.7033 | 9.81/14.23/11.89 |

## Decisions

- Compare the median and p95 of 400 frames after 200 warm-up frames. Use 16 ms simulated steps, the same CPU set (0–5,12–17) and the exclusive ThreeBlood lock. Measure the Unity Update window in the server and the entire Wasm frame including the host call. Compare all 10,000 positions and forward X after frame 600. Measure both Blood heap allocation count and Wasm memory growth.
- Stagger 120-frame bullet lifetimes. Create a fresh object and destroy the old one in both engines. Retain cleared component index tables and part vectors at their high-water mark. Sum eight list entries per update.
- Profile before changing the lowering. Instrumenting the second tick for 10,000 Mover / Chaser scripts counted 10,000 / 80,000 componentData calls, 50,000 / 90,000 checked links, 130,154 / 350,154 stateRoot calls, 10,001 / 20,001 deltaTime reads, 20,003 / 100,003 world accesses and 10,000 / 30,000 position resolutions.
- Direct views are for dense groups with known operations. Calls that can move a column use checked handles throughout the callback. The column base changes on growth and row offsets change during compaction. The transform link participates in clone remapping. WABT wasm2wat showed inline f32 vector math in the dense phase loops, a separate checked fallback and remaining rotation, hierarchy and list helper calls.
- Two shared files outside the lane changed. The existing test/scripts/build-speed accepts an isolated project and alternate C# driver. src/core/transform.blood routes root position stores through the resolved address and avoids composing identity rotations for single-axis Euler input. Public signatures are unchanged.
- The lane has no API entries. The API status tool rejects 021 as an unknown group.

## Execution Phases

#### Phase 1: Measure

**Status:** DONE
**Implementation:** The C# twins, the red test and the profile.

- [x] Red run of `node test/script-speed.mjs` rejected all five speed results and 99,960 Bullet allocations. Mover and Chaser measured 1.608/3.962 and 5.948/11.276 ms p50/p95 at load1 12.60 and 13.42. The original standalone harness measured 1.547/1.934 and 5.813/7.550 ms at load1 6.5 and 5.8.

#### Phase 2: Direct rows

**Status:** BLOCKED on AC-2
**Implementation:** One look-up for each call, direct transform link, inlined math.

- [ ] The test passes — open on AC-2. Bullet uses checked accesses across structural changes. PathSum still calls list helpers inside the loop. AC-3 through AC-5 passed.
