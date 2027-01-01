// The size of a panel in points for each scale mode of PanelSettings (PRD-038, AC-7). The screen is a texture.
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public static class Panel {
    public static IEnumerator Run(Oracle o) {
        foreach (var size in new[] { new Vector2Int(800, 600), new Vector2Int(1920, 1080), new Vector2Int(1170, 2532) }) {
            var target = new RenderTexture(size.x, size.y, 24);
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            if (size.x == 800) o.Write("defaults", (int)settings.scaleMode, settings.scale, settings.referenceDpi, settings.fallbackDpi, settings.referenceResolution.x, settings.referenceResolution.y, (int)settings.screenMatchMode, settings.match, settings.sortingOrder);
            settings.targetTexture = target;
            var document = new GameObject("panel").AddComponent<UIDocument>();
            document.panelSettings = settings;
            string n = size.x + "x" + size.y + " ";
            IEnumerator Size(string name) {
                for (int i = 0; i < 3; i++) yield return null;
                var tree = document.rootVisualElement.panel.visualTree;
                o.Write(n + name, tree.resolvedStyle.width, tree.resolvedStyle.height);
            }
            settings.scaleMode = PanelScaleMode.ConstantPixelSize; yield return Size("pixels");
            settings.scale = 2; yield return Size("pixels, scale 2"); settings.scale = 1;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize; settings.referenceResolution = new Vector2Int(1200, 800);
            foreach (var match in new[] { 0f, 0.25f, 0.5f, 1f }) { settings.match = match; yield return Size("match " + match); }
            settings.screenMatchMode = PanelScreenMatchMode.Shrink; yield return Size("shrink");
            settings.screenMatchMode = PanelScreenMatchMode.Expand; yield return Size("expand");
            settings.scale = 2; yield return Size("expand, scale 2");
            Object.Destroy(document.gameObject);
            yield return null;
        }
        yield return Calls(o);
    }
    // element.schedule: how often each function ran after a second. The times are real times, so a count can be one off.
    static IEnumerator Calls(Oracle o) {
        var settings = ScriptableObject.CreateInstance<PanelSettings>();
        settings.targetTexture = new RenderTexture(400, 400, 24);
        settings.scaleMode = PanelScaleMode.ConstantPixelSize;
        var document = new GameObject("calls").AddComponent<UIDocument>();
        document.panelSettings = settings;
        var root = document.rootVisualElement;
        var e = new VisualElement(); e.style.position = Position.Absolute; e.style.left = 50; e.style.top = 60; e.style.width = 100; e.style.height = 40; root.Add(e);
        for (int i = 0; i < 3; i++) yield return null;
        o.Write("contains", e.ContainsPoint(new Vector2(0, 0)), e.ContainsPoint(new Vector2(99.5f, 39.5f)), e.ContainsPoint(new Vector2(100, 20)), e.ContainsPoint(new Vector2(50, 40)), e.ContainsPoint(new Vector2(-0.5f, 20)), e.ContainsPoint(new Vector2(60, 70)));
        var n = new int[8];
        e.schedule.Execute(() => n[0]++);
        o.Write("in the call", n[0]);
        e.schedule.Execute(() => n[1]++).Every(200);
        e.schedule.Execute(() => n[2]++).StartingIn(500);
        e.schedule.Execute(() => n[3]++).Every(100).ForDuration(450);
        var paused = e.schedule.Execute(() => n[4]++); paused.Pause();
        var away = new VisualElement(); away.schedule.Execute(() => n[5]++);
        var again = e.schedule.Execute(() => n[6]++);
        e.schedule.Execute(() => n[7]++).StartingIn(300).Every(200);
        float end = Time.realtimeSinceStartup + 1.05f;
        yield return null; yield return null;
        o.Write("after two frames", n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7]);
        o.Write("active", paused.isActive, again.isActive);
        while (Time.realtimeSinceStartup < end) yield return null;
        o.Write("after a second", n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7]);
        paused.Resume(); again.ExecuteLater(0); root.Add(away);
        for (int i = 0; i < 3; i++) yield return null;
        o.Write("later", n[4], n[5], n[6]);
    }
}
