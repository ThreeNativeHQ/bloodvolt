# PRD-006 — Cameras, renderers, materials and drawing

**Status:** IN PROGRESS
**Priority:** P0 — Nothing is visible without it.
**Complexity:** 9 (HIGH)
**Owner:** João
**Depends on:** PRD-003, PRD-005
**Lane:** Astra 6.3 medium. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-006.md)

## Context

ThreeBlood has a fast renderer with retained draw records, instancing and node materials. The Unity types that feed it do not exist.

## Solution

- `Camera` with all projections, viewport rectangles, clear flags, culling masks, depth order, target textures, and the screen, viewport and world conversions.
- `MeshRenderer`, shared and own materials, `MaterialPropertyBlock`, sorting, bounds and `isVisible`. `Material` with the property names of the Standard shader (`_Color`, `_MainTex`, `_Metallic`, `_Glossiness`, `_BumpMap`, `_EmissionColor`, …) and its keywords and modes.
- The look of the Standard shader and of `Unlit/Color`, `Unlit/Texture`, `Unlit/Transparent`, `Legacy Shaders/Diffuse`, `Sprites/Default` as ThreeBlood node materials. Fit them to measured Unity pictures and to the published formulas (GGX, Smith, Schlick, Disney diffuse). Do not read Unity shader source.
- `Graphics.DrawMesh`, `RenderMesh`, `RenderMeshInstanced`, `Blit`. `GL` immediate drawing, `Gizmos`, `LODGroup`, `QualitySettings`, `ComputeShader` and buffers with WGSL kernels.
- Objects with one mesh and one material draw as instances without a word from the author. Keep retained draw records valid between frames.

**Files this lane owns:** `src/render/`, `test/render.mjs`, `test/render/`, `test/golden/render/`, `test/render-speed.mjs`, `api/unity/checked/006.txt`

