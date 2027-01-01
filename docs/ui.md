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

- **Elements:** `VisualElement`, `Label`, `Button`, `Toggle`, `Slider`, `ScrollView`, `Image`. Each one is a flex column, as in UI Toolkit. Write `flex-row` for a row.
- **Classes:** the names, sizes and colors of Tailwind CSS 3.4, with values in brackets (`w-[340px]`) and opacity (`bg-black/50`). There is no `grid` or `dark:`.
- **Change a screen from a script:** `label.text`, `AddToClassList`, `RemoveFromClassList`, `EnableInClassList("hidden", true)`, or one value with `element.style`.
- **A list that changes each second:** change the text of its labels, and hide the ones that are free. An element that you remove keeps its memory.
- **A new screen:** when you assign `visualTreeAsset` again, or turn a `UIDocument` off and on, query the elements again. An element of the old screen reads as empty.
- **Colors with opacity** mix as in Unity. Over a bright game they are a little lighter than on a web page.
- **Input is not ready yet.** A `Button` has `clicked`, but no mouse or touch calls it. Use `Input.GetKeyDown` for a menu.
