# PRD-040 — `engine test` plays a game with keys and proves that it works

**Status:** NOT STARTED
**Priority:** P1 — an AI agent can build a game and take a picture of it, but it cannot press a key and check the result (AC-1, AC-2).
**Complexity:** 4 (MEDIUM)
**Owner:** João
**Depends on:** PRD-036 (branch `project-scaffold`), which adds `engine shot` and changes `tools/cli/engine` too
**Lane:** branch `engine-test`. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

João, 2026-12-31: take what works well from `threenative-engine`. Its playtest tool is the best candidate: a test presses keys, waits a number of ticks and checks state and pictures, and a test without evidence fails.

| Fact | Source |
|---|---|
| The Linux player has a capture mode with a fixed clock: `STRESS_MODE=capture`, `STRESS_STEP`, `STRESS_FRAMES` | `host/blood/main.blood` of ThreeBlood |
| Four runs of `examples/ring`, three of 180 frames and one of 60: the three pictures of 180 frames are byte-identical. A run took about 3.5 s. That scene has no physics | run of 2026-12-31 |
| `engine shot` plays without input and has no checks | PRD-036 |
| The engine changes the state of a key in `inputPress` and `inputRelease`, for real key records too | `src/input/input.blood:91` |
| `Application.Quit(exitCode)` ends the Linux process with that code | `src/input/application.blood:171`, `tools/platform/bridge.c` |
| `Assert.IsFalse`, `AreEqual` and `IsNull` all end in `Assert.IsTrue`. A failed assertion only writes a log line | `src/scripting/services.blood:55` |
| A coroutine is a function with a step number that returns a `YieldInstruction`. `finishRoutine()` ends it | `src/scripting/timers.blood:70` |

ThreeBlood needs no change.

## Solution

A test is a coroutine in the `tests/` folder of the game, as `[UnityTest]` of the Unity Test Framework is a coroutine:

```blood
namespace my_game

pub fn PlayerJumps(b: MonoBehaviour, step: i32) -> YieldInstruction {
    let player = GameObject.Find("Player")
    match step {
        0 => { InputTestFixture.PressAndRelease(KeyCode.Space); WaitForSeconds.new(0.2) }
        _ => { Assert.IsTrue(player.transform.position.y > 1.5, "the player did not jump"); finishRoutine() }
    }
}
```

1. **`engine test [name]`** builds the Linux player one time with `tests/` and plays each test in its own process, so a test cannot change the next one. Each process uses the capture mode with the fixed clock.
2. **Keys.** `InputTestFixture.Press`, `Release` and `PressAndRelease` have the names of the Input System package of Unity and take a `KeyCode`, which includes the mouse buttons. They act at the start of the next frame, as a real key does.
3. **Result.** A test passes when its coroutine ends, at least one assertion ran, and the log has no error, exception or failed assertion. The command prints one line for each test and exits with 1 if one fails.
4. **Time limit.** A test has 30 seconds of game time. The frame limit of the capture mode ends it, and the command reports that the test did not finish.
5. **Picture of a failure.** The runs are repeatable. So the command plays a failed test again up to the frame of the failure and saves `build/tests/<name>.png`.
6. **Pictures at chosen moments.** `ScreenCapture.CaptureScreenshot("door.png")` in a test saves `build/tests/door.png` in the same way: the command plays the test again up to that frame. Outside `engine test` the call does nothing yet.
7. `engine build` and `engine run` leave `tests/` out of the game.

If `engine check` exists (type errors without a build, planned in another session), `engine test` runs it first.

The player learns the name of the test from an environment variable, through a new text kind in `tools/platform`.

## Non-Goals

- A random player that presses every key and looks for errors. It can come next, on top of this PRD.
- Tests in the browser, on a phone, with a gamepad or with touch.
- Comparison with a stored picture, and NUnit names such as `Assert.That`.
- Tests of the engine itself. They stay in `test/`.

