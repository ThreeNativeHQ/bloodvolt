# PRD-004 — Scripts, lifecycle, coroutines and time

**Status:** NOT STARTED
**Priority:** P0 — A game is its scripts.
**Complexity:** 8 (HIGH)
**Owner:** João
**Depends on:** PRD-002, PRD-003
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-004.md)

## Context

Objects exist, but no user code runs on them.

## Solution

- The frame of Unity in its documented order: `Awake`, `OnEnable`, `Start`, `FixedUpdate` with the physics step, input, `Update`, coroutines, `LateUpdate`, drawing, `WaitForEndOfFrame`, `OnDisable`, `OnDestroy`. Fixed steps catch up as in Unity.
- Call a script method through its type column: one direct loop for each script type, not one table lookup for each object. A type without `Update` costs nothing.
- Coroutines with `WaitForSeconds`, `WaitForFixedUpdate`, `WaitUntil`, `WaitWhile`, nested coroutines and `StopCoroutine`, in the spelling that PRD-002 fixed. `Invoke` and `InvokeRepeating`.
- `Time` with `timeScale`, `fixedDeltaTime`, `maximumDeltaTime`, `captureDeltaTime`. `UnityEvent`, `ScriptableObject`, `Debug`, `Assert`, `ObjectPool`.
- `tools/lower/` writes the glue for each script type. Change it only for that. PRD-002 is done, so this PRD owns `tools/lower/scripts.blood` now. Lists in script fields have `push`, `len`, index and iteration. Add what games use daily: insert, remove, remove at, contains, index of, clear, sort and count, with the C# names if Blood allows them.
- Run the six tutorial scripts of `test/language/tutorial/` on the real engine instead of the stand-ins.

**Files this lane owns:** `src/scripting/`, `test/scripts.mjs`, `test/scripts/`, `test/golden/scripts/`, `test/scripts-speed.mjs`, `api/unity/checked/004.txt`

**Not in this PRD:** Threads, jobs and Awaitable.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 004` — Evidence: open.
- [ ] AC-2 [local] The event log of a scene with 12 scripts (add, disable, destroy, instantiate and parent inside callbacks) equals the Unity log line by line for 120 frames. — proof: `node test/scripts.mjs` — Evidence: open.
- [ ] AC-3 [local] Coroutines and `Invoke` resume in the same frame and order as in Unity, also with `timeScale` 0, 0.5 and 2. — proof: `node test/scripts.mjs` — Evidence: open.
- [ ] AC-4 [local] 10,000 scripts with `Update` take at most half the CPU time of the Unity release player (IL2CPP). Frames after warm-up allocate nothing. — proof: `node test/scripts-speed.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: The frame

**Status:** NOT STARTED
**Implementation:** Player loop, `MonoBehaviour` and `Time`.

- [ ] The event log equals Unity — covers AC-2, AC-4.

#### Phase 2: Coroutines and the rest

**Status:** NOT STARTED
**Implementation:** Coroutines, events, `ScriptableObject`, `Debug`, pools.

- [ ] The work list is complete — covers AC-1, AC-3.
