# PRD-023 — Physics on Box3D

**Status:** IN PROGRESS
**Priority:** P0 — A finished engine is faster than our own solver and has more features.
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-010
**Replaces:** the open part of [PRD-022](done/PRD-022-physics-speed.md)
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

João on 2026-12-29: "lets not reinvent the wheel". The coordinator measured the pile of `bench/physics/Pile.cs` (1,000 and 5,000 boxes, 500 steps of 0.02 s, one thread, threads 0-5,12-17, exclusive lock, load 2 to 4, medians of the runs):

| Engine | 1,000 boxes p50 / p95 ms | 5,000 boxes p50 ms | License |
|---|---:|---:|---|
| Unity IL2CPP on Linux (PhysX, native, load 12) | 0.972 / 1.153 | 6.21 | – |
| **Box3D, native** | **0.785 / 0.948** | **3.52** | MIT, C17 |
| **Box3D, own Wasm build** | **1.682 / 2.006** | **7.18** | MIT, C17 |
| PhysX 5, npm Wasm | 2.507 / 2.981 | 10.89 | BSD-3, C++ |
| Rapier 0.21, npm Wasm SIMD | 2.978 / 4.344 | 15.93 | Apache-2.0, Rust |
| Our solver (PRD-022), Wasm | 4.000 / 4.641 | 17.50 | – |
| Jolt 1.1.2, npm Wasm, active steps 50 to 200 | 17.0 / 25.1 | 67.6 | MIT, C++ |

The Jolt package is built without SIMD, so its row does not show what Jolt can do. Box3D ends at a height of 9.5298 m on Linux and in Wasm, Unity at 9.5365 m. A Blood program with Box3D linked into the same Wasm module runs in Node with the same height. The working prototype and its build recipe are in `~/.cache/herdr-prd-fleet/unity-api/box3d-proto/`.

Box3D is version 0.1.0 and its author calls it alpha. Pin the commit.

## Solution

- `tools/box3d/`: a build script that fetches Box3D at commit `804557e`, checks its hash, and builds one static library for Linux and one for Wasm. Remove the last import (`poll_oneoff`), because the hosts do not supply it. Users of the engine need no C tools: publish both libraries with their hashes, or build them on the first use with the clang that ThreeBlood already needs.
- One C file with a flat interface: create and change bodies and shapes, step, and copy moved poses, events and query results through packed buffers. One call for each step, not one for each body.
- Keep the Unity API of `src/physics/` and its tests. Delete our grid, manifold, solver, packed rows, geometry and query code that Box3D replaces.
- Map: box, sphere, capsule, convex hull, triangle mesh and height field shapes, sensors for triggers, contact events, layers and ignored pairs as filters, friction and bounce combine modes through the mixing callbacks, `isBullet` for continuous detection, motion locks for constraints, Box3D joints for `HingeJoint`, `FixedJoint`, `SpringJoint`, `CharacterJoint` and `ConfigurableJoint`, the capsule mover for `CharacterController`.
- Use six Box3D substeps for Unity's default six solver iterations. See the stack measurements below.
- License text of Box3D in the repository and in the release.

**Files this lane owns:** `src/physics/`, `tools/box3d/`, `bench/physics/`, `test/physics.mjs`, `test/physics/`, `test/physics-speed.mjs`, `api/unity/checked/010.txt`

## Acceptance Criteria

- [ ] AC-1 [local] Linux: 1,000 falling boxes through the Unity API take at most 0.972 ms median and 1.153 ms p95 for each step. — proof: `bench/physics/player --compare` — Evidence: Three paired runs gave Linux 1.625259 ms median and 2.428053 ms p95 versus Unity 2.4562 and 4.1821 ms under the same exclusive lock. Linux was faster in each pair and exceeded both fixed limits.
- [ ] AC-2 [local] Wasm: the same step takes at most 1.9 ms median through the Unity API, so the API adds at most 13% to Box3D. The 0.972 ms of the native Unity player is printed next to it. — proof: `bench/physics/player --compare` — Evidence: Wasm 2.90843 ms median, 4.17773 ms p95 at load 18.14 / 22.52 / 18.83. The median exceeded 1.9 ms. Linux and Wasm reached 9.52769 m against the saved Unity 9.53651 m.
- [ ] AC-3 [local] `node test/physics.mjs` passes against the Unity values with unchanged limits. A limit that Box3D cannot meet stays open with its numbers. — proof: that test — Evidence: Exit 1. The maximum fall, slide and roll errors were 0.00000382, 0.00001812 and 0.0010281 m, all within 1%. Bounce missed by 0.347974 m at step 193 against 0.132534 m. The ramp missed by 0.139326 m and 5.68167° early against 0.1 m and 5°, then by 0.367212 m at rest against 0.3 m. Maximum stack error was 0.015812 m against 0.02 m. All 65 stack and pyramid bodies slept and stayed still. All 1,000 queries, 20 callback traces, property defaults, constraints, controller and ragdoll checks passed. Limits unchanged.
- [x] AC-4 [local] The browser and Linux give the same positions, bit for bit. — proof: `node test/physics.mjs` — Evidence: The 1,751 sampled rows of 276 floats matched Node byte for byte twice on Linux and twice in Chromium. The replay assertions run before reporting AC-3 differences.
- [x] AC-5 [local] Convex and triangle mesh colliders work, and the members left open in PRD-010 are checked. — proof: `node tools/api-status.mjs --prd 010` — Evidence: Exit 0, PRD-010 complete. After merging PRD-008, Wasm reached 1.00499 m on triangles and 0.99999 m on the convex hull versus Unity 1 m. The flat height field passed the 0.02 m limit.
- [x] AC-6 [local] A clean clone builds the example with physics in the browser and on Linux, and the Wasm module has no new imports. — proof: `node test/build.mjs` — Evidence: Exit 0 from an isolated checkout of the Git index with no Box3D cache. The build fetched the pin, built both targets with a falling Rigidbody and BoxCollider, checked zero Wasm imports and matched the Unity camera color on Linux and Chromium.
- [x] AC-7 [local] A sleeping pile of 1,000 boxes costs at most 0.02 ms for each step, and steps allocate nothing after warm-up. — proof: `bench/physics/player --compare` — Evidence: The paired run measured sleeping median 0.01230 ms and p95 0.01263 ms at load 16.85 / 22.18 / 18.74. Zero allocator calls and zero memory growth in 500 Wasm steps after 100 warm-up steps. The falling run grew by 3,866,624 bytes during warm-up. Earlier measurements exceeded the sleep limit under load.

