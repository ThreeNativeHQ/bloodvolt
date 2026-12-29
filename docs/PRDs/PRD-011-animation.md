# PRD-011 — Animation: clips, Animator, skinned meshes

**Status:** NOT STARTED
**Priority:** P1 — Characters need it.
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-004, PRD-008
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-011.md)

## Context

ThreeBlood has a fused pass that samples and skins 120 characters in one go. Unity adds clips on components, state machines and blend trees.

## Solution

- `AnimationClip` with curves on any property, events and wrap modes. The legacy `Animation` component with layers, blending and queues.
- `Animator` with a controller made in code: states, transitions, parameters, layers, masks, blend trees, root motion, triggers, cross fades. The Editor asset does not exist here, so add the smallest builder and document it as a difference.
- `SkinnedMeshRenderer` with bones, blend shapes, quality and bounds on the deferred rig of ThreeBlood.

- Test [ACL](https://github.com/nfrechette/acl) (Animation Compression Library, MIT) in phase 3. It makes clips smaller and samples whole poses with SIMD. ThreeBlood already samples and skins 120 characters in one pass, so ACL stays only if AC-5 passes. The coordinator compiled its decompression for Linux: 38 KB, no C++ library needed. The Wasm link is not tested yet.
- Compress when the app is built, not when a clip loads. Clips that a script makes or changes (`SetCurve`) stay uncompressed.

**Files this lane owns:** `src/animation/`, `test/animation.mjs`, `test/animation/`, `test/golden/animation/`, `test/animation-speed.mjs`, `api/unity/checked/011.txt`

**Not in this PRD:** Humanoid retargeting and Playables.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 011` — Evidence: open.
- [ ] AC-2 [local] Poses of 6 clips, blends and layers equal Unity at 60 times within 1e-4. — proof: `node test/animation.mjs` — Evidence: open.
- [ ] AC-3 [local] The state log of an `Animator` with 8 states and 14 transitions equals Unity for 600 frames. — proof: `node test/animation.mjs` — Evidence: open.
- [ ] AC-4 [local] 120 animated characters take at most half the CPU frame time of the Unity release player. — proof: `node test/animation-speed.mjs` — Evidence: open.
- [ ] AC-5 [local] ACL against the ThreeBlood sampler with the clips of 120 characters: size in memory, time to sample all poses in Wasm and on Linux, and the largest pose error, which stays within the 1e-4 of AC-2. ACL is used if it is faster, or if it needs at most half the memory at the same speed. If not, it stays out and the numbers go here. — proof: `node test/animation-speed.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Clips and skin

**Status:** NOT STARTED
**Implementation:** Clips, `Animation`, skinned meshes.

- [ ] Poses equal Unity — covers AC-2, AC-4.

#### Phase 2: Animator

**Status:** NOT STARTED
**Implementation:** State machines, blend trees, root motion.

- [ ] The work list is complete — covers AC-1, AC-3.

#### Phase 3: Compressed clips

**Status:** NOT STARTED
**Implementation:** The ACL comparison, and the build step if ACL wins.

- [ ] The comparison is recorded and decided — covers AC-5.
