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

**Files this lane owns:** `src/audio/`, `test/audio.mjs`, `test/audio/`, `test/golden/audio/`, `api/unity/checked/013.txt`, `api/unity/checked/013b.txt`

**Not in this PRD:** Audio mixers and scriptable processors.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 013` — Evidence: open. 2026-12-30: 135 of 146 members are checked or have a `skip` reason. The command exits 1 with 11 open. See "Open members".
- [x] AC-2 [local] Rolloff, pan and Doppler factors equal Unity at 100 positions within 1%. — proof: `node test/audio.mjs` — Evidence: 2026-12-30, CachyOS laptop, "rolloff, pan, spread and spatial blend at 100 positions" and "Doppler pitch" pass. The test compares the factors that the engine computes. `test/audio/render.mjs` compares the sound of a panned source, a panned stereo clip and a source with spread.
- [x] AC-3 [local] `isPlaying`, `time` and `timeSamples` follow Unity for a script of 20 calls. — proof: `node test/audio.mjs` — Evidence: 2026-12-30, CachyOS laptop, "isPlaying, time and timeSamples follow Unity through a script of calls" passes.
- [x] AC-4 [local] The rendered output of 5 scenes has the expected level within 1 dB, browser and Linux. — proof: `node test/audio/render.mjs` — Evidence: 2026-12-29, 15 scenes with a level and 2 pitches. Browser (Debian laptop, `laptop.sh --gpu`) and Linux (desktop, `AUDIO_PART=linux`): every level is within 0.01 dB of Unity, pitches 660 Hz and 452.9 Hz equal Unity.

## Open members

| Members | Count | Why they stay open |
| --- | --- | --- |
| `Microphone` | 6 | ThreeBlood v1.1.2 has no capture commands. Its output analyser reads playback only. See host change 1. |
| `AudioSource.velocityUpdateMode`, `AudioListener.velocityUpdateMode` | 2 | Doppler samples both transforms once per audio frame. Fixed mode needs velocities from the physics step and an oracle case with different fixed and render cadences. |
| `AudioSettings.audioSpatialExperience` | 1 | Neither host provides a head pose or a spatial listening mode for this stereo graph. |
| `AudioSettings.outputSampleRate`, `AudioSettings.speakerMode` | 2 | The hosts create their own output context. The setters cannot reconfigure the device rate or the channel layout. The tested mixer uses stereo at 48 kHz. |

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
- Chorus: the measured swing at 48 kHz is max(2, 24 × delay in ms × depth²) samples. The 10, 20, 30 and 40 ms sweep at depth 0.5 disproved the earlier constant-delay assumption. The host oscillator starts at a different phase. Isolated `wetMix2` and `wetMix3` clicks in Unity have dry sound only. Exclude both from the graph key to preserve oscillator phase when these values change.
- A spectrum is the magnitude of 2N samples times 1.25 / N, for every window. Measured in Unity.
- `GetOutputData` and `GetSpectrumData` return the last samples that the host sent. The first call of a game returns zeros, one or two frames before the first samples.
- Reuse the host convolver. Cache each response by the twelve parameters that shape it. Apply send and dry gains on the node. Early reflections start at reflectionsDelay. Only the tail gets reverbDelay. Diffusion blends separated clusters with continuous noise and density changes the buildup. Shelf slopes and decay come from Unity burst measurements. Test references with attenuated bands as well as flat ones, since a flat shelf can hide a change in frequency.
- A reverb zone rings on after its source ends. Between `minDistance` and `maxDistance` the decay time follows the weight and the level follows the measured points.

## Differences of the reverb

The Unity reverb is not public. `test/audio/effects.mjs` compares the level from 100 ms to 500 ms and the decay time.

| Case | Level, engine minus Unity | Decay time, engine / Unity |
| --- | --- | --- |
| Preset Generic | 0.0 dB | 1.26 s / 1.23 s |
| Preset Cave | +0.1 dB | 2.48 s / 2.57 s |
| `decayTime` 0.5 and 3 (filter) | 0.0 and +0.1 dB | 0.43 / 0.42 s and 2.52 / 2.23 s |
| Zone, Cave | 0.0 dB | 2.36 s / 2.41 s |

2026-12-30, browser and Linux. The 15 newly checked reverb members have a 1 dB limit on the change in level. The largest error was 0.61 dB for the late sound of a zone with 100 ms reverb delay. Early energy uses 20–100 ms. Decay uses the existing ratio of 0.625 to 1.6. The test also checks gaps at zero diffusion and the onset of the zone with delayed reverb. The checks cover these measurements. Individual sample phases can differ.

Older cases retain their limits. Change minus Unity change for `room`, `reverbLevel` and `reverb` within 0.2 dB. `decayHFRatio` +2.3 and +2.8 dB. `reverbDelay` -1.7 dB (filter). `reflectionsDelay` -1.8 and -0.9 dB. Zone `decayTime` 0.5: -4.4 dB.

## Host changes that ThreeBlood needs

The engine needs ThreeBlood 1.1.0. It does not build with 1.0.3. That version has the matrix, the buffer channels, the effect nodes and the output data. These items stay.

1. **Capture.** `Microphone` needs a command that opens the input device and returns samples in the frame input. For example, enumerate devices, start capture with ID 42, empty device name and 48000 Hz, return mono float blocks with ID and sample offset, and stop ID 42. Use getUserMedia in the browser and PipeWire or ALSA on Linux.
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

- [x] The effects change the sound as in Unity — proof: `node test/audio/effects.mjs` — Evidence: 2026-12-30, all 53 cases pass in the browser (Debian laptop, `laptop.sh --gpu`) and on Linux (desktop, `desk.sh`).
- [ ] The work list is complete — covers AC-1. 11 members stay open, see "Open members".
