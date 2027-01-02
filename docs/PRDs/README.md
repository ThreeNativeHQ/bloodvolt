# PRD index

The [roadmap](../releases/v1.0.0.md) has the order, the gates, the API rules and the lane rules. The next version is [v0.2.0](../releases/v0.2.0.md). The [charter](../../CHARTER.md) governs all PRDs.

| PRD | Deliverable | Depends on | Lane |
|---|---|---|---|
| [001](done/PRD-001-foundation.md) | Done · Foundation: dependency, builds, inventory, chart, reference tool | — | coordinator |
| [002](done/PRD-002-language.md) | Done · Language layer: write Blood like C# for Unity | 001 | Astra 6.3 medium |
| [003](done/PRD-003-objects.md) | Done · Objects, components, transforms and scenes | 001 | Astra 6.3 medium |
| [004](done/PRD-004-scripts.md) | Done · Scripts, lifecycle, coroutines and time | 002, 003 | Astra 6.3 medium |
| [005](PRD-005-math.md) | Math: vectors, quaternions, matrices, curves, random | 001 | Sonnet 5.6 high |
| [006](done/PRD-006-render.md) | Done · Cameras, renderers, materials and drawing | 003, 005 | Astra 6.3 medium |
| [007](done/PRD-007-lights.md) | Lights, shadows, ambient light and reflections | 006 | Astra 6.3 medium |
| [008](done/PRD-008-mesh.md) | Done · Meshes, primitives, lines and trails | 003, 005 | Sonnet 5.6 high |
| [009](done/PRD-009-textures.md) | Done · Textures, render textures and sprites | 006 | Sonnet 5.6 high |
| [010](done/PRD-010-physics.md) | Done · Physics: rigid bodies, colliders, joints, queries | 003, 005 | Astra 6.3 medium |
| [011](done/PRD-011-animation.md) | Done · Animation: clips, Animator, skinned meshes | 004, 008 | Astra 6.3 medium |
| [012](done/PRD-012-input.md) | Done · Input, screen, cursor and application | 004 | Sonnet 5.6 high |
| [013](done/PRD-013-audio.md) | Done · Audio sources, clips, listener and filters | 004 | Sonnet 5.6 high |
| [014](done/PRD-014-particles.md) | Done · Particle system | 006 | Astra 6.3 medium |
| [015](done/PRD-015-assets.md) | Done · Resources, JSON and saved data | 004 | Sonnet 5.6 high |
| [016](done/PRD-016-canvas.md) | Canvas, RectTransform and text | 009 | Sonnet 5.6 high |
| [017](done/PRD-017-navigation.md) | Done · Navigation mesh and agents | 010, 023 | Astra 6.3 medium |
| [018](PRD-018-speed.md) | Speed gate against the Unity release player | 001 | Sonnet 5.6 high |
| [019](done/PRD-019-release.md) | Done · Sample game and v1 release | 006, 007, 010, 011, 012, 015, 018 | Sonnet 5.6 high |
| [020](done/PRD-020-object-speed.md) | Object core speed: destroy, rotate, look up | 003 | Astra 6.3 medium |
| [021](done/PRD-021-script-speed.md) | Script speed: normal game scripts faster than Unity | 004, 020 | Astra 6.3 medium |
| [022](done/PRD-022-physics-speed.md) | Replaced by 023 · Physics speed: one step faster than PhysX | 010 | Astra 6.3 medium |
| [023](done/PRD-023-box3d.md) | Done · Physics on Box3D, in place of our own solver | 010 | Astra 6.3 medium |
| [024](done/PRD-024-threeblood-access.md) | Done · ThreeBlood is always available to a game | 006, 007 | Sonnet 5.6 high |
| [025](done/PRD-025-call-forms.md) | Every Unity form of a call | 003, 004, 005 | Sonnet 5.6 high |
| [026](PRD-026-twice-as-fast.md) | At least twice as fast as Unity and Godot | 018 | Sonnet 5.6 high, then Astra 6.3 medium |
| [027](PRD-027-browser-workers.md) | Physics and crowds on several cores in the browser | 017, 023, 026 | Astra 6.3 medium |
| [028](PRD-028-compiler-threads.md) | Threads for Blood code in the browser | 027 | Astra 6.3 medium |
| [029](done/PRD-029-cli.md) | Done · One download with a command-line tool | 027 | DeepSeek V4.1 Flash max |
| [030](done/PRD-030-ci.md) | Done · A light CI: our tests, one picture and a few speed checks | — | DeepSeek V4.1 Flash max |
| [031](PRD-031-lighting-differences.md) | In progress · Seven differences in light and materials that a game shows | — | DeepSeek V4.1 Flash max |
| [032](done/PRD-032-native-exports.md) | Done · One game on Linux, Windows, macOS, Android and the iOS simulator | 029 | Opus 5.6 high |
| [033](done/PRD-033-export-from-the-download.md) | Done · The download exports to Windows and Android too | 032 | Opus 5.6 high |
| [034](done/PRD-034-compressed-models.md) | Done · Resources loads Draco, KTX2 and meshopt models | 015 | DeepSeek V4.1 Flash max |
| [035](done/PRD-035-mac-download.md) | Done · The download works on a Mac and exports to macOS and iOS | 033, ThreeBlood 032 | — |
| [036](done/PRD-036-project-scaffold.md) | Done · Each game starts from `engine init`, with its folders and its agent instructions | 029 | DeepSeek V4.1 Flash max |
| [037](done/PRD-037-game-ui.md) | Done · A HUD from a UXML file with Tailwind classes | 016, 012, 032, 036 | Opus 5.6 high |
| [038](done/PRD-038-ui-input.md) | Done · A menu that works on every system | 037 | Opus 5.6 high |
| [039](PRD-039-touch-controls.md) | Gestures, text field, joystick and vibration | 038 | Opus 5.6 high |
| [040](done/PRD-040-engine-test.md) | Done · `engine test` plays a game with keys and proves that it works | 036, 043 for integration | Astra 6.3 medium |
| [043](done/PRD-043-engine-check.md) | Done · `engine check` finds type errors without a build | 036 | DeepSeek V4.1 Flash max |
| [044](done/PRD-044-one-html-file.md) | Done · A web game in one HTML file that opens with a double click | 036 for phase 2 | DeepSeek V4.1 Flash max |
| [045](done/PRD-045-frame-timing.md) | Done · Frame times that say what makes the game slow | 036 for phase 2 | DeepSeek V4.1 Flash max |
| [046](PRD-046-automatic-resolution.md) | A game keeps its frame rate by drawing fewer pixels | 045 | Opus 5.6 high |
| [047](done/PRD-047-starter-game.md) | Done · A new project can start as a complete game | 036, 040 | DeepSeek V4.1 Flash max |
| [048](done/PRD-048-app-settings.md) | Done · A game sets its name, id, version and icon, and the Application API returns them | 033, ThreeBlood 033 | Astra 6.3 medium |
| [049](PRD-049-addressables.md) | A game loads an asset when it needs it, and frees it after that | 015, ThreeBlood 040 | Sonnet 5.6 high |
| [050](PRD-050-streamed-audio.md) | A music clip set to Streaming plays without a full decode | 013, 015, ThreeBlood 041 | Sonnet 5.6 high |
| [051](PRD-051-world-streaming.md) | A large world loads around the player | 049 | Opus 5.6 high |
| [052](PRD-052-stricter-game-tests.md) | Game tests that catch more, and a stats line with draw calls | 040, 045 | Sonnet 5.6 high |
| [053](PRD-053-record-and-replay.md) | Record a game session and play it again | 052 | Opus 5.6 high |
| [054](PRD-054-inspect-a-running-game.md) | Agents read and change a running game | 015, 040 | Opus 5.6 high |
| [055](PRD-055-network-transport.md) | A game plays online with the Unity Transport API, over UDP with a WebSocket fallback | ThreeBlood 042 | Opus 5.6 high |
| [056](PRD-056-blood-physics.md) | Rejected · Physics in native builds runs in Blood | 023 | Sonnet 5.6 high |
| [057](PRD-057-smaller-download.md) | The engine download is small, and each target arrives at its first use | 029, 033, 035 | DeepSeek V4.1 Flash max |