**Not in this PRD:** ShaderLab source files, surface shaders and scriptable render pipelines.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 006`. The 006a file lists 333 test entries, eight skips and twelve call form notes. The command exits 1 with 290 members left and no missing form diagnostics. See the 23 outstanding 006a members below. Lane 006b owns the rest.
- [x] AC-2 [local] Spheres with 5 × 5 metallic and smoothness values under one directional light match Unity on 99% of the pixels within 8 levels, browser and Linux. — proof: `node test/render.mjs`. The 1280 × 720 chart matched 99.55512% of pixels on both hosts after merging 3077726.
- [x] AC-3 [local] 20 scenes with cameras, viewports, layers, transparency order, property blocks and render modes match Unity on 99% of the pixels within 8 levels. — proof: `node test/render.mjs`. All 29 pairs passed at load 5.89/10.37/22.51. The minimum including the chart was 99.55512%. Scene 28 exercises a half-width, half-height centered viewport. It reached 100% on Linux and improved from 25% to 100% in Chromium.
- [ ] AC-4 [local] 10,000 cubes with one material, all moving, take at most half the CPU frame time of the Unity release player. — proof: `node test/render-speed.mjs`. After merging 3077726 the locked run measured 4.121 ms native median and 7.0907 ms p95 over 137 frames at load 13.33/26.11/37.39. Unity measured 3.759501 ms median and 6.788104 ms p95 over 300 frames at load 14.58/26.16/37.35. The limit was 1.8797505 ms. See the profile below.

## Decisions

- 2026-12-29 (ua006a). Leave this PRD open for 006b. Use the lane-specific 006a.txt for the new checks. The pre-existing 006.txt stays intact. Remove the superseded RenderTexture.SetGlobalShaderProperty skip from 009.txt.
- Composite the web player canvas over black. The untouched pixels outside the camera rectangle had shown the white page through the transparent canvas. The host change affects the page background behind transparent pixels, not render target alpha. The picture test compares the full frame.
- Keep the six built-in shaders. Their reflection tables come from the public Shader and Material queries in test/render/shaders/unity. Property IDs are process-local. Compare stability, name round trips and name/ID interoperability. The numbers Unity assigns are not portable between processes.
- Keep slot zero inline. Additional slots and indexed property blocks have separate storage. The mesh draw path still binds one ThreeBlood material. Manual Camera.Render runs callbacks immediately and queues the GPU submission for the host frame. The value test covers callback order and visible bounds. It cannot establish synchronous readback.
- Camera nested types use the roadmap spelling. For example, Camera_GateFitParameters.new(Camera_GateFitMode.Fill, 2.0) uses integer enum constants. The status tool sees the unqualified GateFitMode and GateFitParameters in api.json. The same applies to Camera_MonoOrStereoscopicEye and Camera_StereoscopicEye. The call form notes name those differences.

- 2026-12-29 (coordinator): The reference is the built-in pipeline and the Standard shader, because most public Unity code and training data uses them. URP comes after v1.

- Use the component numbers from `tools/lower/hierarchy.mjs` and the core packed component columns. PRD-008 can extend the cached primitive Mesh handle with id, ThreeBlood geometry and local bounds.
- Use a ThreeBlood directional light through the scene attachment until PRD-007 provides Light. The direct-light node uses [Burley diffuse](https://disneyanimation.com/publications/physically-based-shading-at-disney/), GGX, [Smith visibility](https://jcgt.org/published/0003/02/03/) and Schlick Fresnel. The linear float oracle in test/render/brdf measured 375 samples. Converting metallic from sRGB reduced absolute mean error from 0.61066 to 0.000078. Smoothness stays linear. The analytic check is a fit diagnostic, not an API value claim. The old 640 × 360 target required downsampling both hosts, which mixed edge samples differently. Compare the chart at the full common resolution without resampling. The Texture stand-in carries an id and optional ThreeBlood node. Normal and occlusion slot identity is tested. PRD-009 still supplies actual texture loading and camera targets. The direct-light node covers one directional light with static intensity. The copied property block covers tint, emission, metallic and smoothness.
- The speed test runs a 100 × 100 grid at 1280 × 720 on Linux. Both programs set all positions every frame, alternating by 0.125 m. The native host reports application plus draw submission time. The Mono release measures Linux main-thread CPU between Update calls, excluding sleep and worker threads. The first median was 1.7945 ms against 3.256371 ms (limit 1.628186 ms, load5 14.80 and 14.54). The redesign writes world matrices directly and bypasses basis recomputation for translated roots.

## Execution Phases

#### Phase 1: Camera, renderer, unlit

**Status:** IN PROGRESS
**Implementation:** `Camera`, `MeshRenderer`, `Material`, unlit shaders and automatic instances.

- [x] Camera and unlit pictures equal Unity within AC-3 tolerance on both hosts. AC-4 timing remains open.

#### Phase 2: Standard shader

**Status:** IN PROGRESS
**Implementation:** The lit look with maps and modes.

- [x] The sphere chart equals Unity — covers AC-2. The chart passed on both hosts.

#### Phase 3: Graphics, GL, compute, quality

**Status:** IN PROGRESS
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1. Graphics, GL, compute, quality and the remaining component members are open.

### Round 2 handoff

- The exact open list comes from `node tools/api-status.mjs --prd 006`. At this checkpoint it includes Camera (111 plus nested types), Renderer (39), MeshRenderer (9), Material (70), Shader (61), MaterialPropertyBlock (30), QualitySettings (71), Graphics (40), GL (36), ComputeShader (27), RenderParams (21), Gizmos (19), LODGroup (14), LOD, sorting groups, buffers, indirect arguments and enums. Those groups stay open. Do not infer full type coverage from the passing pictures.
- Added camera depth ordering, main camera lookup, field-of-view conversion, rays, renderer enabled state, bounds and sorting. The 1000 m orthographic ray origin differs by up to 0.000118 m. Direct unprojection and inverse view-projection both miss the tolerance, including Unity's own inverse matrix applied to the near point. The strict comparison is a named TODO in test/render.mjs. Both ray members stay unchecked. Perspective rays and the remaining view cases passed. Renderer.bounds still needs the custom world-bounds setter and reset.
- Regression checks after merging main and keeping both script callbacks passed for objects (99.86849% on both hosts) and scripts. The initial render comparison reproduced 82.10% before the new node. The related object-speed command failed rotation at 0.258499 ms versus 0.1766 ms (load5 14.19), and again at 0.262438 ms (load5 12.18). The cause is unverified.
- AC-4 remains open. The round 2 test now uses a normal Moving.Update script, a Vec of transforms and tools/native/build. It replaces the temporary entry injection used before PRD-004. Under the exclusive GPU lock, node test/render-speed.mjs reported 2.5248 ms median and 4.3706 ms p95 native (160 frames, load 18.29/13.20/12.45), versus 3.835472 ms median and 4.382653 ms p95 Unity Mono release (300 frames, load 17.38/13.10/12.42). Limit 1.917736 ms. These samples include a different script path from round 1.
- Native profile on the RTX 2080 Vulkan host at 1280 × 720, exclusive lock, load 19.39/13.23/12.45. Build with `tools/native/build test/render/moving <dir>`. Use STRESS_MODE=measure, STRESS_UNCAPPED=1, STRESS_SETTLE=2, STRESS_PROFILE=5 and `perf record -e cpu-clock:u -F 199 --delay 2000` on the host with app.so. Of 156 user-space samples, app.so accounted for 47.44%, NVIDIA 19.87%, vDSO 19.23%, libc 10.26% and the host executable 2.56%. The stripped app prevents attributing its share to individual functions. Captures of frames 3 and 4 showed the moving grid edge.
- Latest integration (5b01971, includes main 00a1933). The four requested regression commands exited 0. Objects retained 99.86849%, scripts passed, render kept all 28 picture pairs with one orthographic ray TODO, and object-speed rotation passed at 0.156379 ms against 0.1766 ms (load 18.55/32.71/26.81). AC-4 still fails. The first launch ended before acquiring the GPU lock. Reusing its already-built native binary with the same paired test under the exclusive lock gave 2.9105 ms median and 6.2443 ms p95 (138 frames, load 18.55/32.71/26.81), against 3.321603 ms median and 4.503351 ms p95 Unity (300 frames, load 18.91/32.55/26.79). The limit was 1.660802 ms. High load limits comparisons across runs.


### 006a verification

The Unity 6000.7 oracle fixtures cover camera matrices and lenses, renderer and material identity, copied arrays and blocks, global values and textures, probes, LOD data, enums, shader metadata and material variants. The value runner retains two explicit TODOs. The orthographic ray already missed at 1000 m. For the manual camera the Editor reported previousViewProjectionMatrix.m00 of 1.29903805 after two renders while this engine kept 1.15470052 from the last submitted projection.

AC-4 remains open. The exclusive GPU lock run of node test/render-speed.mjs measured 4.0478 ms median and 7.9625 ms p95 over 120 native frames at load 56.94/53.47/46.27. The Unity release player measured 4.974833 ms median and 7.792746 ms p95 over 300 frames at load 53.79/52.89/46.16. The half-time limit was 2.4874165 ms. A separate locked perf record at 199 Hz with 2 s delay sampled 135 user-space events with none lost at load 56.78/51.84/47.45.

| Sampled object | CPU samples |
|---|---:|
| app.so | 68.89% |
| libc.so.6 | 11.11% |
| NVIDIA GL core | 11.11% |
| threeblood-host | 5.19% |
| vDSO | 2.96% |

The profile cannot isolate a function inside the stripped application. The two previous changes to transform writes and the moving script path are recorded above. No additional speed redesign was justified under this load.

#### Remaining 006a API work

- Camera.AddCommandBuffer, AddCommandBufferAsync, GetCommandBuffers, RemoveAllCommandBuffers, RemoveCommandBuffer and RemoveCommandBuffers require the CommandBuffer type and a render event scheduler. Neither is present in the built-in host. RenderToCubemap needs a six-face camera target. RenderDontRestore has a submission path without an oracle comparison.
- Camera.ScreenPointToRay, ViewportPointToRay and previousViewProjectionMatrix remain unchecked for the two numerical differences above.
- Material.GetBuffer, GetConstantBuffer, SetBuffer, SetConstantBuffer and SetPass, MaterialPropertyBlock.SetBuffer and SetConstantBuffer, Shader.SetGlobalBuffer and SetGlobalConstantBuffer wait for 006b buffers and immediate drawing.
- Material.ComputeCRC has no verified equivalent for Unity's internal material serialization. Shader.GetPropertyDefaultIntValue has no integer property on the six measured shaders. Shader.WarmupAllShaders requires a host pipeline compilation hook.
- Extra material slots, probe blending, the effect of lighting flags, custom matrices on the GPU, depth/stencil subelements, multiple render targets, cross-fades and shader variant inheritance are not established by the value checks. Treat the measured cases as the boundary of the parity claim.
