# PRD-014 — Particle system

**Status:** NOT STARTED
**Priority:** P2 — Effects need it.
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-006
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-014.md)

## Context

Unity has a CPU particle system with 20 modules.

## Solution

- All modules on packed arrays, eight particles at a time where the host has SIMD. `MinMaxCurve` and `MinMaxGradient` in all modes.
- `Emit`, `Simulate`, `GetParticles`, `SetParticles`, sub emitters, trails, collisions with planes and with PRD-010 when it is merged.
- `ParticleSystemRenderer` in all modes with one instanced draw for each system.

**Files this lane owns:** `src/particles/`, `test/particles.mjs`, `test/particles/`, `test/golden/particles/`, `test/particles-speed.mjs`, `api/unity/checked/014.txt`

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 014` — Evidence: open.
- [ ] AC-2 [local] With constant values and no random part, positions, sizes, colors and counts equal Unity for 300 frames for each module. — proof: `node test/particles.mjs` — Evidence: open.
- [ ] AC-3 [local] With random values, count, mean and spread over 10,000 particles are within 2% of Unity. — proof: `node test/particles.mjs` — Evidence: open.
- [ ] AC-4 [local] 100,000 particles with 5 modules take at most the CPU frame time of the Unity release player. — proof: `node test/particles-speed.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Core and modules

**Status:** NOT STARTED
**Implementation:** Main, emission, shape and the over-lifetime modules.

- [ ] Constant values equal Unity — covers AC-2, AC-4.

#### Phase 2: Renderer and the rest

**Status:** NOT STARTED
**Implementation:** Trails, sub emitters, collisions, renderer.

- [ ] The work list is complete — covers AC-1, AC-3.
