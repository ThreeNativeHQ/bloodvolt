# PRD-005 — Math: vectors, quaternions, matrices, curves, random

**Status:** IN PROGRESS — AC-1 and AC-3 pass. AC-5 fails. AC-2 and AC-4 are open for the reasons below.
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

- [x] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 005` — Evidence (2026-12-29): complete, exit 0. 6 members are `skip` with a reason in `api/unity/checked/005.txt`.
- [ ] AC-2 [local] Each function has at least 20 random inputs and the edge cases (zero, NaN, infinity, parallel, opposite) with the results of Unity. Floats differ by at most 1e-5 relative plus 1e-6 absolute. — proof: `node test/math.mjs` — Evidence (2026-12-29): 13105 cases, 308086 values pass, with the two looser limits of the Decisions. Outside the strict limit: 50 of 20000 `AnimationCurve.Evaluate` values (worst 2.0e-5) and 68 of 11200 `Gradient.Evaluate` values (worst one 8-bit step).
- [x] AC-3 [local] `Random` gives the first 1,000 values of Unity for 5 seeds, for `value`, `Range`, `insideUnitSphere`, `rotation` and `ColorHSV`. — proof: `node test/math.mjs` — Evidence (2026-12-29): `node test/math.mjs '^Random'`, 65 cases, 90500 values equal to Unity (seeds 0, 1, 42, -1, int.MaxValue).
- [ ] AC-4 [local] Curves and gradients give the Unity values at 200 points for 20 curves with each wrap mode. — proof: `node test/math.mjs` — Evidence (2026-12-29): 20 curves with 5 wrap modes and 20 gradients with 3 modes, 200 points each, pass with the two looser limits of the Decisions. Open for the same 118 values as AC-2.
- [ ] AC-5 [local] One million `Matrix4x4 * Matrix4x4` and `Quaternion * Vector3` calls do not allocate and are not slower than the 32-bit functions of `three` in the same build. — proof: `node test/math-speed.mjs` — Evidence (2026-12-29, Ryzen 9 5900X, load 4.0 to 5.5, default `--release` build, median of 21 runs of 1,000,000 calls, 3 repeats): **FAILS**. No allocation. `Matrix4x4 *` 9.9 to 10.6 ms against 5.4 to 6.1 ms (ratio 1.71 to 1.84). `Quaternion * Vector3` 5.1 to 5.5 ms against 4.0 to 4.3 ms (ratio 1.28 to 1.30). After the product reads and writes whole columns in memory: ratio 1.08 and 1.12 on the laptop, where the old code had 1.48 in the same test. Paired `f64` sums made the rotation slower (2.06 against 1.77). On 2026-12-30, on a quiet laptop (i5-7300U, 3 runs): `Matrix4x4 *` 11.77 ms against 10.05 ms (1.17), `Quaternion * Vector3` 8.05 ms against 6.93 ms (1.16, it was 1.55). The rotation now adds in 32 bits, and all 13,105 Unity cases stay equal. The shorter cross product form reaches 1.00, but gives `Infinity` where Unity gives `NaN` for a rotation with an infinite part, so it stays out. Two more redesigns of each stayed slower (see Decisions).

## Decisions

- **Speed of `Matrix4x4 *`.** The product runs by columns in SIMD (it was 14.1 ms as scalar code, 3.0 times `three`). LLVM made four loads of each column that comes from fields, so the code now takes the address of the matrix (`std.platform.Held`) and reads 4 columns. It is inlined into its caller. Unity has public fields `m00` to `m33`, so the storage stays. The disassembly of the old form shows stack stores for a copy of the left matrix and for a zero-initialized output, and 16 `v128.store` instructions against 5 in the `three` loop; `three` loads its arrays directly. Two redesigns were slower: one `Held` read and written in place gave ratio 1.23 (quiet laptop, 12.56 to 12.74 ms against 10.22 to 10.30 ms); precomputing the four columns before storing them back gave 1.312 on a slower run (21.09 ms against 16.08 ms, load 1.22). The box stays open: the field storage forces a copy of the left matrix that `three`'s array of four SIMD values does not have.
- **Speed of `Quaternion * Vector3`.** Unity computes the sums in `f64`. With `f32` sums, one `Pose.new` value was 5.4e-5 off. The matrix form does 18 multiplies and 21 adds/subtracts; the cross-product form does 15 multiplies and 15 adds/subtracts and reaches ratio 1.00 without a guard. The cross form gives `Infinity` where Unity gives `NaN` for a rotation with an infinite part, so it needs a fallback to the matrix form. Guards on all inputs (ratio 1.53), on the exponent bits of `tx * ty * tz - w` with an inline fallback (1.23, 8.96 ms against 7.29 ms), and with a `@cold` out-of-line fallback (1.42, 14.51 ms against 10.22 ms, load 1.22) are all slower than the 1.16 of the matrix form, so the matrix form stays.
- **Curve values that stay open.** `AnimationCurve.Evaluate` passes within 5e-6 times the largest key value plus 1e-5 relative. Strict limit still fails on 50 of 20,000 values. Pattern: 21 are unweighted Hermite values at wrapped Loop times (outside the key range; the wrapped local time differs by about 1e-6, probe: 13 to 14 of 65 two-key Loop points), and 29 are weighted Bezier values (weighted in/out segments, both inside and wrapped times; the exact root/operation order of Unity's solver and the weighted y evaluation differ by up to 2.6e-6; probe 10 could not identify the solver order). Probe 9 showed Loop evaluation can depend on earlier calls on the same curve, so the wrapped local time is not a pure function of the input time.
- **Weighted segments and times that are not finite.** Unity returns values that come from the branches of its solver. These inputs are not compared. This engine returns NaN for a NaN time.
- **PerceptualBlend in gamma space.** Unity rounds gamma-space output to bytes. This engine passes within one byte step there. Strict limit still fails on 68 of 11,200 values: 67 entries, all `GradientMode.PerceptualBlend` (mode 2) in Gamma or Uninitialized color space (`colorSpace` -1/0), one byte step near a byte boundary. A constant-key probe measured a threshold error of up to 0.044 byte (about 1.7e-4 gamma) in this gamma roundtrip; the same pipeline in Linear color space matches Oklab to 1e-6, so the error is in the gamma conversion path, not Oklab.
- **`Gradient.Equals`** compares the current keys. Unity also compares slots that an earlier, longer key list left behind.
- **`Mathf.SmoothDamp` and the other `SmoothDamp`** use the frame time as the default `deltaTime`. PRD-004 sets it with `setFrameDeltaTime`.
- **`Random`** starts with seed 0 until `InitState` runs. PRD-004 can seed it from the host.
- **`GeometryUtility.CalculateBounds`** stops on an empty array, as Unity throws.
- **`Matrix4x4` field order** is by columns, as Unity stores it.
- **`tools/lower` (PRD-002):** `value.Member__Type()` calls an overload by its full name again.
- **`src/core/values.blood` (PRD-003)** is removed: its stand-ins are replaced by these types.

## Execution Phases

#### Phase 1: Vectors, quaternions, matrices, Mathf

**Status:** IN PROGRESS
**Implementation:** Structs, operators and functions.

- [ ] Random inputs equal Unity — covers AC-2, AC-5.

#### Phase 2: Shapes, colors, random, curves

**Status:** IN PROGRESS
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1, AC-3, AC-4.
