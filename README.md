<div align="center">

<h1><img src="docs/images/banner.svg" width="600" alt="BloodVolt"></h1>

**The Unity API you know, faster than Unity.**<br>
A cross-platform 3D game engine, 1.5 to 8 times faster than Unity in [seven of ten benchmarks](#benchmarks) on Linux.<br>
You write [Blood](https://github.com/anomalyco/blood) in place of C#, and one source runs in the browser and as a native program.<br>
Built on [ThreeBlood](https://github.com/ThreeNativeHQ/threeblood), our 3D renderer.

[![Join the Discord](https://img.shields.io/badge/Discord-join-ff0000?logo=discord&logoColor=white&labelColor=000000)](https://discord.gg/WbZjUc32D3)
[![Release](https://img.shields.io/github/v/release/ThreeNativeHQ/bloodvolt?color=ff0000&labelColor=000000)](https://github.com/ThreeNativeHQ/bloodvolt/releases/latest)
[![CI](https://img.shields.io/github/actions/workflow/status/ThreeNativeHQ/bloodvolt/ci.yml?branch=main&label=CI&labelColor=000000)](https://github.com/ThreeNativeHQ/bloodvolt/actions/workflows/ci.yml)
[![Checked against Unity 6000.7](https://img.shields.io/badge/checked_against-Unity_6000.7-ff0000?logo=unity&labelColor=000000)](#status)
[![Blood 0.0.23](https://img.shields.io/badge/Blood-0.0.23-ff0000?labelColor=000000)](https://github.com/anomalyco/blood)
[![License: MIT](https://img.shields.io/github/license/ThreeNativeHQ/bloodvolt?color=ff0000&labelColor=000000)](LICENSE)
[![Platforms: web, Linux, Windows, macOS, Android, iOS simulator](https://img.shields.io/badge/platforms-web%20%7C%20Linux%20%7C%20Windows%20%7C%20macOS%20%7C%20Android%20%7C%20iOS%20simulator-ff0000?labelColor=000000)](#platforms)

<table>
<tr>
<td align="center" width="16%"><a href="#quick-start"><img src="docs/images/icons/start.svg" width="72" alt=""><br>Quick start</a></td>
<td align="center" width="16%"><a href="#what-you-write"><img src="docs/images/icons/scripts.svg" width="72" alt=""><br>What you write</a></td>
<td align="center" width="16%"><a href="#one-cli-and-five-mcp-servers"><img src="docs/images/icons/agents.svg" width="72" alt=""><br>CLI and MCP</a></td>
<td align="center" width="16%"><a href="#benchmarks"><img src="docs/images/icons/speed.svg" width="72" alt=""><br>Benchmarks</a></td>
<td align="center" width="16%"><a href="#platforms"><img src="docs/images/icons/run.svg" width="72" alt=""><br>Platforms</a></td>
<td align="center" width="16%"><a href="#status"><img src="docs/images/icons/tested.svg" width="72" alt=""><br>Status</a></td>
</tr>
</table>

[Guide](docs/guide.md) · [UI guide](docs/ui.md) · [Examples](examples/) · [Releases](https://github.com/ThreeNativeHQ/bloodvolt/releases) · [Contributing](CONTRIBUTING.md) · [Discord](https://discord.gg/WbZjUc32D3)

<img src="docs/images/lanterns.jpg" width="840" alt="A tall ship with lit sails on a dark sea that mirrors it, under the Milky Way and hundreds of glowing paper lanterns">

*1,200 lanterns, each with its own script, on a sea that mirrors the scene. Written with the Unity API only.*

<table>
<tr>
<td align="center" valign="top" width="50%"><b>923 FPS</b><br>in the town and forest. Unity: 478, Godot: 381</td>
<td align="center" valign="top" width="50%"><b>8.1×</b><br>faster than Unity with 10,000 scripts</td>
</tr>
<tr>
<td align="center" valign="top" width="50%"><b>2.7×</b><br>faster than Unity with 120 animated characters</td>
<td align="center" valign="top" width="50%"><b>6 targets</b><br>from one source, without a change in the game</td>
</tr>
</table>

*Release builds on Linux, one machine, median of three runs. BloodVolt keeps the shadows of still objects between frames. [All numbers and limits](#benchmarks)*

</div>

> [!WARNING]
> **This is an early version and not ready for real games.** It has no visual editor, and it does not open Unity projects or run C#.

## Why

- **You know the API already.** `GameObject`, `Transform`, `Rigidbody`, `Animator`, `ParticleSystem`, `NavMeshAgent` and coroutines have the names, arguments and callbacks of Unity.
- **Checked, not guessed.** A real Unity Editor writes the expected values and pictures. The tests compare BloodVolt with them.
- **Made for AI agents.** In the newest source, [one CLI and five MCP servers](#one-cli-and-five-mcp-servers) let an agent find assets, build the game and look at the result.

## Quick start

You need Linux x86-64 with glibc 2.34 or newer (Debian 12, Ubuntu 22.04) and a graphics card with Vulkan. The download is about 200 MB.

```sh
curl -fsSL https://github.com/ThreeNativeHQ/bloodvolt/releases/latest/download/install.sh | sh
engine new my-game
cd my-game
engine run
```

A window opens with a ring of spinning cubes. Change the speed of `Spinner` in the code and run it again. For the browser, use `engine run web`, which needs Python 3.

If the shell does not find `engine`, run `export PATH="$HOME/.local/bin:$PATH"`. The installer writes to `~/.local` and needs no root.

**Next:** [make your own game](docs/guide.md) · [write Unity scripts in Blood](docs/language.md) · [build from source](CONTRIBUTING.md#build-from-source)

## What you write

A script in Unity C#:

```csharp
public class Spinner : MonoBehaviour {
    public float speed = 90;

    void Update() {
        transform.Rotate(Vector3.up * speed * Time.deltaTime);
    }
}
```

The same script in BloodVolt:

```rust
pub struct Spinner { component: Component, speed: f32 = 90.0 }

fn Spinner.Update(mut this: Spinner) {
    transform.Rotate(Vector3.up * this.speed * Time.deltaTime)
}
```

The pictures match too. This is the town and forest of the benchmarks, in both engines:

| Unity 6000.7 | BloodVolt |
|:---:|:---:|
| <img src="docs/performance/stress-unity-orbit.png" alt="A town with red roofs in a pine forest, drawn by Unity"> | <img src="docs/performance/stress-blood-orbit.png" alt="The same town and forest, drawn by BloodVolt"> |

## One CLI and five MCP servers

You or your agent can make a complete game from the terminal. No editor is necessary.

| Command | What it does |
|---|---|
| `engine new <folder>` | Makes a game that runs, with an `AGENTS.md` that gives the rules to an agent |
| `engine run` or `engine run web` | Builds the game and opens it in a window or serves it for the browser |
| `engine shot <file.png> [seconds]` * | Plays the game without input and saves a picture, so an agent sees its own work |
| `engine api <words>` | Searches the API, so an agent does not guess a name |
| `engine build <target>` | Exports the game to one of [six targets](#platforms) |

`engine new` also connects Claude Code and Codex to five MCP servers: *

| MCP server | What your agent can do with it |
|---|---|
| `assets` | Find and download free models, textures and sounds |
| `game-references` | See how real games do a mechanic |
| `animation` | Read the bones and clips of a model |
| `sculpt` | Check a model that it builds from a picture |
| `devtools` | Open the browser version and look for errors |

\* In the newest source, not in release 0.1.1. To use it now, [build from source](CONTRIBUTING.md#build-from-source) and [put `engine` on your `PATH`](docs/guide.md#make-your-own-game). The MCP servers need Node 20.19 or newer, and `devtools` needs Chrome. The release download needs no Node. [All commands](docs/guide.md#make-your-own-game)

## BloodVolt and ThreeBlood

Both are [ThreeNative](https://github.com/ThreeNativeHQ) projects, written in Blood. ThreeBlood is the foundation, and BloodVolt is the full game engine on top of it.

| | [ThreeBlood](https://github.com/ThreeNativeHQ/threeblood) | **BloodVolt** |
|---|---|---|
| **What it is** | The 3D renderer | The full game engine |
| **API** | Three.js | Unity |
| **You get** | Scenes, cameras, lights, materials, shaders, model files, animation clips and sound, in the browser and on each system | All of that, plus game objects, scripts, physics, `Animator`, input, navigation, particles, UI, tests and the `engine` command |
| **Take it for** | A 3D picture, a viewer, or your own engine | A game |

You install only BloodVolt. It has its own ThreeBlood inside, and your game can [call it directly](docs/threeblood.md).

## Why the Unity and Three.js APIs

A new engine normally brings a new API, and on the first day nobody knows it. Many developers know Unity and Three.js already, and AI models know both from public code and documentation. So you or your agent can write a game from memory.

| Layer | API | What it does here |
|---|---|---|
| **The game** | Unity | Objects, scripts, physics, animation, sound and input. It covers a complete game, and its rules are well documented. |
| **The picture** | Three.js, in ThreeBlood | ThreeBlood draws what your Unity calls describe, so we do not write a second renderer. You call it directly only when the Unity API is not enough. |

- **A clear target.** Each call has a reference. We run the same scene in Unity or Three.js and compare the values and the pictures.
- **No dead end for the picture.** When the Unity API cannot draw what you need, call Three.js in the same file, for example for [your own shader](docs/threeblood.md).
- **The same outside, a new inside.** We keep the names and the behavior. The data layout, the scheduling and the work on the graphics card are our own, and the speed comes from there.

## Benchmarks

One scene with 4,000 trees, 6,000 rocks, 120 houses and 120 animated characters, at 1280×720 with 4× MSAA and shadows:

| Engine | FPS |
|---|---:|
| **BloodVolt, native Linux** | **923** |
| **BloodVolt, in Chromium** | **571** |
| Unity 6000.7 release player, native Linux | 478 |
| Godot 4.7.1, native Linux | 381 |

**In this scene, the browser version is faster than the native Unity player.**

Two conditions of this comparison:
- **Shadows:** BloodVolt keeps the shadows of objects that do not move. Godot draws all of them again in each frame. We did not measure how Unity does this, or how much of the gap comes from it.
- **Mono:** the Unity player uses Mono, because our Unity Editor has no IL2CPP module for the Linux desktop. The graphics card limits its frame here (2.03 of 2.05 ms), not the scripts.

The chart has all ten cases:

![Speed of BloodVolt and of Godot against Unity in ten cases, on a log scale](docs/performance/benchmarks.svg)

Release builds on Linux, Ryzen 9 5900X and GeForce RTX 2080, median of three runs, 2026-12-30. Unity DOTS and Burst are not in the comparison.

- **Hollow bars are not valid results yet.** Their runs are too far apart. Three of the ten cases have no valid result against Unity.
- **Particles:** BloodVolt and Godot run them on the graphics card, and Unity runs them on the processor. That is the reason for the large bar.
- **In the browser it is not faster everywhere.** The 300 agents, the particles, the falling boxes and the drawn cubes are slower there than in native Unity or Godot.

<details>
<summary><b>All numbers</b></summary>

<!-- speed:start (generated by `tools/speed-gate --table`, do not edit) -->
| Milliseconds, less is better | Unity | Godot | BloodVolt | Factor | In the browser |
|---|---:|---:|---:|---:|---:|
| 10,000 scripts with `Update` | 0.37 | 0.64 | 0.05 | **8.1×** | 0.13&nbsp;(2.7×) |
| 10,000 moving objects, 8 levels deep | 0.32 | 1.78 | 0.13 | **2.5×** | 0.21&nbsp;(1.5×) |
| 10,000 moving objects | 0.18 | 1.62&nbsp;† | 0.10 | **1.9×**&nbsp;† | 0.17&nbsp;(1.1×)&nbsp;† |
| 120 animated characters | 0.53 | 1.73 | 0.20 | **2.7×** | 0.52&nbsp;(1.0×)&nbsp;† |
| 100,000 particles | 5.28&nbsp;† | 0.08&nbsp;† | 0.08&nbsp;† | **1.0×**&nbsp;† | 0.70&nbsp;(0.1×)&nbsp;† |
| 1,000 falling boxes | 0.93&nbsp;† | 1.96&nbsp;† | 0.59 | **1.6×**&nbsp;† | 1.02&nbsp;(0.9×)&nbsp;† |
| 10,000 moving cubes, drawn | 2.50&nbsp;† | 0.66&nbsp;† | 0.34&nbsp;† | **1.9×**&nbsp;† | 0.78&nbsp;(0.9×)&nbsp;† |
| 300 agents on a navigation mesh | 0.66 | 0.37 | 0.27 | **1.4×** | 0.48&nbsp;(0.8×) |
| Town and forest, whole frame | 2.06 | 2.55 | 1.07 | **1.9×** | 1.67&nbsp;(1.2×) |
| 200 UI elements, one new text a frame | 0.23 | – | 0.09 | **2.6×** | – |
| Sample game, whole frame | 0.56 | – | 0.38 | **1.5×** | – |
<!-- speed:end -->

- **Factor:** BloodVolt against the faster of Unity and Godot. More than 1× is faster.
- **†** Not valid yet: the runs are more than 5% apart, or fewer than three are valid.
- **Engines:** Unity 6000.7.0f1 (IL2CPP for the cases without a picture, Mono for the others) and Godot 4.7.1 with GDScript, each on the same 12 threads.
- **Browser:** Chromium with worker threads, compared with the native Linux builds of Unity and Godot.
- **Particles:** a system that a script reads runs on the processor here too.

</details>

[Settings, times and limits](docs/performance/README.md) · [What made it faster, and what did not](docs/performance/learnings.md)

## Platforms

Write the game one time. `engine build <target>` makes each version.

| `engine build` | Result | Build on | Tested on |
|---|---|---|---|
| `web` | A page with WebGPU and Wasm | Linux | Chromium |
| `linux` | x86-64 program | Linux | A desktop and CI |
| `windows` | x86-64 program | Linux | CI, Windows Server 2025 |
| `android` | arm64 `.apk` | Linux | CI, in the emulator |
| `macos` | arm64 program | A Mac, from source | CI, macOS 15 |
| `ios` | Simulator app | A Mac, from source | CI, in the simulator |

[CI](.github/workflows/platforms.yml) plays the sample game on the five native systems and compares each picture with the one of Linux. Real phones are not tested yet. The [guide](docs/guide.md#export-a-game) has the steps for each system.

## Status

<!-- api-status:start (generated by `node tools/api-status.mjs`, do not edit) -->
**100.0% of the v1 API is checked against Unity** (4488 of 4488 members). 0 more exist in Blood without a check.

[![Status of the UnityEngine API in Blood](docs/api/status.svg)](ROADMAP.md)

One box is one type, one cell is one public member, and an enum is one cell. Green cells have a test that compares them with Unity 6000.7. The [roadmap](ROADMAP.md) gives the order, and [docs/api](docs/api/) lists the work for each PRD. [Differences](docs/api/differences.md) lists each exception with its reason.
<!-- api-status:end -->

**v1 is the part that a 3D game uses, about a third of the scripting API.** UI Toolkit, Physics 2D, tilemaps, terrain, Timeline, video and the scriptable render pipelines come after v1. The Unity Editor is not a goal.

## Documentation

| Read | To learn |
|---|---|
| [Guide](docs/guide.md) | Make, run and export a game, and all commands |
| [Scripts in Blood](docs/language.md) | Each difference between C# and Blood |
| [The UI](docs/ui.md) | Menus and a HUD with UI Toolkit elements and Tailwind classes |
| [ThreeBlood in a game](docs/threeblood.md) | Use the renderer directly |
| [Differences from Unity](docs/api/differences.md) | Each exception, with its reason |
| [Roadmap](ROADMAP.md) and [charter](CHARTER.md) | What comes next, and the rules of the project |
| Examples | [hello](examples/hello/main.blood), [ring](examples/ring/), [UI](examples/ui/) and the [sample game](examples/game/) |

## Contributing

Bug reports and pull requests are welcome. [CONTRIBUTING.md](CONTRIBUTING.md) shows how to build the engine and run the tests. You do not need Unity for that. Ask questions on [Discord](https://discord.gg/WbZjUc32D3).

Did a call behave differently than in Unity? [Open an issue](https://github.com/ThreeNativeHQ/bloodvolt/issues/new) with the smallest script that shows it.

## License

[MIT](LICENSE). This is a clean-room project: it has no Unity code and no connection to Unity Technologies. Unity is a trademark of its owner.

## ThreeNative repositories

| Repository | What it does |
|---|---|
| **bloodvolt** | The full game engine with the Unity API. You are here |
| [threeblood](https://github.com/ThreeNativeHQ/threeblood) | The 3D renderer with the Three.js API, and the foundation of BloodVolt |
| [threenative-engine](https://github.com/ThreeNativeHQ/threenative-engine) | Three.js-first game framework for WebGPU, with the same source on web and native |
| [threenative-gamedev-skills](https://github.com/ThreeNativeHQ/threenative-gamedev-skills) | Agent skills for animation, texturing, level art and performance |
| [threenative-asset-mcp](https://github.com/ThreeNativeHQ/threenative-asset-mcp) | MCP server that finds, inspects, converts and downloads game assets |
| [threenative-sculpt-mcp](https://github.com/ThreeNativeHQ/threenative-sculpt-mcp) | MCP server that guides and checks procedural Three.js models built from a reference image |
| [threenative-reverse-engineer-mcp](https://github.com/ThreeNativeHQ/threenative-reverse-engineer-mcp) | Mechanic cards and repository maps from classic 3D games |
