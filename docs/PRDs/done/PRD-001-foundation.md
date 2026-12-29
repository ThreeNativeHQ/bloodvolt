# PRD-001 — Foundation: dependency, builds, inventory, chart, reference tool

**Status:** DONE
**Priority:** P0 — Each lane starts from here.
**Complexity:** 5 (MEDIUM)
**Owner:** João
**Depends on:** none
**Lane:** coordinator

## Context

João, 2026-12-29: replicate the Unity API in Blood with ThreeBlood as a dependency, the same status chart, sliced PRDs and lanes, with the focus on the Unity API and performance.

## Solution

- ThreeBlood as a pinned release (`tools/setup`, `tools/threeblood.version`), and builds for the browser, Linux and Node.
- `tools/inventory/run`: the public names and parameters of UnityEngine 6000.7, by reflection. `tools/api-status.mjs`: the chart and the work lists.
- `tools/oracle/run`: C# cases in the real Unity Editor in play mode, with values and pictures.

## Acceptance Criteria

- [x] AC-1 [local] The smallest app builds and draws the background color of a Unity camera, in the browser and on Linux. — proof: `node test/build.mjs` — Evidence: exit 0, 2026-12-29.
- [x] AC-2 [local] The chart and the work lists come from the installed Unity 6000.7. — proof: `node tools/api-status.mjs --check` — Evidence: 4,776 members in v1, 7,674 after v1, 3,549 out of scope.
- [x] AC-3 [local] The reference tool writes values and a picture from Unity. — proof: `tools/oracle/run test/oracle <out>` — Evidence: exit 0 in 13.5 s, Standard shader, built-in pipeline, Linear color space.
- [x] AC-4 [local] The temporary project name is only in its folder name and in no file. — proof: `node test/naming.mjs` — Evidence: exit 0.

## Decisions

- 2026-12-29 (coordinator): The reference is Unity 6000.7.0f1, because it is installed on this machine.
- 2026-12-29 (coordinator): Clean room. The Unity reference source has a license that allows reading only, so no lane reads it.
- 2026-12-29 (coordinator): An enum is one cell of the chart. `KeyCode` alone has 339 values and would hide the real work.
- 2026-12-29 (coordinator): Built-in pipeline and Standard shader first, URP after v1.

## Execution Phases

#### Phase 1: Foundation

**Status:** DONE
**Implementation:** All tools above.

- [x] All four checks pass — covers AC-1 to AC-4.
