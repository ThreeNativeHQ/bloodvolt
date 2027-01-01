# PRD-048 — A game sets its name, id, version and icon, and the Application API returns them

**Status:** NOT STARTED
**Priority:** P2 — `Application.identifier` is empty, `version` is always "1.0", and each exported game has the name and id of ThreeBlood (AC-1, AC-2).
**Complexity:** 4 (MEDIUM)
**Owner:** João
**Depends on:** [PRD-033](done/PRD-033-export-from-the-download.md), PRD-033 of ThreeBlood and the ThreeBlood release that contains it
**Lane:** branch `app-settings`. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

João approved the plan on 2026-12-31. ThreeBlood reads `app` in `threeblood.json`, writes it into the Android and iPhone packages, and gives it to the game as `three.AppSettings`. This engine only has to pass the file on and return the values. Read in `src/input/application.blood` on 2026-12-31: `version`, `companyName` and `identifier` are fixed texts, and the save folder is `<root>/<company>/<product>`.

## Solution

1. `Application.productName`, `identifier`, `version` and `companyName` return the values of `three.AppSettings`. This engine does not read the file itself.
2. `engine build android` makes a signed release package when `ANDROID_KEY` is set. The work is a test, and a change only if the variable does not arrive.
3. `engine build iphone` is new: it makes the unsigned app for a real iPhone on a Mac. `engine build ios` stays the simulator.
4. Without `app`, each value and the save folder stay as they are today.

## Non-Goals

- iPhone signing, the App Store and Play Store bundles (AAB).
- Names and icons for Windows, macOS, Linux and web pages.

## Acceptance Criteria

- [ ] AC-1 [local]: The sample game with `app` returns the four values on the web and on Linux. — proof: `node test/app-settings.mjs` — Evidence: pending.
- [ ] AC-2 [local]: `engine build android` gives a package with the name, id, version and icon of the game. With `ANDROID_KEY` it has the signature of that key and is not debuggable. — proof: `node test/app-settings.mjs android`, with `aapt2 dump badging` and `apksigner verify` — Evidence: pending.
- [ ] AC-3 [local]: Without `app`, the values and the save folder do not change, and a save of the version before still loads. — proof: `node test/app-settings.mjs` — Evidence: pending.
- [ ] AC-4 [shared]: The sample game with `app` draws in the Android emulator and in the iOS simulator. — proof: `platforms.yml` on the branch — Evidence: pending.
- [ ] AC-5 [shared]: `engine build iphone` links the sample game, which has `.glb` models, for the platform `IOS`. It does not run. — proof: job `apple` in `platforms.yml`, with `xcrun vtool -show-build` — Evidence: pending.

## Blocked on

- A run on a real iPhone, and iPhone signing. — unblocked by João, with an iPhone, a Mac with Xcode and an Apple account.

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| App settings | `threeblood.json` → ThreeBlood → `Application` | Replaces four fixed texts | AC-1, AC-3 |
| iPhone build | `engine build iphone` → `tools/native/build <game> <folder> ios-arm64` | New command | AC-5 |

## Execution Phases

#### Phase 1: The game and its Android package have the settings

**Status:** NOT STARTED
**Files:** tools/threeblood.version, src/input/application.blood, test/app-settings.mjs, docs/guide.md
**Implementation:** Write the failing test first. The guide says that a later change of company or product moves the save folder, and that the owner must back up the Android key.

- [ ] `node test/app-settings.mjs` and `node test/app-settings.mjs android` pass. — covers AC-1, AC-2, AC-3.

#### Phase 2: The iPhone command and the phone jobs

**Status:** NOT STARTED
**Files:** tools/cli/engine, .github/workflows/platforms.yml, the AGENTS.md template of new games
**Implementation:** Merge `main` first, because other lanes edit `tools/cli/engine`.

- [ ] The jobs of `platforms.yml` are green on the branch. — covers AC-4, AC-5.
