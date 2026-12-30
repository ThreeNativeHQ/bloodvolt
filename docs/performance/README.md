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
| `transforms1` | script | 0.174 / 0.183 | 1.518 / 1.543 † | 0.152 / 0.161 | – | 1.1× (**not valid**: godot: 5.0% apart) | – |
| `transforms8` | script | 0.318 / 0.331 | 1.812 / 1.884 | 0.219 / 0.229 † | – | 1.4× (**not valid**: blood: 20.7% apart) | – |
| `updates` | main | 0.442 / 0.462 † | 0.655 / 0.689 | 0.045 / 0.050 | – | 9.9× (**not valid**: unity: 6.2% apart) | – |
| `boxes` | script | 0.955 / 1.240 | 1.805 / 2.173 | 1.289 / 1.479 † | – | 0.7× (**not valid**: blood: 7.3% apart) | – |
| `cubes` | main | 2.569 / 2.979 | 0.651 / 0.868 | 1.433 / 1.749 | – | 0.5× | – |
| `characters` | main | 0.497 / 0.570 † | 1.781 / 2.494 † | 0.419 / 0.499 | – | 1.2× (**not valid**: unity: 5.0% apart; godot: 6.2% apart) | – |
| `particles` | main | 4.814 / 5.940 † | 0.097 / 0.305 † | – | – | – | – |
| `agents` | main | 0.667 / 0.736 | 0.368 / 0.561 † | 1.032 / 1.138 | – | 0.4× (**not valid**: godot: 6.7% apart) | – |
| `stress` | frame | 2.050 / 2.313 † | 3.143 / 5.150 † | – | – | – | – |

## Unity gate numbers

p50 / p95 in ms. `script` is the time of the work that the case names, `main` the main thread of the frame.
A valid case has 3 quiet runs at most 5% apart and shows their median. A case marked **not valid** shows its
fastest quiet run, because other load only makes a run slower: read it as provisional.
`tools/speed-gate unity --all` measures only what is missing.

| Case | What it does | Compare | Mono player | IL2CPP headless | Runs apart |
|---|---|---|---|---|---|
| `empty` | Camera only, the baseline | main | 0.084 / 0.119 | – | player: **not valid**, 2 quiet runs of 3 |
| `transforms1` | 10,000 transforms at depth 1: set every localPosition, then read every position | script | 0.331 / 0.437 | 0.174 / 0.183 | player: **not valid**, 2 quiet runs of 3, server: 3 runs, 3.1% |
| `transforms8` | 10,000 transforms in chains of 8: set every localPosition, then read every position | script | 0.478 / 0.623 | 0.318 / 0.331 | player: **not valid**, 2 quiet runs of 3, server: 3 runs, 2.4% |
| `updates` | 10,000 scripts with `Update` | main | 1.035 / 1.345 | 0.442 / 0.462 | player: **not valid**, 2 quiet runs of 3, server: **not valid**, 6.2% apart |
| `boxes` | 1,000 falling boxes, one `Physics.Simulate(0.02f)`, steps 1 to 500 | script | 0.985 / 1.312 | 0.955 / 1.240 | player: **not valid**, 2 quiet runs of 3, server: 3 runs, 3.0% |
| `cubes` | 10,000 moving cubes, one instanced material | main | 2.569 / 2.979 | – | player: 3 runs, 3.8% |
| `characters` | 120 animated characters | main | 0.497 / 0.570 | – | player: **not valid**, 5.0% apart |
| `particles` | 100,000 particles, 5 modules | main | 4.814 / 5.940 | – | player: **not valid**, 2 quiet runs of 3 |
| `agents` | 300 agents on a navigation mesh with 100 obstacles | main | 0.907 / 1.065 | 0.667 / 0.736 | player: **not valid**, 2 quiet runs of 3, server: 3 runs, 0.2% |
| `stress` | The stress scene, orbit camera | frame | 2.050 / 2.313 | – | player: **not valid**, 1 quiet runs of 3 |

## Frame detail of the Unity release player

| Case | FPS | Frame | Script | Main thread | Render thread | GPU | Load |
|---|---|---|---|---|---|---|---|
| `empty` | 6301 | 0.152 / 0.210 | – | 0.084 / 0.119 | 0.037 / 0.060 | 0.086 / 0.088 | 4.8–7.8 |
| `transforms1` | 2131 | 0.434 / 0.587 | 0.331 / 0.437 | 0.413 / 0.550 | 0.041 / 0.062 | 0.136 / 0.143 | 3.7–7.7 |
| `transforms8` | 1653 | 0.572 / 0.760 | 0.478 / 0.623 | 0.552 / 0.735 | 0.041 / 0.062 | 0.153 / 0.159 | 3.4–7.2 |
| `updates` | 897 | 1.058 / 1.372 | – | 1.035 / 1.345 | 0.043 / 0.064 | 0.198 / 0.514 | 3.5–8.1 |
| `boxes` | 780 | 1.327 / 1.647 | 0.985 / 1.312 | 1.306 / 1.631 | 0.077 / 0.114 | 0.140 / 0.166 | 6.8–8.0 |
| `cubes` | 349 | 2.804 / 3.491 | 0.731 / 0.856 | 2.569 / 2.979 | 0.179 / 0.345 | 0.626 / 1.415 | 4.0–6.9 |
| `characters` | 1503 | 0.667 / 0.745 | – | 0.497 / 0.570 | 0.055 / 0.214 | 0.573 / 0.688 | 1.6–8.2 |
| `particles` | 100 | 10.081 / 11.875 | – | 4.814 / 5.940 | 3.583 / 4.304 | 3.539 / 4.490 | 6.5–8.9 |
| `agents` | 1052 | 0.925 / 1.147 | 0.035 / 0.052 | 0.907 / 1.065 | 0.068 / 0.103 | 0.263 / 0.286 | 5.4–7.4 |
| `stress` | 478 | 2.050 / 2.313 | 0.126 / 0.295 | 1.121 / 1.523 | 1.101 / 1.342 | 2.032 / 2.267 | 5.0–8.0 |
