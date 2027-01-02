# The position of BloodVolt

**The Unity API you know, faster than Unity.**

BloodVolt is a 3D game engine for developers and AI agents who know Unity and want more speed. They write the calls that they know already, and each speed claim has a measurement against the real Unity.

## Who it is for

1. **A developer who knows Unity** and has a game that the engine makes slow: many scripts, objects, characters or agents.
2. **An AI agent** that writes the game. Models know the Unity API from public code, so they need no new API and fewer tries.
3. **A developer who wants one source** for the browser and native programs.

## The promise and its proof

| We say | The proof | Where |
|---|---|---|
| You know the API already | Each v1 member has a test that compares it with a real Unity Editor | [Status](../README.md#status) |
| Faster than Unity | 8 of 11 cases have a valid result, and all 8 are 1.5 to 8 times faster on Linux | [Benchmarks](performance/README.md) |
| The same picture | The same scene in both engines, compared by a test | [Benchmarks](../README.md#benchmarks) |
| One source, six targets | CI plays the sample game on five native systems. A test plays it in Chromium | [Platforms](../README.md#platforms) |

Lead with the API and the speed together. Speed alone is a claim that many engines make. A known API alone is a copy. **Both together, with the real Unity as the judge, is what other Blood engines do not have.**

## What we do not claim

- **Ready for real games.** It is an early version.
- **Faster everywhere.** Three cases have no valid result, and four cases are slower in the browser than in a native rival.
- **Online worlds, a visual editor, or Unity projects that open here.** We do not have them.
- **Real phones.** The emulator and the simulator are the only tested ones.

## The words

- Say "the Unity API", and not "a Unity clone" or "a Unity replacement".
- Give a number with its case and its system. Write "on Linux" beside each factor.
- ThreeBlood is the foundation that draws. BloodVolt is the full game engine.

## What makes the position stronger

1. A benchmark of a complete game that a visitor can run with one command.
2. Valid results for the three open cases.
3. The speed in the browser under load, because many visitors try that first.
4. One run on a real phone.
