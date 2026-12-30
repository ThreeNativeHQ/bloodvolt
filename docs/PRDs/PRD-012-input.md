# PRD-012 — Input, screen, cursor and application

**Status:** IN PROGRESS
**Priority:** P1 — A game needs keys and a screen.
**Complexity:** 4 (MEDIUM)
**Owner:** João
**Depends on:** PRD-004
**Lane:** Sonnet 5.6 high. Follow the [lane rules](../../ROADMAP.md#lane-rules).
**Work list:** [every member, with its Unity parameters](../api/PRD-012.md)

## Context

ThreeBlood delivers key, pointer and wheel records with each frame. It sends no gamepad records.

## Solution

- `Input`: keys, mouse, axes with the default input settings of a new project (gravity, sensitivity, snap, dead zone), buttons, touches, joystick, text.
- `KeyCode` with all values. `Screen`, `Cursor`, `Display`, `Resolution`, `SystemInfo`, `Application` with its events.

**Files this lane owns:** `src/input/`, `test/input.mjs`, `test/input/`, `test/golden/input/`, `api/unity/checked/012.txt`

**Not in this PRD:** The Input System package.

## Acceptance Criteria

- [ ] AC-1 [local] Every member in the work list is checked against Unity with the Unity parameters, or has a written reason. — proof: `node tools/api-status.mjs --prd 012` — Evidence: open, 36 members wait, see "Open members" below. 35 members are skipped, each with a reason.
- [x] AC-2 [local] A recorded key and mouse script gives the Unity values of `GetKey`, `GetKeyDown`, `GetAxis` and `GetAxisRaw` for 300 frames. — proof: `node test/input.mjs` — Evidence: 330 key and mouse frames and 20 touch frames equal Unity.
- [x] AC-3 [local] Browser and Linux give the same input log for the same events. — proof: `node test/input.mjs` — Evidence: the browser and the Linux host wrote the same 106 lines.

## Decisions

- **Unity references.** The legacy `Input` class reads no injected events in a player, so `test/input/player/run` builds a Linux player, runs it on a virtual display and sends real X events to it. Touches use `Input.SimulateTouch`, which only the Editor has.
- **Records are the only source.** `Input` reads the frame records of ThreeBlood once for each frame, into columns that stay. A frame without listeners allocates nothing.
- **Kept as Unity does it:** one change for each finger and frame, both directions held keep the axis value, `GetButtonUp` is true when one of two held keys of a button goes up.
- **Not copied:** a release and a new press of a held key in one frame gives no `GetKeyDown` in the Unity player. The probe saw this only with XTest. The Editor also reports a mouse position of 2^30 when the last finger is canceled. The engine keeps the position of the finger.
- **`SystemInfo`** answers what the engine and ThreeBlood decide: formats, features and the WebGPU default limits, because both hosts ask for no other. `test/input.mjs` compares each answer with the Unity Editor, and `test/input/systeminfo.json` holds those that differ. A format that is true is created, and a refused one stops.
- **A setter with an effect** is not done while it only keeps its value: `Cursor.lockState`, `Cursor.visible`, `Application.targetFrameRate` and `Input.GetJoystickNames` stay open.
- **Desktop setters:** `Screen.orientation`, `Screen.sleepTimeout`, `Screen.brightness`, `Input.compensateSensors` and `Application.backButtonLeavesApp` ignore a write, as the Linux player does.
- **`Application.Quit`** takes effect at the end of the frame: `wantsToQuit`, then `quitting`. Linux ends the process with the exit code. A browser page stays and runs no more scripts.
- **Platform values** come from `tools/platform` (C calls in the copy of `std` of a build). A browser build has no imports, so paths and names are empty or `n/a` there.
- **`tools/lower`** lowered a property write only for `Time`, and no call on a static property. `Cursor.lockState = x`, `Input.compass.enabled = true`, `Input.location.Start()` and `Input.touches.Length` now build.
- **`Application.backgroundLoadingPriority`** starts as `BelowNormal`. The Unity player gave `BelowNormal` in some records and `Normal` in others, so the test compares only the write and read back.
- **`RefreshRate` 0/0** compares above every rate and equal to itself, as Unity does.
- **`Display.main.Activate()`** is not a call without effect: the Linux player resizes its window to the monitor. It waits for a host call.
- **Open members wait, they are not skipped.** `skip` is only for a member with no meaning here.

### Requests for ThreeBlood

Each line is a Unity call that the engine cannot do today, and what both hosts need for it.

| Unity | The hosts need |
|---|---|
| `Cursor.lockState = CursorLockMode.Locked;` | Lock or confine the pointer (`requestPointerLock`, `set_cursor_grab`) and send the movement (`movementX`, `movementY`, raw motion). |
| `Cursor.visible = false;` `Cursor.SetCursor(texture, hotspot, mode);` | Hide the cursor and set its picture. |
| `Screen.SetResolution(1280, 720, FullScreenMode.FullScreenWindow);` `Screen.fullScreen = true;` `Display.main.Activate();` (the Linux player resizes to the monitor) | Resize the window or canvas and enter full screen. |
| `Screen.currentResolution` `Screen.resolutions` `Display.main.systemWidth` `Screen.mainWindowPosition` | Report the monitor, its modes and the window position, and move the window. |
| `Application.focusChanged += f;` | Send a focus and a blur record. Unity also releases all keys then. |
| `Application.OpenURL("https://unity.com");` | Open an address. |
| `Input.GetJoystickNames()` `Input.GetAxis("Horizontal")` with a gamepad | Send gamepad records. |
| `Application.targetFrameRate = 30;` | Draw at the asked rate. |
| `SystemInfo.graphicsDeviceName` `graphicsMemorySize` `graphicsShaderLevel` | Send an adapter record: name, vendor, version, IDs, type, memory, shader level, subgroup size, tiled or not. |

`Display.colorBuffer` and `Display.depthBuffer` give the screen as a render target, and no test compares that yet. `Screen.SetMSAASamples` needs a multisampled screen target in the renderer.

### Open members

- **A host call:** `Application.OpenURL`, `Application.focusChanged`, `Application.targetFrameRate`, `Cursor.lockState`, `Cursor.visible`, `Cursor.SetCursor`, `Input.GetJoystickNames`, `Display.Activate`, `Display.systemWidth`, `Display.systemHeight`, `DisplayInfo.GetLayout`, `DisplayInfo.resolutions`, `Screen.GetDisplayLayout`, `Screen.MoveMainWindowTo`, `Screen.SetResolution`, `Screen.currentResolution`, `Screen.fullScreen`, `Screen.fullScreenMode`, `Screen.mainWindowDisplayInfo`, `Screen.mainWindowPosition`, `Screen.resolutions`.
- **The screen as a render target:** `Display.colorBuffer`, `Display.depthBuffer`, `Screen.SetMSAASamples`.
- **The adapter record:** `SystemInfo.computeSubGroupSize`, `graphicsDeviceID`, `graphicsDeviceName`, `graphicsDeviceType`, `graphicsDeviceVendor`, `graphicsDeviceVendorID`, `graphicsDeviceVersion`, `graphicsMemorySize`, `graphicsShaderLevel`, `hasHiddenSurfaceRemovalOnGPU`, `hasTiledGPU`.
- **A clock rate from the host:** `SystemInfo.processorFrequency`.

## Execution Phases

#### Phase 1: Input

**Status:** DONE
**Implementation:** Keys, axes, mouse, touch.

- [x] The script equals Unity — covers AC-2, AC-3.

#### Phase 2: Screen and application

**Status:** IN PROGRESS
**Implementation:** The rest of the work list.

- [ ] The work list is complete — covers AC-1.
