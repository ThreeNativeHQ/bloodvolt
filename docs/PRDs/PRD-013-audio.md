# PRD-013 — Audio sources, clips, listener and filters

**Status:** IN PROGRESS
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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 013` — Evidence: open. 2026-12-29: 117 of 146 members are checked or have a `skip` reason, 29 stay open. See "Open members".
- [x] AC-2 [local] Rolloff, pan and Doppler factors equal Unity at 100 positions within 1%. — proof: `node test/audio.mjs` — Evidence: 2026-12-29, Debian laptop, "rolloff, pan, spread and spatial blend at 100 positions" and "Doppler pitch" pass. The test compares the factors that the engine computes. `test/audio/render.mjs` compares the sound of a panned source, a panned stereo clip and a source with spread.
- [x] AC-3 [local] `isPlaying`, `time` and `timeSamples` follow Unity for a script of 20 calls. — proof: `node test/audio.mjs` — Evidence: 2026-12-29, Debian laptop, "isPlaying, time and timeSamples follow Unity through a script of calls" passes.
- [x] AC-4 [local] The rendered output of 5 scenes has the expected level within 1 dB, browser and Linux. — proof: `node test/audio/render.mjs` — Evidence: 2026-12-29, 15 scenes with a level and 2 pitches. Browser (Debian laptop, `laptop.sh --gpu`) and Linux (desktop, `AUDIO_PART=linux`): every level is within 0.01 dB of Unity, pitches 660 Hz and 452.9 Hz equal Unity.

## Open members

| Members | Count | Why they stay open |
| --- | --- | --- |
| `AudioReverbFilter.roomHF`, `AudioReverbZone.roomHF` | 2 | The sound changes, but by a different amount. The filter is 6.9 dB quieter than Unity for a step of -6000. Unity changes a filter by 4.5 dB and a zone by 19.6 dB for about the same step. |
| `AudioReverbZone.reverbDelay` | 1 | Unity delays only the late part, and the early reflections stay. The engine has no early reflections, so it delays all of the reverb. |
| `roomLF`, `diffusion`, `density`, `hfReference` of the filter and the zone | 8 | The engine does not use them. Unity changes the level by up to 7 dB, or the decay time. The Unity algorithm is not public. |
| `AudioReverbFilter.reflectionsLevel`, `AudioReverbZone.reflections`, `lfReference` of both | 4 | The engine does not use them. Unity changes the level by less than 0.4 dB in the measured case. |
| `AudioChorusFilter.delay`, `wetMix2`, `wetMix3` | 3 | No sound in Unity: the delay of the chorus does not follow `delay`, and taps 2 and 3 are silent over 10 seconds. |
| `Microphone` | 6 | Capture (host change 1). |
| `velocityUpdateMode` (two), `audioSpatialExperience`, `outputSampleRate`, `speakerMode` | 5 | No test shows an effect. The engine only keeps the value. |

## Decisions

- The engine holds all playback state in component columns. Once per frame `audioFrame` makes the host voices match it. The engine uses the `three.gpu.audio*` commands, not the ThreeBlood `Object3D` audio objects.
- The audio clock is the game clock in blocks of 1024 samples at 48 kHz, as Unity reports `dspTime`. `Time.timeScale` does not change it.
- No ThreeBlood panner. The mix law of Unity (rolloff, pan, spread, spatial blend, Doppler) runs in the engine. The host gets the four gains of each voice (`audioSetMatrix`) and one playback rate. The HRTF and inverse distance panner of the hosts differ from Unity.
- A low pass is two host biquads and a high pass is one, with the Q values that the Unity gains give. An effect on the listener runs on each voice, because the host listener holds one node.
- The logarithmic rolloff does not stop at `maxDistance`. Unity 6000.7 mixes it so, though its manual says that it stops.
- A low pass with a custom curve has the cutoff 10 + value x 21990 Hz, where the curve runs over distance / maxDistance. The default cutoff is 5007.7 Hz, as Unity reports it.
- `spatialize` and `spatializePostEffects` have a `skip` line. A spatializer is a native plugin of Unity, and this engine does not load one.
- A low pass with a custom curve: `cutoffFrequency` reads the curve at distance 0, and the filter reads it at the distance of the source. Unity does the same.
- `SetScheduledStartTime` has no effect in the frame of `PlayScheduled`, as measured in Unity.
- `AudioClip` from a file comes with `Resources.Load` of PRD-015.
- `tools/api-status.mjs` reads `Type.r#name`, so that `AudioSource.loop` counts.
- The effects of a voice run in the order of the components, first those of the source and then those of the listener. A distortion on the listener shapes each voice alone.
- Distortion is (1+k)x / (1+k|x|) with k = 2L / (1-L), after volume and pan. The host shapes before them, so the curve holds the gain.
- Echo is a delay with feedback. The effects of a source end with its sound, as measured.
- Chorus: the delay is A(1 - cos), where A is 240 samples times `depth` and at least 2 samples. Only `wetMix1` makes sound.
- A spectrum is the magnitude of 2N samples times 1.25 / N, for every window. Measured in Unity.
- `GetOutputData` and `GetSpectrumData` return the last samples that the host sent. The first call of a game returns zeros, one or two frames before the first samples.
- A reverb is a host convolver with generated noise. Each value set makes one impulse response.
- A reverb zone rings on after its source ends. Between `minDistance` and `maxDistance` the decay time follows the weight and the level follows the measured points.

