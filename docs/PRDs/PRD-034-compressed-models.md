# PRD-034 — Resources loads compressed models

**Status:** NOT STARTED
**Priority:** P2 — a `.glb` file that needs Draco or KTX2 does not load at all (AC-1).
**Complexity:** 1 (LOW)
**Owner:** João
**Depends on:** PRD-015
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

`Resources.Load<GameObject>` reads a `.glb` file in `assetsPrefab` (`src/assets/prefab.blood`). It calls `three.GLTFLoader.parseAsync(three.GLTFLoader.new(), …)` and registers no decoder. ThreeBlood has decoders for Draco, KTX2 and meshopt, but as in Three.js the loader uses them only after `setDRACOLoader`, `setKTX2Loader` and `setMeshoptDecoder`.

From the code of the ThreeBlood loader, a model that requires one of them fails, and the game logs "is not a glTF model that the loader reads". This was read in the code and not run. The first test of this PRD confirms it.

Unity loads compressed models with packages such as glTFast. Files from the usual tools (gltfpack, glTF-Transform) use these three extensions.

## Solution

Register the three ThreeBlood decoders in `assetsPrefab`, with the renderer of the player for `detectSupport`. No new library: texture and mesh decoding stay in ThreeBlood (roadmap, lane rule 12).

ThreeBlood PRD-029 and PRD-030 make the same decoders faster and keep textures compressed on the graphics card. This engine gets that with the next ThreeBlood version. This PRD does not wait for them.

Risk: the decoders can add to the size of each game. AC-3 measures it.

## Non-Goals

- `ImageConversion.EncodeToEXR`. The EXR writer of [blood-3d-formats](https://github.com/needle-tools/blood-3d-formats) could provide it, but no game or test needs it now.
- Compressing models when a game is built.

## Acceptance Criteria

- [ ] AC-1 [local]: `Resources.Load<GameObject>` gives a prefab with the right number of vertices for one Draco, one meshopt and one KTX2 model. The test fails before the change. — proof: `node test/assets.mjs` — Evidence: pending.
- [ ] AC-2 [local]: The KTX2 model shows its texture in the browser and on Linux. — proof: `node test/assets.mjs` with a picture of each — Evidence: pending.
- [ ] AC-3 [local]: The sample game grows by at most 5% in the browser build, with the sizes before and after in this PRD. — proof: `tools/web/build examples/game` — Evidence: pending.

## Integration Ledger

| Capability | Consumer path | Disposition | Evidence |
|---|---|---|---|
| Compressed models | `Resources.Load<GameObject>` → `assetsPrefab` → `three.GLTFLoader` | Adds the three decoders to the existing call | AC-1, AC-2 |

## Execution Phases

#### Phase 1: Register the decoders

**Status:** NOT STARTED
**Files:** src/assets/prefab.blood, test/assets.mjs, test/assets/
**Implementation:** Add three small models with a free license to the test and see it fail. Register the decoders. Compare the pictures of both hosts.

- [ ] A compressed model loads and draws on both hosts. — proof: `node test/assets.mjs` — covers AC-1, AC-2, AC-3.
