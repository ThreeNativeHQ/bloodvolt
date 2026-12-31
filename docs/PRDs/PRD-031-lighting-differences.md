# PRD-031 — Seven differences in light and materials that a game shows

**Status:** NOT STARTED
**Priority:** P1 — a default scene with the procedural sky has another ambient color than in Unity (AC-1), and premultiplied glass is too bright (AC-3).
**Complexity:** 6 (MEDIUM)
**Owner:** João
**Depends on:** None
**Lane:** DeepSeek V4.1 Flash max. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

The lane of PRD-030 compared one scene with 12 features with Unity 6000.7.0f1 on 2026-12-31 (RTX 2080, 1280×720, 8 levels for each channel). It found seven differences and built its scene around them. The values below are its measurements. The lane of this PRD repeats each one first.

Files: `src/lights/skybox.blood` (`lightSkyProbe`), `src/lights/draw.blood:182`, `src/lights/standard.blood:93`, `src/lights/reflectionProbe.blood`, `src/animation/import.blood:23`.

## Solution

One small Unity project with a scene for each difference, through `tools/oracle/run`. First the red picture or value test, then the code. Clean room: only the public documentation, `api/unity/api.json` and results of `tools/oracle/run`.

## Non-Goals

- The one-pixel edges of shapes (0.78% of the picture in PRD-030).
- Speed work. A change here must not make the `cubes`, `characters` or `stress` case slower.

## Acceptance Criteria

- [ ] AC-1 [local] `AmbientMode.Skybox` with the procedural sky gives the ambient light of Unity: the near floor differs by at most 2 levels (now +3, +4, +10). — proof: `node test/lights/picture.mjs` — Evidence: pending.
- [ ] AC-2 [local] A metal sphere under the sky reflects as in Unity with `_Glossiness` 0.3, 0.5 and 0.8, for `AmbientMode` `Skybox`, `Flat` and `Custom`, and after `RenderSettings.skybox = null`. At most 2% of the pixels of the sphere differ by more than 8 levels (now 7.6% to 49.8%). — proof: `node test/lights/picture.mjs` — Evidence: pending.
- [ ] AC-3 [local] A Standard material with `_Mode` 3 (`_ALPHAPREMULTIPLY_ON`) has the color of Unity: `[161, 184, 210]` at the test point (now `[173, 216, 255]`). — proof: `node test/lights/picture.mjs` — Evidence: pending.
- [ ] AC-4 [local] A checker texture with 64 tiles at a grazing angle differs in at most 0.2% of the picture (now 0.88%), Bilinear and Trilinear. — proof: `node test/lights/picture.mjs` — Evidence: pending.
- [ ] AC-5 [local] `Animator.PlayInFixedTime` applies the time at the next update of the Animator, also with `speed = 0`, and at once with `Update(0)`. — proof: `node test/animation.mjs` — Evidence: pending.
- [ ] AC-6 [local] A mesh under a bone of an imported model has a `MeshRenderer`. `GetComponentsInChildren<Renderer>()` finds it, and a script can change its material. — proof: `node test/animation.mjs` — Evidence: pending.

## Integration Ledger

| Capability | Reachable consumer/trigger | Replaces / disposition | Evidence |
|---|---|---|---|
| Light and materials | `RenderSettings`, `Material` in every scene | Changes the present code | AC-1 to AC-4 |
| Animator and import | `Animator`, `Instantiate` of a model | Changes the present code | AC-5, AC-6 |

## Execution Phases

#### Phase 1: The animator and the import
**Status:** NOT STARTED
- [ ] AC-5 and AC-6 pass. — proof: `node test/animation.mjs`

#### Phase 2: Light and materials
**Status:** NOT STARTED
- [ ] AC-1 to AC-4 pass, and the pictures of `test/lights` and `test/render` stay as they were. — proof: `node test/lights/picture.mjs`, `node test/render/picture.mjs`
