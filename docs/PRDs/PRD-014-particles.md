# PRD-014 — Particle system

**Status:** IN PROGRESS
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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 014` — 299/601 checked. The inventory exits 1 with 302 open.
- [ ] AC-2 [local] With constant values and no random part, positions, sizes, colors and counts equal Unity for 300 frames for each module. — proof: `node test/particles.mjs` — The combined velocity, force, spin, size and color case passes 300 frames. Plane bounce passes 60 steps. The 300-frame axes, velocity limit, by-speed, force and velocity multipliers, and directional field cases pass. Orbit and remaining modules stay open.
- [x] AC-3 [local] With random values, count, mean and spread over 10,000 particles are within 2% of Unity. — proof: `node test/particles.mjs` — Passed on CachyOS. Both counts 10,000. Size mean 2.007605 vs 2.000920, SD 0.579280 vs 0.576041. Box X RMS 1.147937 vs 1.149574. Sphere, hemisphere, circle and cone also pass for count, mean radius, RMS radius and mean absolute forward speed on the desktop.
- [ ] AC-4 [local] 100,000 particles with 5 modules take at most the CPU frame time of the Unity release player. — proof: `node test/particles-speed.mjs` — waits for a quiet PC.

## Decisions

- The 320×180 Unity reference blurred the borders when enlarged, giving 98.83% agreement for quads. At native 1280×720, `node test/particles/picture.mjs` on Debian Intel graphics passed in Chromium and the Linux player. Both matched 100% for the three quads and 99.953125% for the trail within eight levels. The browser recorded one draw per system.
- A combined motion probe exposed doubled total velocity. The speed modifier scales distance traveled without changing the reported velocity.

- Unity 6000.7.0f1 produced the numeric and picture fixtures. The CPU test also checks playback and emit overrides, trigger kills, birth and death bursts, custom data, world-space motion, mesh bounds and trail snapshot counts. The field case sets gravity to zero to isolate directional force. The reset case sets Y and Z sizes explicitly.
- Orbit uses the radial direction after rotating the particle. The displacement test passes at 60 and 64 Hz. Accumulated positions exceed the component tolerance in 92 and 12 samples respectively (maximum errors 9.48e-6 and 3.16e-6). Keep those members out of the checked file.
- AC-1 excludes unverified calls even where the signatures compile. Noise, lights, texture sheets, several shapes and collision events need simulation or rendering work. Mesh and trail variants, stream selection, texture baking and remaining module settings need Unity effect tests. The renderer currently shares the system material with trail segments. The CPU loop uses a dense particle buffer and scalar updates. Eight-wide SIMD is open.

- Unity does not specify the particle RNG sequence. Test the distribution with seed 42. Use the same timestep for deterministic comparisons.
- Nested types follow the roadmap. For example, `p.Emit(e,1)` takes `ParticleSystem_EmitParams`, while the inventory names only `EmitParams`. A Blood mutable slice covers both Unity particle buffer types.
- Component registration and the paired renderer require hooks in `src/core/component.blood`. The two player hooks in `src/player.blood` step once per frame and submit instances per camera. No changes under `src/render/`.
- Unity kept earlier size state in the collision probe after a randomized burst. A fresh system isolates the plane test. The reflected position includes the part of the step past contact.

## Execution Phases

#### Phase 1: Core and modules

**Status:** IN PROGRESS
**Implementation:** Main, emission, shape and the over-lifetime modules.

- [ ] Constant values equal Unity — covers AC-2, AC-4.

#### Phase 2: Renderer and the rest

**Status:** IN PROGRESS
**Implementation:** Trails, sub emitters, collisions, renderer.

- [ ] The work list is complete — covers AC-1, AC-3.
