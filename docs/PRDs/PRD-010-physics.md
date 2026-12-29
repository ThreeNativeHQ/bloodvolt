# PRD-010 — Physics: rigid bodies, colliders, joints, queries

**Status:** NOT STARTED
**Priority:** P0 — Most games use it.
**Complexity:** 10 (HIGH)
**Owner:** João
**Depends on:** PRD-003, PRD-005
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-010.md)

## Context

There is no physics engine in Blood. Unity uses PhysX. Equal contact forces for each step are not a goal, equal behavior is.

## Solution

- Write a rigid body solver in Blood from published methods: sweep and prune or a dynamic tree, GJK and SAT, contact manifolds, a warm-started sequential solver with small substeps, islands and sleep, continuous collision. Packed arrays, four contacts at a time.
- `Rigidbody` with forces, modes, drag, constraints, interpolation, kinematic moves. `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, triggers, `PhysicsMaterial` with the Unity combine rules.
- All `Physics` queries with their overloads and `NonAlloc` forms. Layers and ignored pairs. Collision and trigger messages to scripts in the Unity order.
- `CharacterController`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `ConfigurableJoint`, `CharacterJoint`, `WheelCollider` friction data only.

**Files this lane owns:** `src/physics/`, `test/physics.mjs`, `test/physics/`, `test/golden/physics/`, `test/physics-speed.mjs`, `api/unity/checked/010.txt`

**Not in this PRD:** Articulations, cloth, vehicles, 2D physics.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 010` — Evidence: open.
- [ ] AC-2 [local] Free fall, slides, bounces and rolls follow Unity within 1% of the traveled distance for 5 s, with the documented material values. — proof: `node test/physics.mjs` — Evidence: open.
- [ ] AC-3 [local] A stack of 10 boxes, a pyramid of 55 boxes and a ragdoll come to rest, stay at rest for 30 s and end within 2 cm of Unity for the stack. — proof: `node test/physics.mjs` — Evidence: open.
- [ ] AC-4 [local] 1,000 random ray, sphere, box, capsule and overlap queries give the hits of Unity: same colliders, distance within 1 mm, normal within 1 degree. — proof: `node test/physics.mjs` — Evidence: open.
- [ ] AC-5 [local] Enter, stay and exit messages arrive in the same fixed step and order as in Unity for 20 scenes. — proof: `node test/physics.mjs` — Evidence: open.
- [ ] AC-6 [local] 1,000 falling boxes take at most the CPU time of the Unity release player for each fixed step. No allocation after warm-up. — proof: `node test/physics-speed.mjs` — Evidence: open.
- [ ] AC-7 [local] Two runs give equal bits in the browser and on Linux. — proof: `node test/physics.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Queries

**Status:** NOT STARTED
**Implementation:** Shapes, the tree, and all queries.

- [ ] Queries equal Unity — covers AC-4.

#### Phase 2: Solver

**Status:** NOT STARTED
**Implementation:** Bodies, contacts, materials, sleep, continuous collision.

- [ ] Motion and stacks equal Unity — covers AC-2, AC-3, AC-6, AC-7.

#### Phase 3: Messages, character, joints

**Status:** NOT STARTED
**Implementation:** The rest of the work list. Use a stand-in for messages until PRD-004 is merged.

- [ ] The work list is complete — covers AC-1, AC-5.
