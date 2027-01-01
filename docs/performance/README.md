# Speed gate

Unity numbers that the other PRDs compare with, and the three engines side by side. `tools/speed-gate <engine> --all`
measures them, `tools/speed-gate --table` writes this file.

## Machine and settings

- AMD Ryzen 9 5900X 12-Core Processor, 24 threads, NVIDIA GeForce RTX 2080 Vulkan, Linux 7.3.8-1-cachyos.
- Unity 6000.7.0f1. Release build, Vulkan, Linear color space, 1280×720 window, no vsync, no frame limit, X11.
- Quality: forward rendering, 4x MSAA, one sun, four shadow cascades of 2048 to 160 m, multithreaded rendering, GPU skinning.
- **The desktop release player is Mono**: this Editor has no Linux IL2CPP module for it. The headless server player has IL2CPP,
  so its column is the number for a gate that says IL2CPP. It draws nothing, so it has no render or GPU time.
- `-batchmode -nographics` for the headless player. Warm-up 3 s, then 5 s (the boxes: 500 fixed steps).
- Godot 4.7.1-stable (official): release export, Vulkan Forward+, Jolt Physics, 4x MSAA, `rivals/godot/`. MultiMesh for equal objects,
  `GPUParticles3D`, `NavigationAgent3D`. Headless for the CPU cases; boxes and agents run one physics step a frame.
- This engine: `bench/cases/` through the Unity API, release build. CPU cases: the app without a window
  (`drive.py`). Drawn cases: the native host. Browser: Chromium with no vsync and no frame limit (`web.mjs`).
- **Each player runs on the threads of one L3 cache group (`taskset`): 0-5,12-17 or 6-11,18-23.** The engines of one case use the same group.
- Cases: `rivals/unity/Assets/Runtime/Cases.cs`. Characters are an FBX with a generic avatar and no Transform for each bone.
- Stress scene: `Stress.cs`. Trees and rocks are `Graphics.RenderMeshInstanced` in 45 m cells (the fastest of four ways measured), the town is static batched.
  Pictures beside the ThreeBlood one: `tools/speed-gate <engine> stress --picture`.
- A run counts when the load was under 8 before it and, for the player that draws, the GPU under 15% used. Three runs must be at most 5% apart.

## Three engines

p50 / p95 in ms of the number of the gate (`stress`: frame time). The CPU cases run in the headless players, the
drawn cases and the stress scene in the window players. Godot scripts are GDScript: the installed Godot has no C#.
**† is not a valid time:** fewer than 3 quiet runs, or runs more than 5% apart. Do not compare it.
Not in this comparison: Unity DOTS and Burst jobs, C++ modules for Godot. The factor is the faster rival over this
engine (`stress`: frames per second), and it counts only when all runs are valid and the drawing is the same.
`tools/speed-gate --round <case|cpu|drawn|stress|web>` measures it.

| Case | Compare | Unity | Godot | This engine, Linux | This engine, browser | Factor | In the browser |
|---|---|---:|---:|---:|---:|---|---|
| `transforms1` | script | 0.179 / 0.191 | 1.560 / 1.661 † | 0.096 / 0.113 | 0.165 / 0.255 † | 1.9× (**not valid**: godot: 5.1% apart) | 1.1× (**not valid**: godot: 5.1% apart; blood: 9.1% apart) |
| `transforms8` | script | 0.320 / 0.332 | 1.781 / 1.885 | 0.127 / 0.133 | 0.215 / 0.300 | 2.5× | 1.5× |
| `updates` | main | 0.368 / 0.376 | 0.641 / 0.662 | 0.045 / 0.050 | 0.135 / 0.695 | 8.1× | 2.7× |
| `boxes` | script | 0.907 / 1.247 † | 1.924 / 2.403 † | 0.594 / 0.693 | 1.005 / 1.280 † | 1.6× (**not valid**: unity: 12.5% apart; godot: 9.2% apart) | 0.9× (**not valid**: unity: 12.5% apart; godot: 9.2% apart; blood: 6.9% apart) |
| `cubes` | main | 2.470 / 2.759 † | 0.663 / 0.902 † | 0.325 / 0.447 † | 0.775 / 1.240 | 1.9× (**not valid**: unity: 23.5% apart; godot: 7.2% apart; blood: 7.1% apart) | 0.9× (**not valid**: unity: 23.5% apart; godot: 7.2% apart) |
| `characters` | main | 0.533 / 0.701 | 1.733 / 1.992 | 0.199 / 0.270 | 0.490 / 1.290 † | 2.7× | 1.0× (**not valid**: blood: 12.6% apart) |
| `particles` | main | 5.184 / 6.229 † | 0.082 / 0.128 † | 0.078 / 0.101 † | 0.705 / 0.995 | 1.0× (**not valid**: unity: 14.8% apart; godot: 6.0% apart; blood: 6.0% apart) | 0.1× (**not valid**: unity: 14.8% apart; godot: 6.0% apart) |
| `agents` | main | 0.661 / 0.740 | 0.366 / 0.567 | 0.270 / 0.342 | 0.480 / 0.590 | 1.4× | 0.8× |
| `stress` | frame | 2.055 / 2.353 | 2.550 / 3.055 | 1.066 / 1.293 | 1.665 / 2.165 | 1.9× | 1.2× |
| `ui` | main | 0.235 / 0.300 | – | 0.092 / 0.125 | – | 2.6× (**missed**: GPU p50 0.174 ms, the faster rival 0.152 ms) | – |
| `game` | frame | 0.555 / 0.713 | – | 0.378 / 0.483 | – | 1.5× | – |

