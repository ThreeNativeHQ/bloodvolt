# PRD-013 — Audio sources, clips, listener and filters

**Status:** NOT STARTED
**Priority:** P2 — Sound comes after the first playable game.
**Complexity:** 5 (MEDIUM)
**Owner:** João
**Depends on:** PRD-004
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-013.md)

## Context

ThreeBlood has an audio graph for the browser and Linux.

## Solution

- `AudioSource` with play, delay, schedule, loop, pitch, spatial blend, rolloff modes and curves, Doppler. `AudioClip` from files and from code. `AudioListener`, filters, reverb zones, `AudioSettings`, `Microphone`.
- The Linux host of ThreeBlood sets its panner to HRTF and the inverse distance model (`host/native/src/audio.rs`). Compare both with Unity before you use the panner for `spatialBlend` and rolloff.

**Files this lane owns:** `src/audio/`, `test/audio.mjs`, `test/audio/`, `test/golden/audio/`, `api/unity/checked/013.txt`

**Not in this PRD:** Audio mixers and scriptable processors.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 013` — Evidence: open.
- [ ] AC-2 [local] Rolloff, pan and Doppler factors equal Unity at 100 positions within 1%. — proof: `node test/audio.mjs` — Evidence: open.
- [ ] AC-3 [local] `isPlaying`, `time` and `timeSamples` follow Unity for a script of 20 calls. — proof: `node test/audio.mjs` — Evidence: open.
- [ ] AC-4 [local] The rendered output of 5 scenes has the expected level within 1 dB, browser and Linux. — proof: `node test/audio.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Sources and clips

**Status:** NOT STARTED
**Implementation:** Playback and spatial sound.

- [ ] Factors equal Unity — covers AC-2, AC-3.

#### Phase 2: Filters and the rest

**Status:** NOT STARTED
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1, AC-4.
