# PRD-032 — One game on Linux, Windows, macOS, Android and the iOS simulator

**Status:** IN PROGRESS
**Blocker:** AC-2 waits for the table of the coordinator with the two-thread host of ThreeBlood 9acfb8e.
**Priority:** P1 — João, 2026-12-30: "please get this native exports working", and "add all to README.md".
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** ThreeBlood PRD-007 (merged as 3e41b21) and PRD-028 (two threads, merged as 9acfb8e)
**Lane:** branch `native-exports`. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

ThreeBlood has a new native host in Blood for five systems. The app and the host are one program, so there is no `app.so` for a host to load. The old Rust host is gone, and with it the way this engine built its Linux player.

## Solution

- `tools/native/build <game> <out> [target]` calls the build of ThreeBlood with `ENGINE=<this folder>`. That build calls `tools/workspace` and `tools/lower/build` here.
- `tools/native/target.sh` gives the C builds (Box3D, Recast, codecs, meshoptimizer, platform) the compiler flags of each target. `tools/native/threads.h` has the threads of Windows, Apple and Linux.
- `tools/platform/bridge.c` and `tools/prefs.c` ask each system for its name, folders, language and settings.
- `tools/native/library` keeps the headless `app.so` for speed runs without a window.
- The download has the ready native libraries, so `engine build linux` needs no Rust and no CMake. The other systems need a clone.

**Not in this PRD:** store packages, signing for a release, real iPhones, `OnApplicationPause`, and speed claims for the new systems.

## Acceptance Criteria

- [x] AC-1 [local] The Linux player is one program, and the tests that build it pass. — proof: `node test/build.mjs`, `game.mjs`, `animation/picture.mjs`, `assets.mjs`, `input.mjs`, `bridge.mjs` — Evidence: 2026-12-30 and 31, all six exit 0 on the desktop. Two corrections of `input.mjs`: the new host reads one notch for each wheel click, and the virtual keyboard does not repeat keys
- [ ] AC-2 [local] The processor-limited speed cases are not slower than with ThreeBlood 1.4.0. — proof: lanes ua026o and ua026p, old host against new host — Result 2026-12-31: missed. The new host with one thread is 30 to 64% slower on the main thread, and stress falls from 849 to 537 FPS. ThreeBlood 9acfb8e has a second thread, and is measured again
- [x] AC-3 [CI] The sample game plays 5 seconds on Windows, macOS, the Android emulator and the iOS simulator, its picture matches Linux, and a `PlayerPrefs` value stays. — proof: `.github/workflows/platforms.yml` — Evidence: [run 52947859173](https://github.com/ThreeNativeHQ/menstrual-blood/actions/runs/52947859173), 2026-12-31, with two threads. Each of the four pictures is 100.00% within 8 levels of Linux, and each second start reads the value of the first
- [x] AC-4 [local] The download builds a Linux game on a clean Debian 12 without Rust. — proof: `node test/cli.mjs package`, `node test/cli.mjs clean` — Evidence: 2026-12-31, all parts of `test/cli.mjs` exit 0. In a clean container without network the first Linux build of the ring took 23 s
- [x] AC-5 [local] The README lists each target, what its build needs and where it is tested. — proof: "Export a game" in `README.md`

## Blocked on

- The merge waits for AC-2. The coordinator does it.
