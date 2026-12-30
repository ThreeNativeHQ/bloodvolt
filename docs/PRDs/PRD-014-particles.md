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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 014` — 583/601 checked. The inventory exits 1 with 18 open. The open members and their reasons are under Round 5.
- [ ] AC-2 [local] With constant values and no random part, positions, sizes, colors and counts equal Unity for 300 frames for each module. — proof: `node test/particles.mjs` — The combined velocity, force, spin, size and color case passes 300 frames. Plane bounce passes 60 steps. The masked world collision matches the position, velocity, lifetime, contact, and messages on both objects. The 300-frame axes, velocity limit, by-speed, force and velocity multipliers, and directional field cases pass. Both original 300-frame orbit runs pass. The third run changes axes at steps 100 and 200. All 900 components pass with a maximum error of 2.09e-7. Other module combinations remain open.
- [x] AC-3 [local] With random values, count, mean and spread over 10,000 particles are within 2% of Unity. — proof: `node test/particles.mjs` — Passed on CachyOS. Both counts 10,000. Size mean 2.007605 vs 2.000920, SD 0.579280 vs 0.576041. Box X RMS 1.147937 vs 1.149574. Sphere, hemisphere, circle and cone also pass for count, mean radius, RMS radius and mean absolute forward speed on the desktop. Round 3: the six solid shapes compare 100,000 particles (ten seeds of 10,000) on both sides at 2%. The largest deviation is 0.60% (cone volume).
- [ ] AC-4 [local] 100,000 particles with 5 modules take at most the CPU frame time of the Unity release player. — proof: `node test/particles-speed.mjs` — desktop speed runs disabled by NIGHT (exit 75).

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

### Rounds 3 and 4

`node test/particles/more.mjs` compares the new cases with Unity. They cover the noise field, force field drag, rotation and vector fields, body pushes, limit space, random force, emit overrides, shape sources and directions, the moving place over mesh edges, lifecycle, scaling, renderer view rules, ribbons and trail texture modes. Random cases compare ten seeds on both sides within 2%, with a floor of .01 for means near zero. All other values use the roadmap limit, 1e-6 plus 1e-5 relative. Five comparisons missed it at the end of round 4. All five now pass.

Other known differences from round 3

- A culled system restarts when a camera sees it. Unity batch mode renders no camera, so only the stop is compared.
- A body falls asleep sooner here than in Unity. The push test sets `sleepThreshold` to 0.
- A static collider behind a body that the particles ignore is missed for that step.

## Round 5

- Noise. At seed 42 the first X offset is 0.0857711. Adding 100 to the seed before adding position changed the sampled cell fraction. On step 2 at X = 0.51503265 the old low-quality Z velocity was −1.15202, Unity gave −1.15191. Add the shift to the sum of position, scroll and seed in f32. Also keep the unshifted X for the first High potential. All 1,044 values pass (77 misses before).
- Strip baking. Sweeping length and width isolated a blend between adjacent directions. The fraction is 1 minus the next segment length divided by twice the width, clamped to [0, 0.5]. Carry the second blended direction forward. The miter widens the strip, except for shallow turns where the dot product exceeds .99. The original zigzag improved from 24 misses to 0/61, the accelerated trail from 24 to 0/71 and three different widths from 26 to 0/93. The live player still draws separate instanced quads for trail segments.
- Orbit. A unit arm rotating around Y by .5/64 radians gave a cosine two f32 steps below the rounded mathematical value. A 257-point quarter-turn sweep and 12 speeds calibrate a ninth-degree sine in turns. Forming the complement first also accounts for the phase grid. The position check now runs inside the main test as well as the separate probe. All three 300-frame paths pass, including the changing-axis case (67 misses before).
- Emission and trails. The Editor accepts reading EmitParams.particle. Its remaining lifetime is 3 before emission and 7 after emission. GetTrails capacity follows the peak population in blocks of 32 with four slots per particle and a minimum of two blocks. The 10,000-particle system still reports 40,064 slots after clearing. Eight fresh systems check proceduralSimulationSupported after simulation.
- Stretch. The 84-value comparison toggles freeform stretching and rotation at a nonzero particle angle. Both the bake and the player use the two measured axes, which can shear. A second sweep with six velocities and two cameras misses 8/252 components by at most 1.23e-4. Using camera-space speed instead made it 14/252 and 1.82e-4. Kept the first result. The desktop reciprocal square root has limited precision and changes at bucket boundaries.

- Force field rotation. Independent random rotations around local X followed by Z match the means and mean squares of the Y and Z velocities for five settings. With both components set to one the predicted mean squares are .5595 and .3194. Unity gives .5581 and .3209. The first ten seeds gave a Z mean of .01097 for a symmetric distribution, so both populations use 40 seeds of 10,000.
- Color. With a color vertex stream, RGB (128,64,192) bakes as (55,13,134) in the active linear space and as (128,64,192) when conversion is disabled. All 32 color bytes pass.
- The detached ParticleSystem, ParticleSystemRenderer and ParticleSystemForceField constructors compare equal to null in Unity. All three return zero handles here.
- Pictures. All 15 scenes pass on Debian Intel in the browser and Linux. Pixel agreement ranges from 99.671875% to 100%. The four new scenes match 100%. In a scene without any SpriteMask, VisibleInsideMask hides the particle and VisibleOutsideMask draws it. The player still lacks mask volumes. Color conversion off produces RGB (188,137,225) instead of (128,64,192). The four transparent scenes count indexed quads separately from compositing.

### Remaining members

- Storage. After emitting 10,000 particles, Unity Profiler reports growth of 120,192 bytes for axis, 40,064 for mesh index and 160,256 for custom data. Repeating each call adds zero. Blood keeps the first two in the live buffer and uses Vec reserve for custom data. Matching the memory deltas remains unverified. The two static pre-mapped buffer calls control a pool owned by the Unity host. ThreeBlood provides no equivalent pool.
- Collision. Mode and gravitySource need 2D physics. The small collision scene showed no difference for maxCollisionShapes, quality or voxelSize, and the voxel cache is absent.
- Trails. generateLightingData and shadowBias need lit trail normals and shadows. splitSubEmitterRibbons needs grouping by parent emission.
- Renderer. shadowBias needs rendered shadows and sortingFudge needs cross-renderer sorting. enableGPUInstancing and supportsMeshInstancing need comparable mesh draw evidence. The camera in a headless bake gives no velocity to verify cameraVelocityScale.

## Decisions

- Round 5 retains the roadmap tolerance on all finite component comparisons. The remaining stretch sweep prints OPEN. No calibration uses a per-case answer table.

- The 320×180 Unity reference blurred the borders when enlarged, giving 98.83% agreement for quads. At native 1280×720, `node test/particles/picture.mjs` on Debian Intel graphics passed in Chromium and the Linux player. Both matched 100% for the three quads and 99.953125% for the trail within eight levels. The browser recorded one draw per system.
- A combined motion probe exposed doubled total velocity. The speed modifier scales distance traveled without changing the reported velocity.

- Unity 6000.7.0f1 produced the numeric and picture fixtures. The CPU test also checks playback and emit overrides, trigger kills, birth and death bursts, custom data, world-space motion, mesh bounds and trail snapshot counts. The field case sets gravity to zero to isolate directional force. The reset case sets Y and Z sizes explicitly.
- Orbit uses the radial direction after rotating the particle. The displacement and position tests pass at 60 and 64 Hz. Maximum absolute errors were 4.77e-7 and 6.56e-7. Each component must pass 1e-6 absolute plus 1e-5 relative.
- AC-1 excludes unverified calls even where the signatures compile. The CPU loop uses a dense particle buffer and scalar updates. Eight-wide SIMD is open.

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

- [ ] Constant values equal Unity — three 300-frame orbit cases pass. Full module coverage and AC-4 remain open.

#### Phase 2: Renderer and the rest

**Status:** IN PROGRESS
**Implementation:** Trails, sub emitters, collisions, renderer.

- [ ] The work list is complete — AC-3 passes. AC-1 still has the gaps listed in Round 5.
