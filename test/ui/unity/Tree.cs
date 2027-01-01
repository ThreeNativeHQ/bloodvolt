// The same steps as test/ui/tree/main.blood: tree, queries, classes, styles in code and values (PRD-037, AC-4).
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public static class Tree {
    static VisualElement Box(string name, VisualElement parent) { var e = new VisualElement { name = name }; parent.Add(e); return e; }
    static string Names(VisualElement e) { return string.Join(",", e.Children().Select(c => c.name)); }
    public static IEnumerator Run(Oracle o) {
        var target = new RenderTexture(800, 600, 24);
        var panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.targetTexture = target;
        panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        var g = new GameObject("ui");
        g.SetActive(false);
        var document = g.AddComponent<UIDocument>();
        document.panelSettings = panel;
        g.SetActive(true);
        var page = Box("page", document.rootVisualElement);
        page.style.width = 800; page.style.height = 600; page.style.position = Position.Absolute;

        // ToString of a number with the formats of C#.
        int score = 1234567, debt = -1500;
        float kg = 2.45f, even = 3.0f, tie = 0.125f, low = -0.04f;
        o.Write("numbers", score.ToString("N0"), score.ToString(), kg.ToString("F1"), kg.ToString("0.00"), kg.ToString(), even.ToString(), tie.ToString("F2"), low.ToString("F1"), debt.ToString("N0"), score.ToString("D9"), even.ToString("F0"));

        // The tree.
        var a = Box("a", page); var b = Box("b", page); var c = Box("c", page);
        var deep = Box("deep", b); var twin = Box("twin", deep); var twin2 = Box("twin", c);
        o.Write("children", Names(page), page.childCount, page.IndexOf(c), page.IndexOf(deep));
        var d = new VisualElement { name = "d" };
        page.Insert(1, d);
        o.Write("insert", Names(page), d.parent.name, page[1].name, page.ElementAt(2).name);
        c.SendToBack(); o.Write("back", Names(page));
        c.BringToFront(); o.Write("front", Names(page));
        a.Add(d); o.Write("moved", Names(page), Names(a), page.Contains(d), b.Contains(d), page.Contains(page));
        a.Remove(d); o.Write("removed", a.childCount, d.parent == null);
        page.RemoveAt(0); o.Write("removeAt", Names(page), a.parent == null);
        page.Insert(0, a);
        d.RemoveFromHierarchy(); o.Write("removeFromHierarchy", d.parent == null);

        // Queries and classes.
        twin.AddToClassList("font-bold"); twin2.AddToClassList("font-bold"); twin2.AddToClassList("hidden");
        o.Write("q", page.Q("twin") == twin, page.Q<VisualElement>("deep").name, page.Q("none") == null, page.Q<Label>("twin") == null);
        o.Write("qClass", page.Q(null, "hidden") == twin2, page.Q(className: "font-bold") == twin, page.Q("twin", "hidden") == twin2, page.Q("page") == page);
        twin.AddToClassList("font-bold"); o.Write("classTwice", twin.GetClasses().Count());
        twin.ToggleInClassList("font-bold"); o.Write("toggleOff", twin.ClassListContains("font-bold"));
        twin.ToggleInClassList("font-bold"); o.Write("toggleOn", twin.ClassListContains("font-bold"));
        twin.EnableInClassList("font-bold", false); twin.EnableInClassList("flex", true); o.Write("enable", string.Join(",", twin.GetClasses()));
        twin.ClearClassList(); o.Write("clear", twin.GetClasses().Count());
        twin2.RemoveFromClassList("hidden"); o.Write("removeClass", string.Join(",", twin2.GetClasses()));
        b.SetEnabled(false); o.Write("enabled", b.enabledSelf, deep.enabledSelf, deep.enabledInHierarchy, c.enabledInHierarchy);

        // Styles in code.
        a.style.flexDirection = FlexDirection.Row; a.style.height = 120; a.style.paddingLeft = 10; a.style.paddingTop = 6;
        a.style.borderLeftWidth = 4; a.style.borderTopWidth = 2; a.style.justifyContent = Justify.SpaceBetween; a.style.alignItems = Align.Center;
        var x = Box("x", a); x.style.width = 50; x.style.height = 40;
        var y = Box("y", a); y.style.width = Length.Percent(25); y.style.height = Length.Percent(50); y.style.marginRight = 12;
        var z = Box("z", a); z.style.flexGrow = 1; z.style.maxWidth = 90; z.style.alignSelf = Align.Stretch; z.style.marginTop = 3;
        b.style.flexGrow = 1; b.style.flexDirection = FlexDirection.RowReverse; b.style.flexWrap = Wrap.Wrap;
        for (int i = 0; i < 5; i++) { var w = Box("w" + i, b); w.style.width = 210; w.style.height = 30; w.style.flexShrink = 0; }
        deep.style.position = Position.Absolute; deep.style.right = 20; deep.style.bottom = Length.Percent(10); deep.style.width = 60; deep.style.minHeight = 25;
        c.style.flexGrow = 2; c.style.flexBasis = 50; c.style.minHeight = 20;
        var auto = Box("auto", c); auto.style.width = new StyleLength(StyleKeyword.Auto); auto.style.height = 10; auto.style.marginLeft = new StyleLength(StyleKeyword.Auto); auto.style.maxWidth = 100;
        var gone = Box("gone", c); gone.style.display = DisplayStyle.None; gone.style.height = 44;
        var last = Box("last", c); last.style.height = 12; last.style.width = 30;
        for (int i = 0; i < 3; i++) yield return null;
        foreach (var e in new[] { page, a, x, y, z, b, deep, b[1], b[2], b[3], b[4], b[5], c, auto, last }) {
            var r = e.worldBound; var l = e.layout;
            o.Write("box " + e.name, r.x, r.y, r.width, r.height, l.x, l.y);
        }
        o.Write("resolved", a.resolvedStyle.paddingLeft, a.resolvedStyle.borderLeftWidth, y.resolvedStyle.width, y.resolvedStyle.marginRight, z.resolvedStyle.flexGrow, x.resolvedStyle.opacity);
        x.style.width = StyleKeyword.Null; z.style.maxWidth = StyleKeyword.None;
        for (int i = 0; i < 3; i++) yield return null;
        o.Write("unset", x.resolvedStyle.width, z.worldBound.x, z.worldBound.width);

        // Values.
        var heard = "";
        var slider = new Slider(0, 10) { value = 3 }; page.Add(slider);
        slider.RegisterValueChangedCallback(e => heard += e.previousValue + ">" + e.newValue + " ");
        slider.value = 7; slider.value = 7; slider.value = 99; slider.SetValueWithoutNotify(2);
        yield return null;
        o.Write("slider", heard, slider.value, slider.lowValue, slider.highValue);
        heard = "";
        var toggle = new Toggle("Sound"); page.Add(toggle);
        toggle.RegisterValueChangedCallback(e => heard += e.previousValue + ">" + e.newValue + " ");
        toggle.value = true; toggle.value = true; toggle.SetValueWithoutNotify(false); toggle.value = true;
        yield return null;
        o.Write("toggle", heard, toggle.value, toggle.label);
        var label = new Label("one"); label.text = "two"; o.Write("label", label.text, new Button().text);
    }
}
