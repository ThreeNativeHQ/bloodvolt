# PRD-005 — Math: vectors, quaternions, matrices, curves, random

**Status:** NOT STARTED
**Priority:** P0 — Each other PRD uses these types.
**Complexity:** 5 (MEDIUM)
**Owner:** João
**Depends on:** PRD-001
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-005.md)

## Context

`three` has 64-bit classes with right-handed rules. Unity has 32-bit value structs with left-handed rules and its own Euler order.

## Solution

- `Vector2/3/4`, `Vector2Int/3Int`, `Quaternion`, `Matrix4x4`, `Color`, `Color32`, `Bounds`, `BoundsInt`, `Rect`, `RectInt`, `Ray`, `Plane`, `Pose` as `Copy` structs with `f32` fields. Compute with the same precision and order as the documentation says, so that results are equal and not only near.
- `Mathf` with all functions, `PerlinNoise`, `SmoothDamp`, color space functions, `GeometryUtility`.
- `Random`: the same sequence as Unity for the same seed. Derive the generator from its documentation (xorshift 128) and from measured output, not from source code.
- `AnimationCurve` with weighted tangents, wrap modes and `SmoothTangents`. `Gradient` with its modes. `ColorUtility` strings.
- Overloads and operators use the names in the API rules. PRD-002 maps the C# spelling to them, so test here with the library names.

**Files this lane owns:** `src/math/`, `test/math.mjs`, `test/math/`, `test/golden/math/`, `test/math-speed.mjs`, `api/unity/checked/005.txt`

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 005` — Evidence: open.
- [ ] AC-2 [local] Each function has at least 20 random inputs and the edge cases (zero, NaN, infinity, parallel, opposite) with the results of Unity. Floats differ by at most 1e-5 relative plus 1e-6 absolute. — proof: `node test/math.mjs` — Evidence: open.
- [ ] AC-3 [local] `Random` gives the first 1,000 values of Unity for 5 seeds, for `value`, `Range`, `insideUnitSphere`, `rotation` and `ColorHSV`. — proof: `node test/math.mjs` — Evidence: open.
- [ ] AC-4 [local] Curves and gradients give the Unity values at 200 points for 20 curves with each wrap mode. — proof: `node test/math.mjs` — Evidence: open.
- [ ] AC-5 [local] One million `Matrix4x4 * Matrix4x4` and `Quaternion * Vector3` calls do not allocate and are not slower than the 32-bit functions of `three` in the same build. — proof: `node test/math-speed.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Vectors, quaternions, matrices, Mathf

**Status:** NOT STARTED
**Implementation:** Structs, operators and functions.

- [ ] Random inputs equal Unity — covers AC-2, AC-5.

#### Phase 2: Shapes, colors, random, curves

**Status:** NOT STARTED
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1, AC-3, AC-4.