## Decisions

- Use the Box3D commit 804557eb957ae77454c33f09b34a23bd4ffb0708. Build on first use with clang and the SHA-256 checked WASI 35 sysroot. The single-threaded Wasm link omits WASI sleeps. Both players carry LICENSE-Box3D.
- Put the extern service in the build’s private std.box3d. The service_wiring failure reproduced before the fix. Both targets now compile Update, FixedUpdate, OnCollisionEnter and a helper that use the four queries without a service declaration. The Wasm test runs the callbacks, invoking OnCollisionEnter explicitly. tools/link-c preserved all eight C symbols in both orders with the lane 009 codec declarations. Controller checks passed so Move keeps its existing sweep and synchronization.
- Retain Unity primitive sweep refinement, closest-point and penetration helpers. Box3D supplies world queries and the solver. Shape or joint definition changes rebuild the Box3D world. Mesh cooking is cached by asset ID, convexity and options. In-place asset changes do not invalidate it. Removed the temporary primitive adapter after PRD-008 landed.
- Test physical differences independently of byte replay. Keep the original limits and leave the Unity differences visible as test failures. Two performance changes defer event materialization and reuse Box3D solver storage. The allocation probe measures 500 steps after 100 warm-up steps.

- Box3D over PhysX: 1.5 times faster in Wasm and plain C, which Blood links directly. PhysX is the engine of Unity, but C++ needs a C++ runtime in the module.
- Box3D over Rapier: 1.8 times faster in Wasm in this test, and the pile comes to rest closer to Unity.

## Round 3 checks

- [x] The Unity Forms case covers three scalar arguments with and without ForceMode on AddForce, AddRelativeForce, AddTorque and AddRelativeTorque. The original build rejected the integer literals. The new overloads forward to the vector methods. The world and local accumulated forces and torques now match Unity for a 90° rotation.
- [x] CheckBox now preserves Unity’s layerMask spelling with four arguments and layermask with five. All four arities ran against Unity. MovePosition already takes the sole Vector3 form and the existing move case checks it. The PRD-025 comparison found no missing query forms. RunSimulationStages and BakeMesh accept every argument count. Their flag combinations use i32 masks as documented in api/unity/checked/010.txt. The explicit stage options case reached y = −0.003924 m.
- [ ] Bounce still exceeds the 0.132534 m limit. Reverted the single experiment. The bridge sampled velocity immediately before the restitution pass, used Box3D hit events above the threshold and moved each affected body by the change in velocity times dt. Step 43 overshot Unity at 0.62221 m versus 0.58318 m. Maximum error dropped from 0.347974 m to 0.274666 m at step 229. Stack error remained 0.015812 m, all 65 bodies slept, and Linux and Chromium each matched Node twice.
- [ ] Ramp remains open. At step 1 the box already spins at 1.1061 rad/s versus Unity 0.1566 rad/s while sliding. Both material coefficients are 0.6. This does not isolate static friction as the cause, so the anchor is unchanged.

The reverted experiment’s exclusive speed run measured Linux 1.70163 / 2.75899 ms at load 37.26 / 35.66 / 28.60 and Wasm 3.33134 / 5.20288 ms at 36.92 / 35.61 / 28.63 (median / p95). Both pile tops were 9.52769 m. Sleeping p95 was 0.02792 ms, above the limit. Warm allocations and memory growth stayed zero. The paired measurements below still describe the retained solver. AC-1 and AC-2 await the coordinator’s quiet run.

