# PRD-043 — `engine check` finds type errors without a build

**Status:** IN PROGRESS
**Priority:** P1 — an AI agent waits for a full build to learn that a name or a type is wrong (AC-1, AC-2).
**Complexity:** 2 (LOW)
**Owner:** João
**Depends on:** PRD-036 (branch `project-scaffold`), which changes `tools/cli/engine` too
**Lane:** branch `fast-check`, DeepSeek V4.1 Flash max. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

`orc-blood` has a fast check that its agents run after each edit. Our tool has only full builds.

| Fact | Source |
|---|---|
| Release 0.1.0, new game: `engine build linux` 24.1 s, `engine build web` 50.0 s after an edit of one line | Debian laptop, one run each, 2026-12-31, other jobs active |
| The same pipeline, but with `blood check --db <store> game` in place of the code generation: 2.3 s for a good game, 2.9 s for a type error with the correct file and line | same laptop, one run each |
| `blood check` accepts the path `game`. A build name or `host` fails | same |
| A store that a second workspace uses again gives the result of the first workspace | same. Each check needs its own store |
| `TextureMipmapLimitGroups.RemoveGroup` did not compile. A game that called it did not build | `src/render/mipLimits.blood:25` |

The last fact shows a hole in our tests: the compiler checks only the functions that an app uses.

## Solution

1. `engine check` runs the same steps as a Linux build up to the compiler: workspace, libraries, lowerer. Then it runs `blood check` in place of `blood build`. It writes nothing to `build/`.
2. The output is the output of the compiler, with the paths of the game and not of the workspace. Exit code 0 is good, 1 is an error.
3. `test/definitions.mjs` checks each function of the engine, also the ones that no test app calls.

`tools/cli/check` of PRD-036 is a script that looks for missing project files. It stays as it is, and `engine check` runs it first, as each build does.

## Non-Goals

- A check that stays active and watches the files.
- A linter or a formatter.
- `engine test` (PRD-040), which runs `engine check` first.

## Acceptance Criteria

- [x] AC-3 [local]: Each function of the engine compiles. — proof: `node test/definitions.mjs` — Evidence: 2026-12-31, red first with one refused function, `RemoveGroup`. Green after the fix: `ok: each function of the engine compiles`.
- [ ] AC-1 [local]: In a new game, `engine check` exits with 0. With a wrong type, a wrong name and a missing project file it exits with 1 and names the file of the game, with the line for the first two. — proof: `node test/cli.mjs check` — Evidence: pending.
- [ ] AC-2 [local]: `engine check` takes at most a quarter of the time of `engine build linux` after an edit of one line, three runs each in turn. It changes no file in the game. — proof: `node test/cli.mjs check` — Evidence: pending.
- [ ] AC-4 [local]: The installed download runs `engine check` in a clean Debian container. — proof: `node test/cli.mjs clean` — Evidence: pending.

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| Type check | `engine check` → `tools/workspace`, `tools/libraries`, `tools/lower/build` → `blood check` | New command, same steps as a build | AC-1 |
| Instructions for agents | `tools/cli/AGENTS.md`, "Check your work" | One new line, before the build | AC-1 |

## Execution Phases

#### Phase 1: Each engine function compiles

**Status:** DONE
**Files:** src/render/mipLimits.blood, test/definitions.mjs (new)

- [x] The test finds the broken function, and passes after the fix. — proof: `node test/definitions.mjs` — covers AC-3.

#### Phase 2: The command

**Status:** NOT STARTED
**Files:** tools/cli/engine, tools/cli/AGENTS.md, test/cli.mjs, docs/guide.md
**Implementation:** Start after PRD-036 is on `main`. The part `check` of `test/cli.mjs` is an own entry in `tools/ci`, because the whole file is over the time limit there. First write the part `check` of `test/cli.mjs` and see it fail. Reuse the functions of the builds.

- [ ] Good games pass, wrong games fail with their own file and line, in a clone and in the download. — proof: `node test/cli.mjs check && node test/cli.mjs clean` — covers AC-1, AC-2, AC-4.
