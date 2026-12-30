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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 014` — 555/601 checked. The inventory exits 1 with 46 open. The open members and their reasons are under Round 3.
- [ ] AC-2 [local] With constant values and no random part, positions, sizes, colors and counts equal Unity for 300 frames for each module. — proof: `node test/particles.mjs` — The combined velocity, force, spin, size and color case passes 300 frames. Plane bounce passes 60 steps. The masked world collision matches the position, velocity, lifetime, contact, and messages on both objects. The 300-frame axes, velocity limit, by-speed, force and velocity multipliers, and directional field cases pass. Both original 300-frame orbit runs pass. Changing axes during a third run still drifts. Other module combinations remain open.
- [x] AC-3 [local] With random values, count, mean and spread over 10,000 particles are within 2% of Unity. — proof: `node test/particles.mjs` — Passed on CachyOS. Both counts 10,000. Size mean 2.007605 vs 2.000920, SD 0.579280 vs 0.576041. Box X RMS 1.147937 vs 1.149574. Sphere, hemisphere, circle and cone also pass for count, mean radius, RMS radius and mean absolute forward speed on the desktop. Round 3: the six solid shapes compare 100,000 particles (ten seeds of 10,000) on both sides at 2%. The largest deviation is 0.60% (cone volume).
- [ ] AC-4 [local] 100,000 particles with 5 modules take at most the CPU frame time of the Unity release player. — proof: `node test/particles-speed.mjs` — waits for a quiet PC.

## Round 2

- Debian Intel, browser and Linux, 1280×720, 8-level threshold. Grid sheet and stretch match 100%. Horizontal and vertical each match 99.9449%, mesh 99.9805% and separate trail material 99.6719%. A distinct trail material requires a second instanced draw. A shared source mesh and material retain one draw. With two distinct meshes both players match 99.9609% in two draws.
- The [velocity manual](https://docs.unity3d.com/es/current/Manual/PartSysVelOverLifeModule.html) describes the offset as the orbit center. Comparing the first step with and without radial velocity shows that Unity rotates the arm before adding radial travel. Final animated velocity at .1, .25, .5 and 1 second implies 4, 9, 17 and 34 equal integration steps. We now subdivide large variable steps. Thirteen short intervals show the measured angles lie near a grid of 2⁻²⁶ turns. Rounding the angle increment on this grid before rotation brings both accumulated paths inside the original gate.
- The [noise manual](https://docs.unity3d.com/ru/current/Manual/PartSysNoiseModule.html) describes curl noise from Perlin samples. The remapped case matches for 300 steps including changed per-axis multipliers. Round 3 replaced the approximate field with the measured one.
- Layer 12 box probe with two masks. Incoming velocity (1, −2, 0) becomes (.75, .75, 0) with .5 bounce and .25 dampening. Across six directions and two radii, the measured contact height divided by radius follows .849 + .151 times the incidence cosine. A smaller sphere sweep followed by travel along the reflected velocity matches the reference. Both receivers query the same contact through the project message interface.
- The extra populations use seed 42 and stratify the donut tube angle across each burst. They include box shell and edge, rectangle, single-sided edge, donut and cone volume. The 180° circle burst includes both arc endpoints. Baked trails match 122 vertices and restored bounds. On a fresh system, counting from negative start delay reproduces the 12 samples of time, total time and count through the end of non-looping emission.
- Unity exposes no particle lights as scene objects. We measured the light on a Standard material instead. Three overlapping particles, capped at two lights, produced the expected orange falloff in both players. At wall center Unity gave RGB (250,126,0) and both players gave (251,126,0).
- Per-vertex texture baking matches the reference over 14 population sizes, including the RFloat dimensions around the 64-vertex and 128-index allocation boundaries. The test reads the first quad and eight indices, including packed RGBA. The strip test also compares the head positions, UVs, packed color and first 24 indices of BakeTrailsTexture. Per-particle packing remains open. Allocate calls reserve the corresponding storage, but Unity reports no comparable reservation size.
- The layer 12 speed limits act on incoming speed. A speed of √5 survives a minimum of 1 even though the outgoing speed is below 1. A minimum of 3 or maximum of 0.5 kills it. Speed-based animation holds the last tile above the configured range. The seed probe checks that a repeated seed repeats the box position and a changed seed changes it.

### Additional checks

- All 300 frames of the separate-axis speed case compare velocity, position, size and rotation, including changed multipliers at frame 150. Drag subtracts speed per second. Velocity-dependent drag multiplies the loss by speed squared. Unity applied the same π/4 coefficient with size enabled for start sizes 1 and 2. Sizes outside this probe still need testing.
- A fresh edge emitter isolates the radius loop from the circle arc loop. The mesh emitter traverses the three vertices in alternating order, carrying their colors and normal offsets. The renderer test changes the mesh index and checks the resulting geometry with weights of one and zero. One instanced draw per source mesh. The sprite list test adds, replaces and removes frames and compares the UVs of both remaining frames.
- Trigger lists must be queried inside OnParticleTrigger. Unity returned empty lists after Simulate. The callback test measures all four event types, resolves the box through ColliderData and moves the first particle to trigger an exit. The field test compares velocity after replacing and removing influences and changing a layer mask. The new sub-emitter receives a three-particle birth burst with inherited size only at nonzero probability.
- A separate test switches rotation axes, offset and radial velocity at frames 100 and 200. The original fixed-axis tests use the full component tolerance, as does `node test/particles/orbit-axes.mjs`. The new Y rotation at 0.5 rad/s and 64 Hz produces a small contraction in Unity. The measured cosine is two float steps below the rounded mathematical cosine. 67 of 900 components lie outside the gate. These axis changes remain open.

- With two distance births per unit, Unity returns lifetimes 2 and 1.995 after moving one unit in 10 ms. Changing the multiplier to four gives 2.5 ms spacing. Counts across four moves are 2, 4, 8 and 12. The inherited velocity and lifetime multiplier probe gives (3, 0, 2) and 2 seconds.
- At capacity three, PauseUntilReplaced freezes lifetime while the particle keeps moving. LoopUntilReplaced returns a fourth particle at zero lifetime when the oldest finishes its last loop. Both positions and lifetimes match across five emissions per mode.
- A two-texel mesh mask checks point and bilinear color, alpha, UV channels and clipping. At the midpoint the bilinear start color is (128, 126, 0, 158). This small probe does not establish filtering for arbitrary texture formats. An explicit primary yellow separates trail tint from Unity's linear conversion of Color.yellow. The baked strip has 38 vertices, 22 with size-scaled lifetime and 34 after the source dies with dieWithParticles disabled.
- Four overlapping particles with regular light selection at ratio 0.5 and changed range and intensity multipliers matched the Unity wall in both players. The separate scene with three particles and a cap of two also passed.

### Round 3

`node test/particles/more.mjs` compares the new cases with Unity. They cover the noise field, force field drag, rotation and vector fields, body pushes, limit space, random force, emit overrides, shape sources and directions, the moving place over mesh edges, lifecycle, scaling, renderer view rules, ribbons and trail texture modes. Random cases compare ten seeds on both sides within 2%, with a floor of .01 for means near zero. All other values use the roadmap limit, 1e-6 plus 1e-5 relative. Five comparisons miss it and print `OPEN`.

Open members, 46:

- `NoiseModule.quality`, `octaveCount`, `octaveMultiplier`, `octaveScale`, `scrollSpeed`, `scrollSpeedMultiplier`, `sizeAmount`: about 7% of the values miss the roadmap limit, the worst by 1.15e-4. The noise coordinate is between 100 and 300, where one float step is 1.5e-5 or more. The curl slope multiplies that step. No float order tried so far gives Unity's last bits.
- Allocate calls (3), the pre-mapped buffer calls (2), `Trails.capacity`: Unity shows no reserved size or timing.
- `new` (3) and `proceduralSimulationSupported`: no visible effect to compare.
- `CollisionModule.mode`, `gravitySource`: both select 2D physics, which this engine does not have.
- `CollisionModule.maxCollisionShapes`, `quality`, `voxelSize`: they set the cost of Unity's cache. No result differs in a small scene.
- `EmitParams.particle`: the setter passes its test. Unity documents no getter, and the inventory needs one.
- Orbit members (11): closed with numbers in round 2. The changing-axis run still has 67 of 900 components outside the gate.
- `TrailModule.generateLightingData`, `shadowBias`, `splitSubEmitterRibbons`: need lit trails, shadows or sub emitter ribbons.
- `ForceField.rotationRandomness`: a random axis per particle from an unknown generator.
- `ParticleSystemRenderer`: `shadowBias`, `maskInteraction`, `sortingFudge` need shadows, sprite masks or cross renderer sorting. `applyActiveColorSpace`, `enableGPUInstancing`, `supportsMeshInstancing` change no pixel here. `freeformStretching`, `rotateWithStretchDirection` are not derived. `cameraVelocityScale` is written but untested, because a headless run gives no camera velocity.

Known differences:

- At a bend of a trail or a ribbon, Unity turns and widens the vertex pair by a rule that is not derived. This engine sets the pair across the segment, with the same width. Straight trails and ribbons match vertex for vertex. The zigzag case `ribbonBend` prints `OPEN`.
- A culled system restarts when a camera sees it. Unity batch mode renders no camera, so only the stop is compared.
- A body falls asleep sooner here than in Unity. The push test sets `sleepThreshold` to 0.
- A static collider behind a body that the particles ignore is missed for that step.

## Decisions

- The 320×180 Unity reference blurred the borders when enlarged, giving 98.83% agreement for quads. At native 1280×720, `node test/particles/picture.mjs` on Debian Intel graphics passed in Chromium and the Linux player. Both matched 100% for the three quads and 99.953125% for the trail within eight levels. The browser recorded one draw per system.
- A combined motion probe exposed doubled total velocity. The speed modifier scales distance traveled without changing the reported velocity.

- Unity 6000.7.0f1 produced the numeric and picture fixtures. The CPU test also checks playback and emit overrides, trigger kills, birth and death bursts, custom data, world-space motion, mesh bounds and trail snapshot counts. The field case sets gravity to zero to isolate directional force. The reset case sets Y and Z sizes explicitly.
- Orbit uses the radial direction after rotating the particle. The displacement and position tests pass at 60 and 64 Hz. Maximum absolute errors were 4.77e-7 and 6.56e-7. Each component must pass 1e-6 absolute plus 1e-5 relative.
- AC-1 excludes unverified calls even where the signatures compile. Noise without remapping, randomized light distribution, mesh surface sampling, ribbon trails and remaining module settings need further Unity effect tests. The CPU loop uses a dense particle buffer and scalar updates. Eight-wide SIMD is open.

- Unity does not specify the particle RNG sequence. Test the distribution with seed 42. Use the same timestep for deterministic comparisons.
- Nested types follow the roadmap. For example, `p.Emit(e,1)` takes `ParticleSystem_EmitParams`, while the inventory names only `EmitParams`. A Blood mutable slice covers both Unity particle buffer types.
- Component registration and the paired renderer require hooks in `src/core/component.blood`. The two player hooks in `src/player.blood` step once per frame and submit instances per camera. No changes under `src/render/`.
- Unity kept earlier size state in the collision probe after a randomized burst. A fresh system isolates the plane test. The reflected position includes the part of the step past contact.

- Measured rules, round 3. Noise is the curl of gradient noise potentials with Perlin's permutation: Low 1D, Medium 2D, High 3D. High shifts one potential by 100 before the frequency. Scroll adds before the frequency.
- A mesh vertex emitter in Loop or PingPong mode takes the next vertex for each birth and ignores the spawn speed. An edge emitter walks the edges, each triangle by its area. The spread steps the whole travel before the wrap.
- Prewarm ends at the float sum of 0.005 steps: 0.999999225 for a one-second loop. Births keep their exact times.
- Box thickness moves every axis of a shell or edge point toward the low corner by a random share.
- A limit stays. Where 10,000 samples give too much noise, both sides sample more. One seed gives a standard deviation near 1% of the donut mean, so the solid shapes use ten seeds.

## Execution Phases

#### Phase 1: Core and modules

**Status:** IN PROGRESS
**Implementation:** Main, emission, shape and the over-lifetime modules.

- [ ] Constant values equal Unity — covers AC-2, AC-4.

#### Phase 2: Renderer and the rest

**Status:** IN PROGRESS
**Implementation:** Trails, sub emitters, collisions, renderer.

- [ ] The work list is complete — covers AC-1, AC-3.
