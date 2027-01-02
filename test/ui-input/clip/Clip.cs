// A button that a parent clips: pressed on its visible part, released outside that parent but inside its own rectangle
// (PRD-038, AC-1). tools/oracle/run test/ui-input/clip <out> writes values.json, kept as test/golden/ui/clipped.json.
// The first two lines of it are the boxes, which show that the parents do cut the button.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public static class Clip {
    public static IEnumerator Run(Oracle o) {
        var panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.targetTexture = new RenderTexture(400, 400, 24);
        panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        var g = new GameObject("clip");
        g.SetActive(false);
        var document = g.AddComponent<UIDocument>();
        document.panelSettings = panel;
        g.SetActive(true);
        var root = document.rootVisualElement;
        var log = new List<string>();
        var scroll = new ScrollView();
        // The default theme hides what is outside the viewport. This panel has no theme, so the case says it.
        scroll.contentViewport.style.overflow = Overflow.Hidden;
        var box = new VisualElement();
        box.style.overflow = Overflow.Hidden;
        var views = new VisualElement[] { scroll, box };
        var names = new[] { "scroll", "hidden" };
        for (int i = 0; i < 2; i++) {
            // 60 points tall. The button goes from 40 to 80 inside it, so its lower half is cut off.
            views[i].style.position = Position.Absolute;
            views[i].style.left = 20 + 200 * i; views[i].style.top = 50; views[i].style.width = 150; views[i].style.height = 60;
            var tall = new VisualElement();
            tall.style.height = 200; tall.style.flexShrink = 0;
            var button = new Button();
            button.style.position = Position.Absolute;
            button.style.left = 10; button.style.top = 40; button.style.width = 100; button.style.height = 40;
            button.style.marginLeft = 0; button.style.marginTop = 0; button.style.marginRight = 0; button.style.marginBottom = 0;
            button.clicked += () => log.Add("clicked");
            button.RegisterCallback<ClickEvent>(e => log.Add("ClickEvent"));
            tall.Add(button);
            views[i].Add(tall);
            root.Add(views[i]);
        }
        yield return null; yield return null;
        o.Write("scroll view", scroll.worldBound.ToString(), scroll.contentViewport.worldBound.ToString(), scroll.contentContainer.worldBound.ToString(), scroll.Q<Button>().worldBound.ToString());
        o.Write("hidden box", box.worldBound.ToString(), box.Q<Button>().worldBound.ToString());
        for (int i = 0; i < 2; i++) {
            float x = 60 + 200 * i;
            foreach (var release in new[] { 108f, 120f }) {
                Send(root, EventType.MouseDown, x, 100);
                Send(root, EventType.MouseUp, x, release);
                o.Write(names[i] + " release at " + release, string.Join(" ", log));
                log.Clear();
                yield return null;
            }
            // The control of the case: the cut part of the button takes no press.
            Send(root, EventType.MouseDown, x, 120);
            Send(root, EventType.MouseUp, x, 120);
            o.Write(names[i] + " press on the cut part", string.Join(" ", log));
            log.Clear();
            yield return null;
        }
    }
    static void Send(VisualElement root, EventType type, float x, float y) {
        var e = new Event { type = type, mousePosition = new Vector2(x, y), clickCount = 1 };
        using (EventBase sent = type == EventType.MouseDown ? (EventBase)PointerDownEvent.GetPooled(e) : PointerUpEvent.GetPooled(e)) root.panel.visualTree.SendEvent(sent);
    }
}
