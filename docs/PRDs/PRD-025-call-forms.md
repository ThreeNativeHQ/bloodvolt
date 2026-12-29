# PRD-025 — Every Unity form of a call

**Status:** NOT STARTED
**Priority:** P0 — Common calls such as `transform.Rotate(0, 90, 0)` do not build.
**Complexity:** 4 (MEDIUM)
**Owner:** João
**Depends on:** PRD-003, PRD-004, PRD-005
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

The status chart checks that each call form in Blood exists in Unity. It does not check that each Unity form exists in Blood. So `Transform.Rotate` counts as checked with one of its three kinds of arguments.

The coordinator compared all checked members on 2026-12-29. 104 members have a missing form and no note about it, 172 forms in total:

| PRD | Members with a missing form | Missing forms |
|---|---:|---:|
| 003 Objects | 38 | 82 |
| 004 Scripts | 33 | 50 |
| 005 Math | 18 | 19 |
| 006 Drawing | 10 | 12 |
| 010 Physics | 5 | 9 |

Examples: `Rotate(x, y, z)`, `Rotate(axis, angle)`, `Translate(x, y, z)`, `LookAt(target, worldUp)`, `SetParent(parent)` with its own parameter name, `AddForce(x, y, z)`, `SetFloat(nameID, value)`, `GetComponentInChildren<T>(includeInactive)`, `Instantiate` with a scene. The comparison uses parameter names, so a few of the 172 can be false alarms.

## Solution

- First extend `tools/api-status.mjs`: a member is checked only when every Unity form exists, or when a `differs` or `skip` line names the missing form and its reason. Members with a hole show as "in Blood, not checked". The percentage goes down, and that is right.
- Then add the missing forms, most used first, with a Unity case for each kind of argument.
- Integer literals work where Unity takes a float: `Rotate(0, 90, 0)`.
- Forms with `System.Type` or `IFormatProvider` can stay out with a written reason.
- Lanes that run now get the same rule for their own members.

**Files this lane owns:** `tools/api-status.mjs`, `api/unity/checked/003.txt`, `004.txt`, `005.txt`, `test/forms.mjs`, `test/forms/`, and the added overloads in `src/core/`, `src/scripting/` and `src/math/`. Physics forms go to PRD-023, drawing forms to PRD-006.

## Acceptance Criteria

- [ ] AC-1 [local] `tools/api-status.mjs` finds a missing form. The test removes one overload and the tool reports it. — proof: `node test/forms.mjs` — Evidence: open.
- [ ] AC-2 [local] No checked member of PRD-003, 004 and 005 has a missing form without a written reason. — proof: `node tools/api-status.mjs --check` — Evidence: open.
- [ ] AC-3 [local] The added forms give the same values as Unity. — proof: `node test/forms.mjs` — Evidence: open.
- [ ] AC-4 [local] Integer literals are accepted for float parameters in calls with several forms. — proof: `node test/forms.mjs` — Evidence: open.
- [ ] AC-5 [local] `node test/language.mjs`, `node test/objects.mjs` and `node test/script-speed.mjs` keep their results. — proof: the three tests — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: See the holes

**Status:** NOT STARTED
**Implementation:** The check in the status tool.

- [ ] The chart shows the true state — covers AC-1.

#### Phase 2: Fill them

**Status:** NOT STARTED
**Implementation:** The missing forms and the literals.

- [ ] The list is empty — covers AC-2, AC-3, AC-4, AC-5.
