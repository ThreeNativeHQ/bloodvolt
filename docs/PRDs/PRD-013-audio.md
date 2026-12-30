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

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 013` — Evidence: open. 2026-12-29: 83 of 146 members are checked, 26 more have a `skip` reason, 63 stay open. See "Open members".
- [x] AC-2 [local] Rolloff, pan and Doppler factors equal Unity at 100 positions within 1%. — proof: `node test/audio.mjs` — Evidence: 2026-12-29, Debian laptop, "rolloff, pan, spread and spatial blend at 100 positions" and "Doppler pitch" pass. The test compares the factors that the engine computes. The host applies one gain for each voice (host change 1).
- [x] AC-3 [local] `isPlaying`, `time` and `timeSamples` follow Unity for a script of 20 calls. — proof: `node test/audio.mjs` — Evidence: 2026-12-29, Debian laptop, "isPlaying, time and timeSamples follow Unity through a script of calls" passes.
- [x] AC-4 [local] The rendered output of 5 scenes has the expected level within 1 dB, browser and Linux. — proof: `node test/audio/render.mjs` — Evidence: 2026-12-29, 12 scenes with a level and 2 pitches. Browser (Debian laptop, `laptop.sh --gpu`) and Linux (desktop, `AUDIO_PART=linux`): every level is within 0.01 dB of Unity, pitches 660 Hz and 452.9 Hz equal Unity.

## Open members

| Members | Count | What they wait for |
| --- | --- | --- |
| Chorus, distortion, echo, reverb filter and reverb zone members | 43 | Effect nodes (host change 3). Defaults and presets already equal Unity, but the sound does not change. |
| `Microphone` | 6 | Capture (host change 4). |
| `GetOutputData`, `GetSpectrumData` of source and listener | 4 | An analyser (host change 5). |
| `panStereo`, `spatialBlend`, `spread` | 3 | A gain matrix (host change 1). The factors already equal Unity. |
| `bypassReverbZones`, `reverbZoneMix` | 2 | Reverb (host change 3). |
| `velocityUpdateMode` (two), `audioSpatialExperience`, `outputSampleRate`, `speakerMode` | 5 | No test shows an effect. The engine only keeps the value. |

## Decisions

- The engine holds all playback state in component columns. Once per frame `audioFrame` makes the host voices match it. The engine uses the `three.gpu.audio*` commands, not the ThreeBlood `Object3D` audio objects.
- The audio clock is the game clock in blocks of 1024 samples at 48 kHz, as Unity reports `dspTime`. `Time.timeScale` does not change it.
- No ThreeBlood panner. The mix law of Unity (rolloff, pan, spread, spatial blend, Doppler) runs in the engine. The host gets one gain and one playback rate for each voice. The HRTF and inverse distance panner of the hosts differ from Unity.
- A low pass is two host biquads and a high pass is one, with the Q values that the Unity gains give. A filter on the listener runs on each voice, because filters commute and the host listener holds one node.
- The logarithmic rolloff does not stop at `maxDistance`. Unity 6000.7 mixes it so, though its manual says that it stops.
- A low pass with a custom curve has the cutoff 10 + value x 21990 Hz, where the curve runs over distance / maxDistance. The default cutoff is 5007.7 Hz, as Unity reports it.
- `spatialize` and `spatializePostEffects` have a `skip` line. A spatializer is a native plugin of Unity, and this engine does not load one.
- A low pass with a custom curve: `cutoffFrequency` reads the curve at distance 0, and the filter reads it at the distance of the source. Unity does the same.
- `SetScheduledStartTime` has no effect in the frame of `PlayScheduled`, as measured in Unity.
- `AudioClip` from a file comes with `Resources.Load` of PRD-015.
- `tools/api-status.mjs` reads `Type.r#name`, so that `AudioSource.loop` counts.
- Until the host can pan, a voice has the gain that keeps the power of the two Unity channels. A centered source is exact.

## Host changes that ThreeBlood needs

The engine cannot do these with the pinned ThreeBlood. The coordinator makes them there.

1. **A 2x2 gain matrix for each voice.** Example: play a mono clip of constant 1.0 with `panStereo = -1`. Unity mixes left 1.0 and right 0.0. The hosts can only scale both channels. Needed: `three.gpu.audioSetMatrix(audioId, leftFromLeft, rightFromLeft, leftFromRight, rightFromRight)`, with `ChannelSplitterNode`, four gains and `ChannelMergerNode`. A stereo source in space needs all four values.
2. **A buffer with channels.** Command 43 makes a mono buffer. Example: `AudioClip.Create("s", 48000, 2, 48000, false)` with left 0.8 and right 0.2 must play 0.8 left and 0.2 right. Needed: `audioBufferCreate(id, contextId, sampleRate, samples, channels)` with interleaved samples.
3. **Effect nodes.** `AudioEchoFilter` needs a delay with feedback, `AudioDistortionFilter` a wave shaper, `AudioChorusFilter` three delays with an oscillator, `AudioReverbFilter` and `AudioReverbZone` a convolver. The components keep their values now and do not change the sound.
4. **Capture.** `Microphone` needs a command that opens the input device and returns samples in the frame input.
5. **Output samples.** `GetOutputData` and `GetSpectrumData` of `AudioSource` and `AudioListener` need an analyser on a voice and on the output, for example `three.gpu.audioOutputData(audioId, samples)`, which answers in the frame input. These members are not in Blood yet.
6. **A hidden window error on Linux.** This is not needed for a sound feature. Run a native app under `xvfb-run` with `VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json`. The host panics at `main.rs` in `tick` (`self.gpu.as_mut().unwrap()`), and the real message (the host refuses a CPU adapter) does not show. Needed: `RedrawRequested` does nothing while `gpu` is `None`.

## Execution Phases

#### Phase 1: Sources and clips

**Status:** DONE
**Implementation:** Playback and spatial sound.

- [x] Factors equal Unity — covers AC-2, AC-3.

#### Phase 2: Filters and the rest

**Status:** IN PROGRESS
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1, AC-4. AC-4 passes. AC-1 waits for the host changes above.
