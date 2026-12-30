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
- **Each player runs on the threads 0-5,12-17 (`taskset`), one L3 cache group.** Compare on the same set.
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
| `transforms1` | script | 0.184 / 0.196 | 1.602 / 1.713 | 0.096 / 0.101 | 0.170 / 0.245 | 1.9× | 1.1× |
| `transforms8` | script | 0.341 / 0.352 | 1.883 / 1.930 | 0.154 / 0.160 | 0.250 / 0.330 | 2.2× | 1.4× |
| `updates` | main | 0.378 / 0.385 | 0.709 / 0.830 | 0.046 / 0.050 | 0.140 / 0.685 | 8.2× | 2.7× |
| `boxes` | script | 0.870 / 1.126 † | 1.872 / 2.150 | 0.620 / 0.725 | 1.930 / 2.490 | 1.5× (**not valid**: unity: 17.6% apart) | 0.5× (**not valid**: unity: 17.6% apart) |
| `cubes` | main | 2.385 / 2.700 | 0.650 / 0.715 | 0.603 / 0.637 | 0.895 / 0.965 † | 1.1× | 0.7× (**not valid**: blood: 21.7% apart) |
| `characters` | main | 0.497 / 0.572 † | 1.734 / 1.916 | 0.310 / 0.334 | 0.625 / 1.275 † | 1.7× (**not valid**: unity: 5.7% apart) | 0.8× (**not valid**: unity: 5.7% apart; blood: 20.9% apart) |
| `particles` | main | 4.917 / 6.184 † | 0.089 / 0.106 | 23.193 / 24.410 | 24.440 / 27.705 † | 0.0× (**not valid**: unity: 6.9% apart) | 0.0× (**not valid**: unity: 6.9% apart; blood: 10.2% apart) |
| `agents` | main | 0.710 / 0.865 † | 0.341 / 0.558 † | 0.350 / 0.388 † | 1.255 / 1.600 | 1.0× (**not valid**: unity: 5.8% apart; godot: 8.0% apart; blood: 6.4% apart) | 0.3× (**not valid**: unity: 5.8% apart; godot: 8.0% apart) |
| `stress` | frame | 2.081 / 2.399 | 2.602 / 3.155 | 1.471 / 1.739 | 1.875 / 2.355 † | 1.4× | 1.0× (**not valid**: blood: 11.8% apart) |
| `game` | frame | 0.551 / 0.770 | – | 0.384 / 0.595 | – | 1.4× | – |

## Unity gate numbers

p50 / p95 in ms. `script` is the time of the work that the case names, `main` the main thread of the frame.
A valid case has 3 quiet runs at most 5% apart and shows their median. A case marked **not valid** shows its
fastest quiet run, because other load only makes a run slower: read it as provisional.
`tools/speed-gate unity --all` measures only what is missing.

| Case | What it does | Compare | Mono player | IL2CPP headless | Runs apart |
|---|---|---|---|---|---|
| `empty` | Camera only, the baseline | main | 0.084 / 0.119 | – | player: **not valid**, 2 quiet runs of 3 |
| `transforms1` | 10,000 transforms at depth 1: set every localPosition, then read every position | script | 0.331 / 0.437 | 0.184 / 0.196 | player: **not valid**, 2 quiet runs of 3, server: 3 runs, 1.1% |
| `transforms8` | 10,000 transforms in chains of 8: set every localPosition, then read every position | script | 0.478 / 0.623 | 0.341 / 0.352 | player: **not valid**, 2 quiet runs of 3, server: 3 runs, 0.9% |
| `updates` | 10,000 scripts with `Update` | main | 1.035 / 1.345 | 0.378 / 0.385 | player: **not valid**, 2 quiet runs of 3, server: 3 runs, 3.9% |
| `boxes` | 1,000 falling boxes with sleep disabled, one `Physics.Simulate(0.02f)`, steps 1 to 500 | script | – | 0.870 / 1.126 | server: **not valid**, 17.6% apart |
| `cubes` | 10,000 moving cubes, one instanced material | main | 2.385 / 2.700 | – | player: 3 runs, 3.1% |
| `characters` | 120 animated characters | main | 0.497 / 0.572 | – | player: **not valid**, 5.7% apart |
| `particles` | 100,000 particles, 5 modules | main | 4.917 / 6.184 | – | player: **not valid**, 6.9% apart |
| `agents` | 300 agents on a navigation mesh with 100 obstacles | main | 0.907 / 1.065 | 0.710 / 0.865 | player: **not valid**, 2 quiet runs of 3, server: **not valid**, 5.8% apart |
| `stress` | The stress scene, orbit camera | frame | 2.081 / 2.399 | – | player: 3 runs, 0.9% |
| `game` | The sample game at 1920×1080, no input: three wardens chase the player | frame | 0.551 / 0.770 | – | player: 3 runs, 0.7% |

## Frame detail of the Unity release player

| Case | FPS | Frame | Script | Main thread | Render thread | GPU | Load |
|---|---|---|---|---|---|---|---|
| `empty` | 6301 | 0.152 / 0.210 | – | 0.084 / 0.119 | 0.037 / 0.060 | 0.086 / 0.088 | 4.8–7.8 |
| `transforms1` | 2131 | 0.434 / 0.587 | 0.331 / 0.437 | 0.413 / 0.550 | 0.041 / 0.062 | 0.136 / 0.143 | 3.7–7.7 |
| `transforms8` | 1653 | 0.572 / 0.760 | 0.478 / 0.623 | 0.552 / 0.735 | 0.041 / 0.062 | 0.153 / 0.159 | 3.4–7.2 |
| `updates` | 897 | 1.058 / 1.372 | – | 1.035 / 1.345 | 0.043 / 0.064 | 0.198 / 0.514 | 3.5–8.1 |
| `cubes` | 376 | 2.611 / 3.057 | 0.687 / 0.766 | 2.385 / 2.700 | 0.184 / 0.453 | 0.636 / 0.705 | 3.7–7.1 |
| `characters` | 1491 | 0.672 / 0.867 | – | 0.497 / 0.572 | 0.055 / 0.179 | 0.651 / 0.692 | 3.1–6.3 |
| `particles` | 97 | 10.363 / 12.178 | – | 4.917 / 6.184 | 3.691 / 4.702 | 2.489 / 4.463 | 2.8–5.4 |
| `agents` | 1052 | 0.925 / 1.147 | 0.035 / 0.052 | 0.907 / 1.065 | 0.068 / 0.103 | 0.263 / 0.286 | 5.4–7.4 |
| `stress` | 469 | 2.081 / 2.399 | 0.134 / 0.365 | 1.197 / 1.680 | 1.046 / 1.314 | 2.060 / 2.318 | 3.5–7.5 |
| `game` | 1748 | 0.551 / 0.770 | – | 0.280 / 0.352 | 0.321 / 0.413 | 0.528 / 0.736 | 3.5–4.9 |
