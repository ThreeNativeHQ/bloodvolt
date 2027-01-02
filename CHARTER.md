# Charter

These principles are non-negotiable. If a proposal conflicts with them, revise the proposal. A change of a principle needs João's explicit approval.

## 1. Keep the Unity scripting API in Blood

A developer who knows Unity writes the same game in Blood. Preserve public names, argument order, defaults, return values, object identity, callback order, destroyed-object behavior and units: left-handed axes, Y up, meters, degrees. The reference is Unity 6000.7 with the built-in render pipeline and the Linear color space.

For example, after `transform.position += Vector3.up`, a child follows in the same frame, `Rigidbody` and `Collider` see the new place where Unity shows it to them, and the next picture shows it.

One exception: UI elements take Tailwind class names, which are not Unity names. The elements, their code and their events stay Unity (João, 2026-12-31).

Use Blood syntax only where the language forces it. Prove such a limit with a minimal compiler example and document the closest spelling. Claim compatibility only for behavior that a test compared with Unity.

## 2. Choose the fastest implementation that keeps the behavior

Internals are free: data layout, algorithms, scheduling and GPU work. Keep the data of components in packed columns, not in one heap object for each component. Check equal results first, then compare the same scene with a Unity release player on the same machine: frame time, p95, memory, allocations and load time. Include the cost of the host. Tie each speed claim to a reproducible run.

## 3. Developers write pure Blood

Game code, scene logic and callbacks live in Blood. A user builds and runs without JavaScript, C#, HTML or shader code for the built-in materials.

## 4. Build on ThreeBlood

ThreeBlood draws, loads files and talks to the hosts. This engine adds the Unity object model, lifecycle, physics and behavior on top. Do not write a second renderer. The game and both engines compile into one Wasm module or one native library, with one host call for each frame.

**ThreeBlood is always available to the game.** A game that uses the Unity API can call every part of ThreeBlood at any time, in the same file and without setup, and can reach the ThreeBlood object behind a Unity object. So a person or an AI can cover a hole in the Unity API at once, and does not wait for this engine. Do not hide or block that way. A hole that games fill often is work for this engine.

## 5. Clean room

Work only from public documentation, the list of public names, and measured output of the Unity Editor. Unity source code, decompiled code and Unity shader source stay out of this project.

## 6. Portable

V1 runs in the browser on WebGPU and on Linux. Platform services stay behind the ThreeBlood hosts.