## Unity gate numbers

p50 / p95 in ms. `script` is the time of the work that the case names, `main` the main thread of the frame.
A valid case has 3 quiet runs at most 5% apart and shows their median. A case marked **not valid** shows its
fastest quiet run, because other load only makes a run slower: read it as provisional.
`tools/speed-gate unity --all` measures only what is missing.

| Case | What it does | Compare | Mono player | IL2CPP headless | Runs apart |
|---|---|---|---|---|---|
| `empty` | Camera only, the baseline | main | 0.084 / 0.118 | – | player: 3 runs, 1.0% |
| `transforms1` | 10,000 transforms at depth 1: set every localPosition, then read every position | script | 0.344 / 0.441 | 0.179 / 0.191 | player: 3 runs, 2.8%, server: 3 runs, 3.5% |
| `transforms8` | 10,000 transforms in chains of 8: set every localPosition, then read every position | script | 0.495 / 0.646 | 0.320 / 0.332 | player: 3 runs, 3.5%, server: 3 runs, 2.2% |
| `updates` | 10,000 scripts with `Update` | main | 1.016 / 1.340 | 0.368 / 0.376 | player: 3 runs, 3.6%, server: 3 runs, 1.1% |
| `boxes` | 1,000 falling boxes with sleep disabled, one `Physics.Simulate(0.02f)`, steps 1 to 500 | script | 0.954 / 1.201 | 0.907 / 1.247 | player: 3 runs, 0.8%, server: **not valid**, 12.5% apart |
| `cubes` | 10,000 moving cubes, one instanced material | main | 2.470 / 2.759 | – | player: **not valid**, 23.5% apart |
| `characters` | 120 animated characters | main | 0.533 / 0.701 | – | player: 3 runs, 4.2% |
| `particles` | 100,000 particles, 5 modules | main | 5.184 / 6.229 | – | player: **not valid**, 14.8% apart |
| `agents` | 300 agents on a navigation mesh with 100 obstacles | main | 0.936 / 1.033 | 0.661 / 0.740 | player: 3 runs, 2.3%, server: 3 runs, 2.8% |
| `stress` | The stress scene, orbit camera | frame | 2.055 / 2.353 | – | player: 3 runs, 0.4% |
| `ui` | 200 elements of UI Toolkit, one label with a new text in each frame | main | 0.235 / 0.300 | – | player: 3 runs, 0.8% |
| `game` | The sample game at 1920×1080, no input: three wardens chase the player | frame | 0.555 / 0.713 | – | player: 3 runs, 1.3% |

## Frame detail of the Unity release player

| Case | FPS | Frame | Script | Main thread | Render thread | GPU | Load |
|---|---|---|---|---|---|---|---|
| `empty` | 6301 | 0.152 / 0.221 | – | 0.084 / 0.118 | 0.037 / 0.060 | 0.086 / 0.089 | 4.8–7.8 |
| `transforms1` | 2158 | 0.439 / 0.578 | 0.344 / 0.441 | 0.420 / 0.553 | 0.040 / 0.062 | 0.133 / 0.137 | 2.9–4.1 |
| `transforms8` | 1556 | 0.598 / 0.795 | 0.495 / 0.646 | 0.578 / 0.766 | 0.042 / 0.064 | 0.153 / 0.159 | 3.3–7.2 |
| `updates` | 916 | 1.037 / 1.363 | – | 1.016 / 1.340 | 0.042 / 0.063 | 0.189 / 0.235 | 1.6–2.2 |
| `boxes` | 786 | 1.273 / 1.535 | 0.954 / 1.201 | 1.253 / 1.500 | 0.072 / 0.106 | 0.141 / 0.157 | 5.5–6.7 |
| `cubes` | 368 | 2.686 / 3.036 | 0.700 / 0.799 | 2.470 / 2.759 | 0.189 / 0.400 | 0.456 / 1.439 | 3.9–5.1 |
| `characters` | 1400 | 0.681 / 0.901 | – | 0.533 / 0.701 | 0.057 / 0.163 | 0.656 / 0.675 | 2.4–6.2 |
| `particles` | 92 | 10.735 / 12.461 | – | 5.184 / 6.229 | 3.607 / 4.690 | 3.549 / 4.566 | 3.0–3.8 |
| `agents` | 1042 | 0.952 / 1.052 | 0.039 / 0.055 | 0.936 / 1.033 | 0.070 / 0.099 | 0.265 / 0.280 | 4.6–9.1 |
| `stress` | 478 | 2.055 / 2.353 | 0.130 / 0.367 | 1.149 / 1.681 | 1.061 / 1.192 | 2.038 / 2.196 | 1.9–5.2 |
| `ui` | 3805 | 0.252 / 0.320 | 0.005 / 0.007 | 0.235 / 0.300 | 0.048 / 0.067 | 0.152 / 0.154 | 2.5–3.8 |
| `game` | 1763 | 0.555 / 0.713 | – | 0.272 / 0.340 | 0.319 / 0.367 | 0.534 / 0.550 | 3.0–4.7 |
