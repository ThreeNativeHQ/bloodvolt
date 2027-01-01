# The UI: a menu, a HUD, a dialog

Write the screen in a `.uxml` file with the elements of UI Toolkit, and style it with Tailwind classes. No editor, no `.uss` file and no `PanelSettings` are necessary.

## A HUD

`assets/Resources/hud.uxml`:

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements">
    <ui:VisualElement class="absolute inset-0 p-6 justify-between">
        <ui:VisualElement class="self-start rounded-lg bg-black/50 px-4 py-2">
            <ui:Label text="SCORE" class="text-xs tracking-widest text-slate-300" />
            <ui:Label name="score" text="0" class="text-3xl font-bold text-white" />
        </ui:VisualElement>
        <ui:VisualElement class="h-3 w-64 overflow-hidden rounded-full bg-slate-800">
            <ui:VisualElement name="health" class="h-full w-full bg-emerald-500" />
        </ui:VisualElement>
    </ui:VisualElement>
</ui:UXML>
```

`scripts/Hud.blood`:

```blood
pub struct Hud { component: Component, score: i32 = 0, health: f32 = 1.0 }

fn Hud.Start(mut this: Hud) {
    let document = gameObject.AddComponent<UIDocument>()
    document.visualTreeAsset = Resources.Load<VisualTreeAsset>("hud")
}
fn Hud.Show(mut this: Hud) {
    let root = GetComponent<UIDocument>().rootVisualElement
    root.Q<Label>("score").text = "${this.score}"
    root.Q<VisualElement>("health").style.width = Length.Percent(this.health * 100.0)
}
```

## Rules

- **Elements:** `VisualElement`, `Label`, `Button`, `Toggle`, `Slider`, `SliderInt`, `ScrollView`, `Image`, `ProgressBar`. Each one is a flex column, as in UI Toolkit. Write `flex-row` for a row.
- **Classes:** the names, sizes and colors of Tailwind CSS 3.4, with values in brackets (`w-[340px]`) and opacity (`bg-black/50`). A `grid` has equal columns: `grid-cols-3`, `col-span-2`, `place-items-center`.
- **Looks:** gradients, shadows (also colored, inner and `shadow-[0_6px_0_#92400e]`), `ring-offset-4`, `italic`, `underline`, `line-through`, gradient text (`bg-clip-text text-transparent`), `line-clamp-2`, `brightness-75`, `contrast-125`, `grayscale`, `saturate-50`, `transition` and `animate-pulse`, `animate-bounce`, `animate-ping`.
- **Not there:** an unknown class stops the build and names a class that is near. There is no rotation, skew, blur, `dark:`, `peer-*`, `order-*` or `grid-rows-*`. There is one font. On a picture, only a `brightness` below 100 has an effect.
- **Change a screen from a script:** `label.text`, `AddToClassList`, `RemoveFromClassList`, `EnableInClassList("hidden", true)`, or one value with `element.style`.
- **A list that changes each second:** change the text of its labels, and hide the ones that are free. An element that you remove keeps its memory.
- **A new screen:** when you assign `visualTreeAsset` again, or turn a `UIDocument` off and on, query the elements again. An element of the old screen reads as empty.
- **Colors with opacity** mix as in Unity. Over a bright game they are a little lighter than on a web page.

## Buttons, touch, keys and gamepad

```blood
fn Menu.Start(mut this: Menu) {
    let root = GetComponent<UIDocument>().rootVisualElement
    root.Q<Button>("play").clicked += this.Play
    root.Q<Button>("play").Focus()
    root.Q<Slider>("volume").RegisterValueChangedCallback({ e => this.volume = e.newValue })
    root.Q<Button>("fire").RegisterCallback<PointerDownEvent>(this.OnFire)
    root.Q<Button>("fire").RegisterCallback<PointerUpEvent>(this.OnFireEnd)
}
fn Menu.OnFire(mut this: Menu, e: PointerDownEvent) { this.firing = true }
fn Menu.OnFireEnd(mut this: Menu, e: PointerUpEvent) { this.firing = false }
```

- **The events and their order** are those of Unity: `PointerDownEvent`, `PointerUpEvent`, `PointerMoveEvent`, `PointerEnterEvent`, `PointerLeaveEvent`, `ClickEvent`, `WheelEvent`, `FocusInEvent`, `KeyDownEvent`, `NavigationSubmitEvent` and the others, with `StopPropagation` and `TrickleDown`.
- **States:** `hover:`, `active:`, `focus:`, `disabled:`, `enabled:`, `checked:`, `first:`, `last:`, `odd:`, `even:`, and `group-hover:` with its relatives. A finger does not hover. For the screen: `sm:` to `2xl:`, `max-sm:`, `landscape:` and `portrait:`.
- **A menu for keys and a gamepad:** call `Focus()` on the first button, and give each button a `focus:` class. The arrows, W, A, S, D, the stick, the direction pad and Tab move the focus. Enter, Space and the south button press it.
- **A HUD button** of a game that uses the keys: write `focusable="false"`, so that Space does not press it after a click.
- **A `ScrollView`** scrolls down with a finger and with the wheel. A horizontal one is not there yet, and `mode="Horizontal"` stops the build.
- **A list of rows:** `row.RegisterCallback<ClickEvent, i32>(this.OnRow, i)` calls `OnRow(e, i)`. A function in a list cannot use `i` itself.
- **Later or again:** `element.schedule.Execute({ => this.Blink() }).StartingIn(500).Every(200)`. The times are in milliseconds.
- `UnregisterCallback` takes the method of a script, for example `this.OnFire`.

## Size

Without `PanelSettings`, one point is one point of the system: 16 points of text are as large as in other apps of that phone or desktop. For a screen that grows with the window, set a reference size, as in Unity:

```blood
let panel = ScriptableObject.CreateInstance<PanelSettings>()
panel.scaleMode = PanelScaleMode.ScaleWithScreenSize
panel.referenceResolution = Vector2Int.new(1920, 1080)
panel.r#match = 0.5
document.panelSettings = panel
```

`match` is a word of Blood, so write `r#match`. Put `p-safe` on the outer element, and a phone keeps the content off its notch.

## Differences from Unity

- All documents have the scale of the first `PanelSettings` in the scene.

- A `Button`, `Toggle` or `Slider` also hears its own `PointerDownEvent` without `TrickleDown.TrickleDown`. In Unity it does not.
- In a list that is longer than its view, each press of a key goes one row on, and the view follows.
- Without a focus, only the arrows, Tab and a gamepad start one. W, A, S, D and Space stay with the game.
