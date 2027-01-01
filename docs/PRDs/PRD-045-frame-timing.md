# PRD-045 — Frame times that say what makes the game slow

**Status:** NOT STARTED
**Priority:** P2 — a slow game gives no number that says if the processor or the graphics card is the limit (AC-1, AC-3).
**Complexity:** 5 (MEDIUM)
**Owner:** João
**Depends on:** PRD-036 for phase 2 only, which changes `tools/cli/engine`
**Lane:** branch `frame-timing`, DeepSeek V4.1 Flash max. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

ThreeRT shows a panel that names the part that limits the frame. Unity has public names for the same thing, and we have none of them.

| Fact | Source |
|---|---|
| `FrameTimingManager` (6 members) and `FrameTiming` (12 members) are in the plan and 0 are done | `api/unity/api.json`, `docs/api/status.svg` |
| `AdaptivePerformance.PerformanceBottleneck` has the values `Unknown`, `CPU`, `GPU`, `TargetFrameRate` | `api/unity/api.json` |
| ThreeBlood measures the time of the graphics card with `GPUTimer.begin`, `end` and `result`. Without timestamps in the device the result stays empty | `.tools/threeblood/src/render/queries.blood:100` |
| The result of a timer arrives some frames later | same file, `pollQueries` |
| A running timer adds timestamp writes to each pass | same file, `stamps` |

ThreeBlood needs no change for this plan.

## Solution

1. **`FrameTimingManager`** with the public names: `CaptureFrameTimings`, `GetLatestTimings`, `GetCpuTimerFrequency`, `GetGpuTimerFrequency`, `GetVSyncsPerSecond`, `IsFeatureEnabled`, and the fields of `FrameTiming`. `Player.frame` and `Player.flush` give the times of the processor, and a ring of timers gives the time of the graphics card. The time that the host waits for the screen is not processor work and the engine does not measure it: `cpuMainThreadPresentWaitTime` and `cpuRenderThreadFrameTime` stay 0. A page has no clock inside a frame: there the time between two frames of the host is the frame time, and the processor part is that time minus the measured time of the graphics card.
2. **Cost only on use.** The measurement starts with the first `CaptureFrameTimings`. A game that does not call it has no timer and no clock read.
3. **A time that the device cannot measure is 0**, as the Unity documentation says for `gpuFrameTime`. The text output of step 5 writes `n/a`.
4. **The limit.** `Holder.Instance.PerformanceStatus.PerformanceMetrics.PerformanceBottleneck` and `PerformanceStatus.FrameTiming`, from averages of the last frames. `TargetFrameRate` when the game reaches its goal, `GPU` or `CPU` when that part takes at least 88% of a frame that misses the goal, and `Unknown` in all other cases. These types are marked "out of scope" in `tools/api-status.mjs`: move only the types that this PRD adds.
5. **`engine run --stats`** writes one line each second to the log: frames per second, processor time, graphics card time, the limit. The web page gets the same line in its console.

## Non-Goals

- A panel on the screen. A game can draw one with these names.
- Automatic changes of the quality (PRD-046).
- The other members of `AdaptivePerformance`: temperature, battery, boost.

## Acceptance Criteria

- [ ] AC-1 [local]: A scene with a slow script gives `CPU`, a scene with a heavy shader gives `GPU`, and an empty scene with a goal of 60 gives `TargetFrameRate`, in the Linux player and in Chrome. — proof: `node test/frameTiming.mjs` — Evidence: pending.
- [ ] AC-2 [local]: The number of results, their order, the limit of `numFrames` and the result before the first capture agree with the Unity player. — proof: `node test/frameTiming.mjs` with a recording of `tools/oracle/run` — Evidence: pending.
- [ ] AC-3 [local]: The measured time of a script that waits 20 ms is between 20 and 23 ms. With a shader of twice the work, `gpuFrameTime` grows by 1.6 to 2.4 times. — proof: `node test/frameTiming.mjs` — Evidence: pending.
- [ ] AC-4 [local]: Without a call of `CaptureFrameTimings`, a frame has the same graphics commands as before this PRD, and the case `stress` loses at most 1% in three pairs. — proof: `node test/frameTiming.mjs` and `tools/gpu-lock` with `tools/speed-gate blood stress` — Evidence: pending.
- [ ] AC-5 [local]: On a device without timestamps the game runs, `gpuFrameTime` is 0 and the limit is not `GPU`. — proof: `node test/frameTiming.mjs` with the feature removed in the page — Evidence: pending.
- [ ] AC-6 [local]: `engine run --stats` writes the line each second for Linux and for the web. Without the flag it writes none. — proof: `node test/cli.mjs stats` — Evidence: pending.

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| Frame times | game script → `FrameTimingManager` → `Player.frame` and `GPUTimer` | New | AC-2, AC-3 |
| The limit | game script → `Holder.Instance` → the same averages | New, one owner for the averages | AC-1 |
| The log line | `engine run --stats` → the same averages | New flag | AC-6 |

## Execution Phases

#### Phase 1: The times and the limit in a script

**Status:** NOT STARTED
**Files:** src/render/frameTiming.blood (new), src/player.blood, tools/api-status.mjs, test/frameTiming.mjs (new), test/frameTiming/ (new)
**Implementation:** Record the Unity behavior first and see the test fail. Use the public documentation and the oracle only. This phase touches no file of PRD-036.

- [ ] Scripts get correct times and the correct limit, and other games pay nothing. — proof: `node test/frameTiming.mjs` — covers AC-1, AC-2, AC-3, AC-4, AC-5.

#### Phase 2: The command

**Status:** NOT STARTED
**Files:** tools/cli/engine, tools/entry/entry.blood, test/cli.mjs, README.md
**Implementation:** Start after PRD-036 and PRD-043 are on `main`.

- [ ] The flag writes the line for both targets. — proof: `node test/cli.mjs stats` — covers AC-6.
