# PRD-024 — ThreeBlood is always available to a game

**Status:** NOT STARTED
**Priority:** P0 — A game must never stop at a hole in the Unity API.
**Complexity:** 5 (MEDIUM)
**Owner:** João
**Depends on:** PRD-006, PRD-007
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).

## Context

João on 2026-12-29: ThreeBlood "should be available always, so the AI can cover holes that the Unity API has". [Charter principle 4](../../CHARTER.md) has the rule.

Today a game can call `three.*` only if its `package.blood` lists `threeblood`. The scene, the camera and the renderer of the player are private, and most Unity objects do not give out the ThreeBlood object behind them. A game can make a ThreeBlood mesh, but it cannot add it to the picture.

## Solution

- The build adds `threeblood` to every game package, so `three.` and `tsl.` work without any setup.
- One small bridge, and nothing else that Unity does not have: `ThreeBlood.scene()`, `ThreeBlood.renderer()`, and `object3D()` on `GameObject`, `Camera`, `Light` and `Renderer`, `geometry()` on `Mesh`, `node()` on `Material`, `texture()` on `Texture`. `Material.fromNode(material)`, `Mesh.fromGeometry(geometry)` and `Texture.fromTexture(texture)` go the other way.
- A callback before and one after the scene is drawn, so that a game can add its own passes and post processing.
- `docs/threeblood.md`: when to use the bridge, the change of handedness (Unity is left-handed, ThreeBlood is right-handed, the Z axis flips), who owns an object, and five short recipes. Write it for an AI that writes game code.
- Every later PRD that puts a ThreeBlood object behind a Unity type adds it to the bridge.

**Files this lane owns:** `src/bridge.blood`, `docs/threeblood.md`, `examples/bridge/`, `test/bridge.mjs`, `test/bridge/`, and the game package step in `tools/workspace`

## Acceptance Criteria

- [ ] AC-1 [local] A game without `threeblood` in its `package.blood` calls `three.*` and `tsl.*`, and builds for the browser and Linux. — proof: `node test/bridge.mjs` — Evidence: open.
- [ ] AC-2 [local] A ThreeBlood mesh that the game adds to the scene is drawn with a Unity camera, in the right place, together with Unity objects. Depth between both is right. — proof: `node test/bridge.mjs`, with a picture — Evidence: open.
- [ ] AC-3 [local] A TSL node material on a Unity `Renderer`, and a post processing pass after the scene, work in both hosts. — proof: `node test/bridge.mjs` — Evidence: open.
- [ ] AC-4 [local] Destroying a Unity object keeps the bridge safe: the handle that a game still holds draws nothing and does not crash. — proof: `node test/bridge.mjs` — Evidence: open.
- [ ] AC-5 [local] A game that does not use the bridge has the same frame time and at most 1% more Wasm bytes. — proof: `node test/bridge.mjs` — Evidence: open.

## Decisions

None yet.

## Execution Phases

#### Phase 1: Access

**Status:** NOT STARTED
**Implementation:** The game package step and the bridge functions.

- [ ] A ThreeBlood mesh shows in a Unity scene — covers AC-1, AC-2, AC-4.

#### Phase 2: Materials and passes

**Status:** NOT STARTED
**Implementation:** Node materials, the two callbacks, the guide with its recipes.

- [ ] The recipes build and their pictures are right — covers AC-3, AC-5.