## Round 2 measurements

Gravity now enters velocity once before solving. With world gravity zero and four substeps, fall error went from 0.36847 m to zero. Slide still missed by 2.71829 m. The callbacks mix friction and restitution by the higher priority combine mode. Box3D exposes one friction coefficient. Approximate static contact from both bodies’ pre-gravity speeds and two friction anchors for aligned box faces. This reduced slide error to 0.00001812 m. The ramp still differs as the box tilts and the contact patch changes. The alignment test cannot reproduce Unity’s individual friction anchors.

Box3D applies restitution after the substep loop. One restitution iteration with the Unity threshold changed bounce error from 0.3720084 to 0.3720082 m. At step 43 the ball rose to 0.47355 m versus Unity 0.58318 m in the four-substep trial. The position lags because rebound velocity takes effect after position integration. Keep this difference visible.

At four substeps changing the contact damping ratio from 10 to 1 left about 0.0362 m stack error. One and two substeps gave 0.8071 and 0.1466 m. Six at the original 30 Hz gave 0.02504 m. Six at 50 Hz and damping ratio 2 passed at 0.015812 m. Box3D clamps frequency to one eighth of the substep rate. Use a larger sleep speed for gravity-driven bodies to accommodate residual contact velocity. Applying the same increase to free spinners failed the angular speed checks.

`xvfb-run -a bench/physics/player --compare` ran 500 steps per engine per pair, Unity first, one exclusive lock. This desktop needed libxml2-legacy on LD_LIBRARY_PATH for Unity’s linker. All times are milliseconds. The paired Unity player reached 9.50634 m. Its 0.02135 m difference from Box3D exceeds 0.02 m. The original saved Unity target remains unchanged.

| Pair | Load averages | Unity median / p95 | Linux median / p95 |
|---|---|---|---|
| 1 | 19.46 / 22.85 / 18.91 | 1.7841 / 2.4662 | 1.652279 / 2.839281 |
| 2 | 19.46 / 22.85 / 18.91 | 2.4562 / 4.5260 | 1.447620 / 2.428053 |
| 3 | 18.14 / 22.52 / 18.83 | 2.7131 / 4.1821 | 1.625259 / 2.333984 |
| Median | | 2.4562 / 4.1821 | 1.625259 / 2.428053 |

| Wasm profile | Load averages | Prepare µs | Solve µs | Finish µs |
|---|---|---|---|---|
| 1 | 15.58 / 20.28 / 18.34 | 359 | 3027 | 120 |
| 2 | 15.58 / 20.28 / 18.34 | 412 | 3647 | 146 |

## Round 1 measurements

All measurements used the exclusive GPU lock. The original solver failed the Unity budget at 4.870 / 7.090 ms Wasm median / p95, load 11.97 / 8.28 / 11.37. The first Box3D build measured 2.548 / 3.430 ms at load 12.69 / 12.42 / 10.65. The first redesign deferred Collision construction until read, except for subscribed streams. The second recycled aligned solver buffers and computed inverse inertia only for applied torque. A native allocation trace of the prototype found 260 Box3D requests totaling 1,853,248 bytes from steps 250 through 499 as the pile went to sleep.

`node bench/physics/profile.mjs` after deferred event construction, median microseconds per stage over 500 steps. Each stage is timed separately. Both runs reached 9.52551 m.

| Run | Load 1 / 5 / 15 | Prepare | Box3D step and events | Publish poses |
|---|---|---:|---:|---:|
| 1 | 12.80 / 12.44 / 10.68 | 350 | 1,893 | 105 |
| 2 | 12.80 / 12.44 / 10.68 | 347 | 1,919 | 104 |

The final 5,000-box Wasm diagnostic measured 11.083 / 17.263 ms at load 12.10 / 12.30 / 10.64. The top was 9.53692 m versus Unity 9.58421 m. The budget applies to 1,000 boxes.

After merging f53e380, the exclusive lock run at load 10.90 / 11.88 / 10.76 measured native 1.42305 / 2.23789 ms and Wasm 2.66380 / 4.22007 ms (median / p95). Both reached 9.52551 m. The second profile sample at load 9.90 / 11.80 / 10.70 measured 287 µs preparation, 2019 µs solve and 111 µs finish. The two redesigns above exhaust the lane limit.

## Execution Phases

#### Phase 1: Link and step

**Status:** DONE
**Implementation:** Library builds, the C file, bodies, box, sphere and capsule shapes, poses.

- [x] Node and Linux ran the 500-step pile through Physics.Simulate. Both reached 9.52769 m versus the saved Unity 9.53651 m — covers AC-1, AC-2, AC-4, AC-6, AC-7.

#### Phase 2: The rest of the API

**Status:** IN PROGRESS
**Implementation:** Events, queries, joints, controller, mesh shapes, and removal of the old solver.

- [ ] Ramp and bounce differences remain in AC-3 — covers AC-3, AC-5.
