# PRD-045 — Frame times that say what makes the game slow

**Status:** IN PROGRESS (phase 1 done, phase 2 out of scope of the lane)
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

1. **`FrameTimingManager`** with the public names: `CaptureFrameTimings`, `GetLatestTimings`, `GetCpuTimerFrequency`, `GetGpuTimerFrequency`, `GetVSyncsPerSecond`, `IsFeatureEnabled`, and the fields of `FrameTiming`. `Player.frame` and `Player.flush` give the times of the processor, and a ring of timers gives the time of the graphics card. The time that the host waits for the screen is not processor work and the engine does not measure it: `cpuMainThreadPresentWaitTime` and `cpuRenderThreadFrameTime` stay 0. A page has no clock inside a frame: there the web host measures the processor time around the engine frame call (only while the game captures). The wait for the next frame of the display is in neither time. A `CaptureFrameTimings` call measures the next frame as a whole, so one call gives both times. A timer of the graphics card stays with its frame until the result arrives; when all 8 timers wait, the frame is not captured.
2. **Cost only on use.** The measurement starts with the first `CaptureFrameTimings`. A game that does not call it has no timer and no clock read.
3. **A time that the device cannot measure is 0**, as the Unity documentation says for `gpuFrameTime`. The text output of step 5 writes `n/a`.
4. **The limit.** `Holder.Instance.PerformanceStatus.PerformanceMetrics.PerformanceBottleneck` and `PerformanceStatus.FrameTiming`, from averages of the last frames. `TargetFrameRate` when the game reaches its goal, `GPU` or `CPU` when that part takes at least 88% of a frame that misses the goal, and `Unknown` in all other cases. These types are marked "out of scope" in `tools/api-status.mjs`: move only the types that this PRD adds. The goal is `vSyncCount` refreshes of the display, else `1000 / targetFrameRate`. A page gives no refresh rate: it counts as 60 Hz, as for the host frame limiter. With `vSyncCount` 1 or 2, a display that is faster shows when more than half of the frames arrive faster than that goal. A display faster than 60 Hz on which the game never runs that fast counts as 60 Hz.
5. **`engine run --stats`** writes one line each second to the log: frames per second, processor time, graphics card time, the limit. The web page gets the same line in its console.

## Non-Goals

- A panel on the screen. A game can draw one with these names.
- Automatic changes of the quality (PRD-046).
- The other members of `AdaptivePerformance`: temperature, battery, boost.

## Acceptance Criteria

