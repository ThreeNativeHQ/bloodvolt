# PRD-022 — Physics speed: one step faster than PhysX

**Status:** NOT STARTED
**Priority:** P0 — One step of 1,000 boxes takes 6 ms, more than a third of a 60 FPS frame.
**Complexity:** 9 (HIGH)
**Owner:** João
**Depends on:** PRD-010
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

PRD-010 gives the right motion. The time does not fit: 1,000 falling boxes take 5.962 ms for each step (p95 7.134), Unity IL2CPP takes 0.972 ms (p95 1.153). `bench/physics/profile.mjs`, medians in µs: broad 73, narrow 1541, prepare 276, solve 3983, finish 124.

The coordinator read `src/physics/packed.blood`:

- A SIMD value holds the four points of one manifold. Each impulse is then added across the lanes, and body values change between `Vector3` and SIMD many times. That is scalar work in a SIMD form.
- The batches of a color form a linked list through `w.batches`, so the solver jumps through records of about 500 bytes.
- `physicsPass` branches on the pass number, on `support` and on the point count for each batch.
- Points are solved together as one block with scaled masses, not one after the other.

## Solution

- **Wide layout**: one block holds four manifolds with eight different bodies. Each field is one f32x4 over the four manifolds: normal, both tangents, friction, and for each of the four points the anchors, separation, masses and impulses. Unused lanes and points have zero mass.
- **Contiguous colors**: count the manifolds for each color, then place the blocks of a color next to each other. Bodies of one color are disjoint. Few overflow constraints run in a scalar loop.
- **Gather and scatter**: load the velocity rows of four bodies and transpose them, solve all points of the block, transpose back and store. Body rows are packed f32x4, 32 bytes for velocities and 32 bytes for deltas.
- One function for each stage without branches: warm start, solve with bias, relax, restitution. Prepare writes the blocks once for each step, not for each substep.
- Read the published material on this method: Erin Catto's articles "Solver2D" and "SIMD Matters". Do not read PhysX or Unity source.
- **Narrow phase**: test the cached axis first, and keep a manifold when the relative motion of the pair is small. Update its separations from the anchors only. A resting pile should run no SAT.
- **Prepare and finish**: only awake bodies, only packed rows. Write poses through the translation page in one pass.
- Measure after each step with the profile, and check the generated Wasm of the inner loop: no calls, no bounds checks, no copies of whole records.

**Files this lane owns:** `src/physics/`, `bench/physics/`, `test/physics-speed.mjs`

## Acceptance Criteria

- [ ] AC-1 [local] 1,000 falling boxes: median at most 0.972 ms and p95 at most 1.153 ms for each step on one thread. — proof: `node test/physics-speed.mjs` — Evidence: open.
- [ ] AC-2 [local] The profile table has all stages before and after each change. The solver costs at most 40 ns for each manifold and pass. — proof: `node bench/physics/profile.mjs` — Evidence: open.
- [ ] AC-3 [local] 1,000 sleeping boxes cost at most 0.02 ms for each step. — proof: `node test/physics-speed.mjs` — Evidence: open.
- [ ] AC-4 [local] `node test/physics.mjs` passes with unchanged limits, with equal bits in the browser and on Linux. — proof: that test — Evidence: open.
- [ ] AC-5 [local] 5,000 falling boxes in the Unity IL2CPP player and here, side by side. — proof: `node test/physics-speed.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Solver layout

**Status:** NOT STARTED
**Implementation:** Wide blocks, contiguous colors, gather and scatter.

- [ ] The solver meets its cost for each manifold — covers AC-2, AC-4.

#### Phase 2: The other stages

**Status:** NOT STARTED
**Implementation:** Narrow phase reuse, prepare, finish, sleep.

- [ ] The step meets the limit — covers AC-1, AC-3, AC-5.
