# Game project

This game is written in Blood with the Unity scripting API. Write only Blood: no C#, JavaScript, HTML or shader files.

## Which API to use

Take the first one that works:

1. **Unity API.** Use the names, arguments and callbacks of Unity 6000.7 from memory: `GameObject`, `Rigidbody`, `Physics.Raycast`, `Update`, `OnTriggerEnter`. No import is necessary.
2. **ThreeBlood**, the three.js API in Blood: `three.*` and `tsl.*`, in the same file. Use it for what Unity does not have here, for example bloom.
3. **Pure Blood**, when the two have nothing.

Before you go to the next step, or write your own system, run `@NAME@ api <words>`, for example `@NAME@ api raycast`. It shows each public name with its parameters.
Name your own code as a Unity developer does: `PlayerController`, `EnemySpawner`, `TakeDamage`.

`@NAME@ api` prints the paths of two guides. Read `language.md` before your first script: it shows each C# form in Blood. Read `threeblood.md` before you use `three.*`: the Z axis flips.

## A script

    pub struct Mover { component: Component, speed: f32 = 5.0 }

    fn Mover.Update(mut this: Mover) {
        transform.position += Vector3.up * this.speed * Time.deltaTime
    }

Add it with `gameObject.AddComponent<Mover>()`. `RuntimeInitializeOnLoadMethod` in `main.blood` makes the first scene.

## Files

- `scripts/`: one file for each script, with the same `namespace` line as `main.blood`.
- `assets/Resources/`: models (`.glb`), textures, sounds and fonts (`.ttf`) for `Resources.Load`.
- Keep `project.json`, `AGENTS.md` and `CLAUDE.md`. A build stops without them, and `@NAME@ init` writes a missing one again.

## Make a good game

- First make one small loop that is fun: a goal, a danger, a win, a loss and a key to start again. Then add content.
- Answer each action at once: a sound, particles, a short camera shake. `AudioClip.Create` makes sounds without files.
- Move the camera in `LateUpdate` and smooth it. Use `Time.deltaTime` in `Update`, and apply forces in `FixedUpdate`.
- Do not leave gray boxes: choose few colors, a directional light with soft shadows, and a sky or fog.
- Show the score and the keys with `TextMesh` and a font. The buttons and layouts of `UnityEngine.UI` do not exist.
- Put each number that you tune in a field with a default. Get components one time in `Start`, share materials and reuse bullets.

## Check your work

1. `@NAME@ build linux` after each change. An error shows the file, line and column.
2. `@NAME@ shot shot.png 5` plays 5 seconds without input and saves the picture. Open it, and fix what looks wrong before you say that it is done.
3. `@NAME@ run` opens the game in a window, `@NAME@ run web` serves it for a browser, and `@NAME@ build web` writes `build/web`.