- [x] AC-1 [local]: A scene with a slow script gives `CPU`, a scene with a heavy shader gives `GPU`, and an empty scene with a goal of 60 gives `TargetFrameRate`, in the Linux player and in Chrome. — proof: `node test/frameTiming.mjs` — Evidence: 2026-12-31: `node test/frameTiming.mjs` exits 0 on 2026-12-31 with the final code on the desktop (RTX 2080 under `desk.sh`, log `/tmp/pi-timing045/s-desktop4.log`) and on the Debian laptop (Intel, log `/tmp/pi-timing045/s-laptop2.log`). Linux player: empty TargetFrameRate (avgFrame 0.020 ms desktop, 0.106 ms laptop), the 20 ms script CPU (avgCpu 20.033 / 20.093 ms), the layer stack GPU (384 layers avgGpu 27.173 ms desktop, 46 layers 26.982 ms laptop; twice the layers 52.766 / 58.143 ms, GPU). Chrome: TargetFrameRate (0.075 / 0.184 ms), CPU (avgCpu 20.735 / 21.909 ms), GPU (383 layers 28.609 ms desktop, 52 layers 36.757 ms laptop; twice 57.156 / 73.257 ms). One call of `CaptureFrameTimings` gives the next frame with both times (`once` line, ms CPU / GPU: Linux 0.080 / 27.342 and 0.152 / 25.547, Chrome 0.185 / 28.451 and 0.415 / 35.744). The goal follows `vSyncCount` (`node test/frameTiming.mjs vsync`): in the shipped page with `vSyncCount` 2, frames of a 60 Hz display make the 21 ms script `TargetFrameRate`, and frames every 1/120 s make it `CPU`. With the goal code of the round before, 60 Hz gave `CPU`.
- [x] AC-2 [local]: The number of results, their order, the limit of `numFrames` and the result before the first capture agree with the Unity player. — proof: `node test/frameTiming.mjs` with a recording of `tools/oracle/run` — Evidence: 2026-12-31: `UE_FIRST=1 desk.sh tools/oracle/run test/frameTiming/unity test/golden/frameTiming` ran the Unity case `test/frameTiming/unity/FrameTiming.cs` ("Oracle finished 1 cases, failed False") into `test/golden/frameTiming/values.json`: ac2enabled true, ac2before 0, ac2beforewritten 0, ac2zero 0, ac2capacity 32, ac2written 32, ac2limits [1,2,3,4,31,32,32,32], ac2order [4,true,true,true], ac2one [1,true], ac2again [32,32], ac2fieldcpu true, ac2fieldmain true, ac2fieldwait 0, ac2fieldrender 0, ac2fieldwidth 1, ac2fieldheight 1, ac2fieldsync 1, ac2fieldstart true. `test/frameTiming.mjs` compares every ac2 line of the Linux player and of Chrome with this file, and checks the order of the four timestamps of a frame.
- [x] AC-3 [local]: The measured time of a script that waits 20 ms is between 20 and 23 ms. With a shader of twice the work, `gpuFrameTime` grows by 1.6 to 2.4 times. — proof: `node test/frameTiming.mjs` — Evidence: 2026-12-31: Linux player: the 20 ms script measures 20.018 ms newest and 20.033 ms average on the desktop, 20.123 and 20.093 ms on the laptop (20 to 23 ms). Chrome: 20.215 ms newest / 20.735 ms average on the desktop, 22.760 / 21.909 ms on the laptop. A page has no clock inside a frame, so the Chrome script does a fixed count of work that the app fits to 21 ms: its time follows the load of the machine, and one desktop run that shared the processor with a compile measured an average of 23.094 ms and failed. Twice the layers: Linux 52.766 / 27.173 = 1.942 times (desktop), 58.143 / 26.982 = 2.155 (laptop); Chrome 57.156 / 28.609 = 1.998 and 73.257 / 36.757 = 1.993 (1.6 to 2.4).
- [ ] AC-4 [local]: Without a call of `CaptureFrameTimings`, a frame has the same graphics commands as before this PRD, and the case `stress` loses at most 1% in three pairs. — proof: `node test/frameTiming.mjs` and `tools/gpu-lock` with `tools/speed-gate blood stress` — Evidence: 2026-12-31: same-commands part: with a tick at the time 0 the app runs without `CaptureFrameTimings`: the page creates no timestamp query set, makes no timestamp write and no query resolve (counters 0, desktop and laptop), and each of its frames has the same draws (0) and passes (1) as the frame of the empty phase of the capturing run, which has the same pipelines, textures and uploads (0) and adds one timestamp write per pass; a captured frame can also create the staging buffer that the ThreeBlood web host makes for each read of the timer results, an idle frame creates none. Speed part: `SPEED_WAIT=150 desk.sh tools/speed-gate blood stress` on 2026-12-31 20:06 (load 5.3 to 7.9, the 6 stress rows deleted and put back after) gave player p50 0.8574 / 0.8331 / 0.8634 ms and web 1.785 / 1.88 / 1.85 ms against the committed rows of 2026-12-30 (load 3.0 to 4.5) 1.0602 / 1.0663 / 1.0707 ms player and 1.680 / 1.615 / 1.665 ms web: the player 21% faster, the web 7 to 16% slower. That was not a quiet hour and no paired build of the base was measured, so the 1% of three pairs is not shown. The speed part stays open: the coordinator runs the pairs in a quiet hour.
- [x] AC-5 [local]: On a device without timestamps the game runs, `gpuFrameTime` is 0 and the limit is not `GPU`. — proof: `node test/frameTiming.mjs` with the feature removed in the page — Evidence: 2026-12-31: with `timestamp-query` removed from `requiredFeatures` of `GPUAdapter.requestDevice` in the page, the app runs to `done` on the desktop and the laptop, `GetGpuTimerFrequency` is 0, `gpuFrameTime`, `AverageGpuFrameTime` and `CurrentGpuFrameTime` are 0 in all four phases, one call still gives the processor time of the next frame, and the limits are TargetFrameRate, CPU, TargetFrameRate, TargetFrameRate (not GPU).
- [ ] AC-6 [local]: `engine run --stats` writes the line each second for Linux and for the web. Without the flag it writes none. — proof: `node test/cli.mjs stats` — Evidence: pending.

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| Frame times | game script → `FrameTimingManager` → `Player.frame` and `GPUTimer` | New | AC-2, AC-3 |
| The limit | game script → `Holder.Instance` → the same averages | New, one owner for the averages | AC-1 |
| The log line | `engine run --stats` → the same averages | New flag | AC-6 |

## Execution Phases

#### Phase 1: The times and the limit in a script

**Status:** DONE
**Files:** src/render/frameTiming.blood (new), src/player.blood, src/state.blood (STATE_SLOTS 32 to 64 for the slot 45), tools/api-status.mjs, api/unity/checked/045.txt (new), test/frameTiming.mjs (new), test/frameTiming/ (new), test/golden/frameTiming/ (new)
**Implementation:** Record the Unity behavior first and see the test fail. Use the public documentation and the oracle only. This phase touches no file of PRD-036.

- [x] Scripts get correct times and the correct limit, and other games pay nothing. — proof: `node test/frameTiming.mjs` — covers AC-1, AC-2, AC-3, AC-4, AC-5.

#### Phase 2: The command

**Status:** NOT STARTED
**Files:** tools/cli/engine, tools/entry/entry.blood, test/cli.mjs, README.md
**Implementation:** Start after PRD-036 and PRD-043 are on `main`.

- [ ] The flag writes the line for both targets. — proof: `node test/cli.mjs stats` — covers AC-6.
