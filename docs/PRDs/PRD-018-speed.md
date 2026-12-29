# PRD-018 — Speed gate against the Unity release player

**Status:** NOT STARTED
**Priority:** P0 — Performance is half of the goal.
**Complexity:** 6 (MEDIUM)
**Owner:** João
**Depends on:** PRD-001
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

ThreeBlood has a stress scene and a gate tool (`tools/stress-gate.py`) with a quiet-machine rule. Unity has no arm yet, and other PRDs need Unity CPU times for their limits.

## Solution

- `rivals/unity/`: a Unity project made by script, and one command that builds a Linux IL2CPP release player (Mono when IL2CPP is not installed, and then say so) and runs one named case. It writes frame time, CPU main thread, render thread and GPU time, p50 and p95, as JSON.
- Micro cases for the other PRDs: 10,000 moving transforms at depth 1 and 8, 10,000 `Update` calls, 10,000 moving cubes, 1,000 falling boxes, 120 animated characters, 100,000 particles, 300 agents.
- The stress scene in Unity: 4,000 trees, 6,000 rocks, 120 houses, 600 props, 120 walking humanoids, one sun with four shadow cascades. Use the public assets of `.tools/threeblood/examples/stress/assets` with GPU instancing, the best settings a Unity developer would use.
- Then the same scene in Blood on this API, when PRD-007 and PRD-011 are merged.

**Files this lane owns:** `rivals/unity/`, `examples/stress/`, `tools/speed-gate`, `docs/performance/`, `test/speed.mjs`

## Acceptance Criteria

- [ ] AC-1 [local] One command builds the release player and runs each micro case. Three runs differ by at most 5% on a quiet machine. — proof: `tools/speed-gate unity --all` — Evidence: open.
- [ ] AC-2 [local] `docs/performance/README.md` has a table with the Unity numbers of each case, the settings, the machine and the load. — proof: `tools/speed-gate --table` — Evidence: open.
- [ ] AC-3 [local] The Unity stress scene matches the ThreeBlood stress picture in content: same objects, camera path and shadow setup. — proof: `tools/speed-gate unity stress --picture` — Evidence: open.
- [ ] AC-4 [local] The Blood stress scene has more frames per second than the Unity release player at 1280×720, three valid runs each. — proof: `tools/speed-gate --round` — Evidence: open.
- [ ] AC-5 [local] 10,000 moving transforms take at most half the time of the Unity IL2CPP player at depth 1 and 8. On 2026-12-29 this engine took 0.136 and 0.210 ms in Wasm, Unity IL2CPP 0.174 and 0.320 ms, Unity Mono 0.347 and 0.490 ms. PRD-003 and PRD-020 passed against Mono only. — proof: `tools/speed-gate --round transforms` — Evidence: open.

## Decisions

- 2026-12-29 (coordinator): This PRD has no API members, so it has no work list.

## Execution Phases

#### Phase 1: Unity player and micro cases

**Status:** NOT STARTED
**Implementation:** Build command, measuring script and the micro cases.

- [ ] The table has all micro cases — covers AC-1, AC-2.

#### Phase 2: Stress scene in Unity

**Status:** NOT STARTED
**Implementation:** Scene, camera path and picture.

- [ ] The picture has the same content — covers AC-3.

#### Phase 3: The round

**Status:** NOT STARTED
**Implementation:** The same scene in Blood, three runs each. Blocked until PRD-007 and PRD-011 are merged.

- [ ] The gate passes — covers AC-4, AC-5.
