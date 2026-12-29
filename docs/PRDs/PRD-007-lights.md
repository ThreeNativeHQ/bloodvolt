# PRD-007 — Lights, shadows, ambient light and reflections

**Status:** NOT STARTED
**Priority:** P1 — The Standard shader needs them for its look.
**Complexity:** 7 (HIGH)
**Owner:** João
**Depends on:** PRD-006
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-007.md)

## Context

PRD-006 has one directional light without shadows.

## Solution

- `Light` with directional, point, spot and area types, range and falloff as measured, cookies, culling masks, intensity in the Linear color space, color temperature.
- Shadows: cascades, distance, bias, normal bias, strength, soft and hard. Use the static shadow cache of ThreeBlood.
- `RenderSettings`: ambient modes, fog modes, skybox. `ReflectionProbe` at run time. The procedural and the cubemap skybox.

**Files this lane owns:** `src/lights/`, `test/lights.mjs`, `test/lights/`, `test/golden/lights/`, `api/unity/checked/007.txt`

**Not in this PRD:** Baked light.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 007` — Evidence: open.
- [ ] AC-2 [local] Falloff of point and spot lights equals Unity at 50 distances and angles within 2 levels. — proof: `node test/lights.mjs` — Evidence: open.
- [ ] AC-3 [local] 12 scenes with shadows, fog, ambient light and skybox match Unity on 99% of the pixels within 8 levels, browser and Linux. Shadow edges are in the same place within 2 pixels. — proof: `node test/lights.mjs` — Evidence: open.
- [ ] AC-4 [local] A still scene draws no shadow map again. — proof: `node test/lights.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Lights and ambient

**Status:** NOT STARTED
**Implementation:** Light types, falloff, fog, ambient light and skybox.

- [ ] Falloff equals Unity — covers AC-2.

#### Phase 2: Shadows and probes

**Status:** NOT STARTED
**Implementation:** Shadow settings and reflection probes.

- [ ] Scenes equal Unity — covers AC-1, AC-3, AC-4.
