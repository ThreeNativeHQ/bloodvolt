# PRD-058 — GitHub checks are fast, and `main` takes only green code

**Status:** IN PROGRESS
**Priority:** P1 — each lane waits 20 to 55 minutes for its checks, and AC-1 to AC-3 remove most of that wait.
**Complexity:** 4 (MEDIUM)
**Owner:** João
**Depends on:** [PRD-030](done/PRD-030-ci.md)

## Context

João, 2027-01-01: "please do, make sure it runs fast. paralelize/batch/whatever", and "allow me to bypass CI with admin powers. Default is squash to main. Check how threenative is configured".

Measured on 2027-01-01, in the last three green runs of `ci`:

| Fact | Result |
|---|---|
| Time of a whole run | 31, 23 and 25 minutes |
| Shortest and longest test job | 260 to 1021 s, 272 to 1248 s, 350 to 1521 s. The parts are in the order of the alphabet, not of their time. |
| Wait for a free runner | Up to 933 s. The free plan gives 20 jobs at once to all of ThreeNativeHQ, and one `ci` run takes 15 of them. |
| Setup of a job | 45 to 91 s, with a warm cache |
| All tests in sequence | About 128 minutes |
| A change of plans only | Takes all 15 jobs |
| Tests on one runner | One after the other. `tools/lower/build` also lets only one compiler run on a machine. |
| Close to the limit of 600 s | `assets` 579.6 s, `cli starter` 587.5 s |
| Protection of `main` before this plan | None |

The repository is public, so GitHub runs its jobs without payment.

## Solution

1. `tools/ci` gives the longest test first to the job with the least work, from a table of measured seconds.
2. `CI_AT_ONCE` runs several tests at once on one runner. Each one has its own `BUILD_LOCK`. On a PC the default stays one test and one compiler.
3. `tools/ci scope` finds a pull request that changes only text that no test reads. Its jobs end in seconds and keep their names, so the required checks turn green. Every doubt runs all tests.
4. A ruleset on `main`, as in threenative-engine: pull request, squash, green checks, no deletion, no force push. João's account can bypass it.

Risk: two tests at once can slow a test that has a time limit. The proof is three green runs without a repeat.

## Non-Goals

- Paid or self-hosted runners.
- Fewer tests, or longer time limits that hide a slow test.
- `platforms` on each pull request.

## Acceptance Criteria

- [ ] AC-1 [shared]: The longest job of `ci` takes at most half of the old median of 1248 s. proof: three green `ci` runs of this pull request. Evidence: pending.
- [ ] AC-2 [shared]: The same tests run as before, each one time. proof: the `pass` lines of a run on this branch against run 53238948565. Evidence: pending.
- [ ] AC-3 [shared]: A pull request that changes only a plan gets all required checks green, and each job takes less than 60 s. proof: a pull request with one changed plan. Evidence: pending.
- [x] AC-4 [shared]: `main` takes only a squash of a pull request with green checks, and João can bypass the rule. proof: `gh api repos/ThreeNativeHQ/bloodvolt/rulesets/31073424`. Result 2027-01-01: active, 15 checks, squash only, `current_user_can_bypass: always`. The eight open pull requests show `BLOCKED` until their checks are green.

## Integration Ledger

| Capability | Trigger | Replaces | Evidence |
|---|---|---|---|
| Balanced parts, tests at once | `.github/workflows/ci.yml`, job `tests` → `tools/ci tests n/13` | The split by position in the list | AC-1, AC-2 |
| Fast path for text | Step `Scope` of each job → `tools/ci scope` | — | AC-3 |
| Rules of `main` | Each push and merge to `main` | No rule | AC-4 |

## Decisions

- 2027-01-01 (João): admins can bypass the checks, and the merge is a squash. Agents use João's account, so GitHub does not stop them. `CLAUDE.md` says that only João decides to bypass.
- 2027-01-01: the names of the jobs stay, because open pull requests need them to merge.
- 2027-01-01: a run by hand (`workflow_dispatch`) does not open the merge. Commit 763fe17 of PR 33 had 15 green checks from such a run, and GitHub showed 0 checks and `BLOCKED`. Only the `pull_request` run of the last commit counts, and `[skip ci]` stops that run. So the last push of a pull request has no `[skip ci]`, and nobody starts `ci` by hand for a merge. The ruleset stays as it is.

## Execution Phases

#### Phase 1: Even parts, and several tests at once
**Status:** IN PROGRESS
**Files:** `tools/ci`, `tools/lower/build`, `.github/workflows/ci.yml`
- [ ] Each job has about the same work, and runs several tests at once. proof: a green `ci` run on this branch. Covers AC-1 and AC-2.
- [ ] A change of plans only skips the tests. proof: `tools/ci scope` on a pull request with one changed plan. Covers AC-3.

#### Phase 2: Fewer repeated builds
**Status:** IN PROGRESS
**Files:** `tools/lower/build`, if the count below shows a gain

Measured on a GitHub runner with 4 cores (runs 53242962316 and 53246165324), a web build of `examples/game`:

| Way | Time |
|---|---|
| As today | 112 to 136 s, with about 2.7 cores in use |
| 2, 3 and 4 equal builds at once | 207, 303 and 421 s in total, so 2 at once are 1.3 times faster than one after the other |
| The same build again with a stored result | 9 s, and the file has the same bytes |
| Another app, with the stored result of the first one | 129 s |
| `--opt 1`, `--opt 2` | 98 s, 104 s. Rejected: a small gain, and the tests would not check the code that ships. |
| `--dev` | 62 s, and no `app.wasm`. Rejected. |

- [ ] The number of builds with equal input decides if a run reuses a stored result. proof: the `CENSUS` lines of a run of this pull request. Covers AC-1.