## Differences of the reverb

The Unity reverb is not public. `test/audio/effects.mjs` compares the level from 100 ms to 500 ms and the decay time.

| Case | Level, engine minus Unity | Decay time, engine / Unity |
| --- | --- | --- |
| Preset Generic | +1.8 dB | 1.28 s / 1.23 s |
| Preset Cave | -3.0 dB | 2.53 s / 2.57 s |
| `decayTime` 0.5 and 3 (filter) | +0.6 and +1.0 dB | 0.43 / 0.42 s and 2.56 / 2.23 s |
| Zone, Cave | -3.5 dB | 2.52 s / 2.41 s |

One changed value, engine change minus Unity change: `room`, `reverbLevel` and `reverb` within 0.2 dB. `decayHFRatio` +3.2 and +3.0 dB. `reverbDelay` -2.0 dB (filter). `reflectionsDelay` -2.0 and -2.6 dB. Zone `decayTime` 0.5: -4.3 dB.

## Host changes that ThreeBlood needs

The engine needs ThreeBlood 1.1.0. It does not build with 1.0.3. That version has the matrix, the buffer channels, the effect nodes and the output data. These items stay.

1. **Capture.** `Microphone` needs a command that opens the input device and returns samples in the frame input.
2. **A feedback delay in the web host is late.** Example: `audioDelayCreate(id, context, 0.1, 0.5)` with one click. The Linux host repeats at 4800, 9600, 14400 samples, as Unity does. The web host repeats at 4800, 9728, 14656: each turn of the loop adds 128 samples. The test allows this in the browser.
3. **A hidden window error on Linux.** This is not needed for a sound feature. Run a native app under `xvfb-run` with `VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json`. The host panics at `main.rs` in `tick` (`self.gpu.as_mut().unwrap()`), and the real message (the host refuses a CPU adapter) does not show. Needed: `RedrawRequested` does nothing while `gpu` is `None`.

## Execution Phases

#### Phase 1: Sources and clips

**Status:** DONE
**Implementation:** Playback and spatial sound.

- [x] Factors equal Unity — covers AC-2, AC-3.

#### Phase 2: Filters and the rest

**Status:** IN PROGRESS
**Implementation:** The rest of the work list.

- [x] The effects change the sound as in Unity — proof: `node test/audio/effects.mjs` — Evidence: 2026-12-29, every case passes in the browser (Debian laptop, `laptop.sh --gpu`) and on Linux (desktop, `desk.sh`).
- [ ] The work list is complete — covers AC-1. 29 members stay open, see "Open members".