## Acceptance Criteria

- [ ] AC-1 [local]: In a new game, a test that presses a key and checks a position passes, and the command exits with 0. With the movement code removed, the same test fails and the command exits with 1. — proof: `node test/cli.mjs test` — Evidence: pending.
- [ ] AC-2 [local]: These tests fail, each with its own message: no assertion, a logged error, a null object, and no end within the time limit. — proof: `node test/cli.mjs test` — Evidence: pending.
- [ ] AC-3 [local]: A key from a test gives the same `GetKey`, `GetKeyDown`, `GetKeyUp` and `GetAxis` values in each frame as the recorded key script of Unity. — proof: `node test/input.mjs` with `test/golden/input` — Evidence: pending.
- [ ] AC-4 [local]: Ten runs of a test with physics and a key give the same position in the last frame, bit for bit. — proof: `node test/cli.mjs test` — Evidence: pending.
- [ ] AC-5 [local]: A failed test leaves a picture of the frame of the failure. An object that the test shows only in that frame is in the picture. Two `CaptureScreenshot` calls in one test give the pictures of their two frames. — proof: `node test/cli.mjs test` — Evidence: pending.
- [ ] AC-6 [local]: The web and Linux builds of a game have the same bytes with and without `tests/`. — proof: `node test/cli.mjs test` — Evidence: pending.
- [ ] AC-7 [local]: The installed download runs `engine test` in a clean Debian container. — proof: `node test/cli.mjs clean` — Evidence: pending.

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| Play tests | `engine test` → `tools/native/build` → the capture mode of the player | New command beside `engine shot`. Both use the same mode | AC-1, AC-2, AC-5 |
| Keys from a test | `InputTestFixture` → `inputPress` and `inputRelease` | Same functions as real keys | AC-3 |
| Instructions for agents | `tools/cli/AGENTS.md`, "Check your work" | One new line | AC-1 |

## Decisions

- 2026-12-31 (engineering): the engine presses the keys, not the ThreeBlood host. It is the same state that a real key changes, and the work stays in one repository. `test/input.mjs` already covers the path from the window to the key record.
- 2026-12-31 (engineering): tests are Blood, not JSON as in `threenative-engine`. The charter says that developers write pure Blood, and a test can then read each field of a script.
- 2026-12-31 (two sessions): pictures at several moments are a part of this command. `engine shot` stays as it is.
- 2026-12-31 (engineering): a failed test plays again for its picture. This needs no picture code in the player, and it works only because runs are repeatable. If AC-4 fails, decide this point again.

## Execution Phases

#### Phase 1: A test presses a key and gives an exit code

**Status:** NOT STARTED
**Files:** tools/cli/engine, tools/workspace, tools/platform/bridge.c, tools/platform/platform.blood, src/input/input.blood, src/scripting/services.blood, src/scripting/testing.blood (new), test/cli.mjs, test/input.mjs
**Implementation:** First run the physics scene of AC-4 in the capture mode of today, because the design needs that result. Write the tests of AC-1 and AC-2 and see them fail. Count assertions in `Assert.IsTrue`. Make the list of tests from the functions in `tests/` when the command builds the player.

- [ ] Good tests pass, and each kind of bad test fails with its reason. — proof: `node test/cli.mjs test && node test/input.mjs` — covers AC-1, AC-2, AC-3, AC-4, AC-6.

#### Phase 2: A failure has a picture, and the download has the command

**Status:** NOT STARTED
**Files:** tools/cli/engine, tools/cli/AGENTS.md, tools/package, test/cli.mjs, README.md
**Implementation:** Play a failed test again with the frame limit at the failure, and do not end the process early in that run. `CaptureScreenshot` uses the same way. Add the line to `AGENTS.md` and keep that file under 60 lines.

- [ ] A failed test shows its picture, and the command works from the download. — proof: `node test/cli.mjs test && node test/cli.mjs clean` — covers AC-5, AC-7.
