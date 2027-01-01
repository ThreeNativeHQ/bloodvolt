// The event order of UI Toolkit for a mouse, fingers, a wheel and the keyboard (PRD-038, AC-1 to AC-3).
// A log entry is <element>.<event><phase>: `+` on the way down to the target, `-` on the way up.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public static class Events {
    static readonly List<string> log = new List<string>();
    static VisualElement root, page;
    static Oracle o;

    static void Hear<T>(VisualElement e, string name) where T : EventBase<T>, new() {
        e.RegisterCallback<T>(ev => log.Add(e.name + "." + name + "+"), TrickleDown.TrickleDown);
        e.RegisterCallback<T>(ev => log.Add(e.name + "." + name + "-"));
    }
    static void HearAll(VisualElement e) {
        Hear<PointerEnterEvent>(e, "enter"); Hear<PointerLeaveEvent>(e, "leave");
        Hear<PointerDownEvent>(e, "down"); Hear<PointerUpEvent>(e, "up"); Hear<ClickEvent>(e, "click"); Hear<PointerCancelEvent>(e, "cancel");
        Hear<PointerCaptureEvent>(e, "capture"); Hear<PointerCaptureOutEvent>(e, "captureOut");
        Hear<FocusInEvent>(e, "focusIn"); Hear<FocusOutEvent>(e, "focusOut"); Hear<FocusEvent>(e, "focus"); Hear<BlurEvent>(e, "blur");
        Hear<NavigationSubmitEvent>(e, "submit"); Hear<NavigationMoveEvent>(e, "move"); Hear<NavigationCancelEvent>(e, "navCancel");
    }
    static T Put<T>(VisualElement parent, string name, float x, float y, float w, float h, T e) where T : VisualElement {
        e.name = name;
        e.style.position = Position.Absolute; e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        e.style.marginLeft = 0; e.style.marginTop = 0; e.style.marginRight = 0; e.style.marginBottom = 0;
        parent.Add(e);
        return e;
    }
    static Button Key(VisualElement parent, string name, float x, float y) {
        var b = Put(parent, name, x, y, 100, 40, new Button());
        b.clicked += () => log.Add(name + ".clicked");
        HearAll(b);
        return b;
    }
    static void Send(EventBase e) { using (e) root.panel.visualTree.SendEvent(e); }
    static void Mouse(EventType type, float x, float y, int button = 0) {
        var e = new Event { type = type, mousePosition = new Vector2(x, y), button = button, clickCount = type == EventType.MouseDown || type == EventType.MouseUp ? 1 : 0 };
        if (type == EventType.MouseDown) Send(PointerDownEvent.GetPooled(e));
        else if (type == EventType.MouseUp) Send(PointerUpEvent.GetPooled(e));
        else Send(PointerMoveEvent.GetPooled(e));
    }
    static void Finger(int id, TouchPhase phase, float x, float y) {
        var t = new Touch { fingerId = id, phase = phase, position = new Vector2(x, y), rawPosition = new Vector2(x, y), tapCount = 1 };
        if (phase == TouchPhase.Began) Send(PointerDownEvent.GetPooled(t, EventModifiers.None));
        else if (phase == TouchPhase.Ended) Send(PointerUpEvent.GetPooled(t, EventModifiers.None));
        else if (phase == TouchPhase.Canceled) Send(PointerCancelEvent.GetPooled(t, EventModifiers.None));
        else Send(PointerMoveEvent.GetPooled(t, EventModifiers.None));
    }
    static string Focused() { var f = root.focusController.focusedElement as VisualElement; return f == null ? "none" : f.name; }
    static void Step(string name) { o.Write(name, string.Join(" ", log)); log.Clear(); }

    public static IEnumerator Run(Oracle oracle) {
        o = oracle;
        var panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.targetTexture = new RenderTexture(400, 400, 24);
        panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        var g = new GameObject("ui");
        g.SetActive(false);
        var document = g.AddComponent<UIDocument>();
        document.panelSettings = panel;
        g.SetActive(true);
        root = document.rootVisualElement;
        page = Put(root, "page", 0, 0, 400, 400, new VisualElement());
        HearAll(page);
        var a = Key(page, "a", 20, 20); var b = Key(page, "b", 20, 80); var c = Key(page, "c", 20, 140);
        c.SetEnabled(false);
        var inner = Put(a, "inner", 10, 10, 20, 20, new VisualElement());
        yield return null; yield return null;

        // The mouse.
        Mouse(EventType.MouseMove, 300, 300); Step("mouse enters the page");
        Mouse(EventType.MouseMove, 90, 40); Step("mouse enters a");
        Mouse(EventType.MouseMove, 35, 35); Step("mouse enters the child of a");
        Mouse(EventType.MouseDown, 90, 40); Step("press a");
        Mouse(EventType.MouseUp, 90, 40); Step("release on a"); o.Write("focus after a click", Focused());
        Mouse(EventType.MouseDown, 90, 40); Mouse(EventType.MouseMove, 300, 300); Step("press a, then leave it");
        Mouse(EventType.MouseUp, 300, 300); Step("release outside");
        Mouse(EventType.MouseMove, 90, 100); Mouse(EventType.MouseDown, 90, 100); Mouse(EventType.MouseMove, 300, 300); Mouse(EventType.MouseMove, 90, 100); log.Clear();
        Mouse(EventType.MouseUp, 90, 100); Step("leave b, come back and release"); o.Write("focus after b", Focused());
        Mouse(EventType.MouseMove, 90, 160); Step("mouse enters disabled c");
        Mouse(EventType.MouseDown, 90, 160); Step("press disabled c"); Mouse(EventType.MouseUp, 90, 160); Step("release disabled c"); o.Write("focus after c", Focused());
        Mouse(EventType.MouseMove, 90, 40); log.Clear(); Mouse(EventType.MouseDown, 90, 40, 1); Mouse(EventType.MouseUp, 90, 40, 1); Step("right button on a");
        Mouse(EventType.MouseMove, 300, 300); log.Clear(); Mouse(EventType.MouseDown, 300, 300); Step("press the page"); Mouse(EventType.MouseUp, 300, 300); Step("release the page"); o.Write("focus after the page", Focused());
        b.pickingMode = PickingMode.Ignore; Mouse(EventType.MouseMove, 90, 100); Step("b ignores picking"); b.pickingMode = PickingMode.Position;
        Mouse(EventType.MouseMove, 90, 40); log.Clear(); a.style.display = DisplayStyle.None; yield return null; yield return null; Step("a disappears under the mouse");
        a.style.display = DisplayStyle.Flex; yield return null; yield return null; Mouse(EventType.MouseMove, 300, 300); log.Clear();

        // A listener on the way down that stops, and one that hears a whole panel.
        a.RegisterCallback<PointerDownEvent>(StopIt, TrickleDown.TrickleDown);
        Mouse(EventType.MouseMove, 90, 40); log.Clear(); Mouse(EventType.MouseDown, 90, 40); Mouse(EventType.MouseUp, 90, 40); Step("a stops the press on the way down");
        a.UnregisterCallback<PointerDownEvent>(StopIt, TrickleDown.TrickleDown);
        EventCallback<PointerDownEvent> say = e => o.Write("values of a press", ((VisualElement)e.target).name, ((VisualElement)e.currentTarget).name, e.position, e.localPosition, e.button, e.pointerId, e.pointerType, e.isPrimary, e.pressedButtons, e.clickCount);
        page.RegisterCallback(say, TrickleDown.TrickleDown); Mouse(EventType.MouseDown, 35, 35); Mouse(EventType.MouseUp, 35, 35); page.UnregisterCallback(say, TrickleDown.TrickleDown); log.Clear();
        Mouse(EventType.MouseMove, 300, 300); log.Clear();

        // Fingers.
        say = e => o.Write("values of a tap", ((VisualElement)e.target).name, e.position, e.pointerId, e.pointerType, e.isPrimary, e.button, e.pressedButtons);
        page.RegisterCallback(say, TrickleDown.TrickleDown); Finger(0, TouchPhase.Began, 90, 40); page.UnregisterCallback(say, TrickleDown.TrickleDown);
        Step("finger down"); Finger(0, TouchPhase.Ended, 90, 40); Step("finger up");
        Finger(0, TouchPhase.Began, 90, 40); Finger(0, TouchPhase.Moved, 300, 300); log.Clear(); Finger(0, TouchPhase.Ended, 300, 300); Step("finger leaves a and goes up");
        Finger(0, TouchPhase.Began, 90, 40); log.Clear(); Finger(0, TouchPhase.Canceled, 90, 40); Step("the system cancels the finger");
        Finger(0, TouchPhase.Began, 90, 40); Step("first finger on a"); Finger(1, TouchPhase.Began, 90, 100); Step("second finger on b");
        Finger(0, TouchPhase.Ended, 90, 40); Step("first finger up"); Finger(1, TouchPhase.Ended, 90, 100); Step("second finger up");

        // A scroll view of 100 points with a content of 1000. The project has no theme, so the viewport gets its styles here.
        foreach (var behavior in new[] { ScrollView.TouchScrollBehavior.Clamped, ScrollView.TouchScrollBehavior.Elastic }) {
            var scroll = Put(page, "scroll", 200, 20, 150, 100, new ScrollView(ScrollViewMode.Vertical) { touchScrollBehavior = behavior });
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden; scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.style.overflow = Overflow.Hidden;
            var view = scroll.contentViewport.parent; if (view != scroll) { view.style.height = 100; view.style.flexShrink = 0; }
            scroll.contentViewport.style.height = 100; scroll.contentViewport.style.flexShrink = 0; scroll.contentViewport.style.overflow = Overflow.Hidden;
            scroll.contentContainer.style.flexShrink = 0;
            var tall = new VisualElement(); tall.style.height = 1000; tall.style.flexShrink = 0; scroll.Add(tall);
            var d = Key(tall, "d", 10, 10); var end = Key(tall, "end", 10, 900);
            var n = behavior + " ";
            for (int i = 0; i < 3; i++) yield return null;
            o.Write(n + "sizes", scroll.layout.height, scroll.contentViewport.layout.height, scroll.contentContainer.layout.height, scroll.mouseWheelScrollSize, scroll.scrollDecelerationRate, scroll.elasticity);
            foreach (var delta in new[] { 1f, 3f, -1f, -100f, 1000f }) { Send(WheelEvent.GetPooled(new Event { type = EventType.ScrollWheel, mousePosition = new Vector2(250, 60), delta = new Vector2(0, delta) })); o.Write(n + "wheel " + delta, scroll.scrollOffset.y); }
            scroll.scrollOffset = Vector2.zero;
            for (int i = 0; i < 3; i++) yield return null;
            log.Clear(); Finger(0, TouchPhase.Began, 250, 50); Finger(0, TouchPhase.Ended, 250, 50); Step(n + "tap d"); o.Write(n + "offset after the tap", scroll.scrollOffset.y);
            Finger(0, TouchPhase.Began, 250, 50);
            for (float y = 49; y >= 30; y -= 1) { yield return null; Finger(0, TouchPhase.Moved, 250, y); o.Write(n + "finger at " + y, scroll.scrollOffset.y); if (y == 49) Step(n + "drag, first point"); }
            Step(n + "drag d"); Finger(0, TouchPhase.Ended, 250, 30); Step(n + "the drag ends");
            for (int i = 0; i < 120; i++) { if (i % 10 == 0) o.Write(n + "glide " + i, scroll.scrollOffset.y); yield return null; }
            scroll.scrollOffset = Vector2.zero; for (int i = 0; i < 3; i++) yield return null;
            Finger(0, TouchPhase.Began, 250, 50); for (float y = 60; y <= 100; y += 10) { yield return null; Finger(0, TouchPhase.Moved, 250, y); o.Write(n + "pull down to " + y, scroll.scrollOffset.y); }
            Finger(0, TouchPhase.Ended, 250, 100); for (int i = 0; i < 60; i++) { if (i % 10 == 0) o.Write(n + "back " + i, scroll.scrollOffset.y); yield return null; }
            scroll.scrollOffset = Vector2.zero; yield return null;
            log.Clear(); Mouse(EventType.MouseMove, 250, 90); Mouse(EventType.MouseDown, 250, 90); for (float y = 80; y >= 30; y -= 10) { Mouse(EventType.MouseMove, 250, y); yield return null; } o.Write(n + "a mouse drag", scroll.scrollOffset.y); Mouse(EventType.MouseUp, 250, 30);
            scroll.ScrollTo(end); yield return null; yield return null; o.Write(n + "scrollTo", scroll.scrollOffset.y);
            end.Focus(); scroll.scrollOffset = Vector2.zero; yield return null; d.Focus(); Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down)); yield return null; yield return null; o.Write(n + "focus moves to the end", Focused(), scroll.scrollOffset.y);
            scroll.RemoveFromHierarchy(); yield return null; log.Clear();
        }

        // The focus goes down a list that is longer than its view.
        {
            var scroll = Put(page, "list", 200, 20, 150, 100, new ScrollView(ScrollViewMode.Vertical));
            o.Write("default touch behavior", scroll.touchScrollBehavior);
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden; scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            var view = scroll.contentViewport.parent; if (view != scroll) { view.style.height = 100; view.style.flexShrink = 0; }
            scroll.contentViewport.style.height = 100; scroll.contentViewport.style.flexShrink = 0; scroll.contentViewport.style.overflow = Overflow.Hidden;
            scroll.contentContainer.style.flexShrink = 0;
            for (int i = 0; i < 8; i++) { var e = new Button { name = "row" + i }; e.style.height = 30; e.style.flexShrink = 0; e.style.marginTop = 0; e.style.marginBottom = 0; scroll.Add(e); }
            for (int i = 0; i < 3; i++) yield return null;
            var order = new List<string>(); page.Q("row0").Focus();
            for (int i = 0; i < 9; i++) { Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down)); yield return null; yield return null; order.Add(Focused() + ":" + scroll.scrollOffset.y); }
            o.Write("down a list", order.ToArray()); order.Clear(); scroll.scrollOffset = Vector2.zero; yield return null; page.Q("row0").Focus();
            for (int i = 0; i < 9; i++) { Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Next)); yield return null; yield return null; order.Add(Focused() + ":" + scroll.scrollOffset.y); }
            o.Write("tab through a list", order.ToArray());
            scroll.RemoveFromHierarchy(); yield return null; log.Clear();
        }

        // Values change by a press.
        var toggle = Put(page, "toggle", 200, 20, 100, 30, new Toggle()); HearAll(toggle);
        toggle.RegisterValueChangedCallback(e => log.Add("toggle=" + e.newValue));
        yield return null; yield return null;
        Mouse(EventType.MouseMove, 250, 35); log.Clear(); Mouse(EventType.MouseDown, 250, 35); Step("press the toggle"); Mouse(EventType.MouseUp, 250, 35); Step("release the toggle");
        Send(NavigationSubmitEvent.GetPooled()); Step("submit the toggle");
        toggle.RemoveFromHierarchy();
        var slider = Put(page, "slider", 200, 20, 100, 30, new Slider(0, 10) { value = 5 }); HearAll(slider);
        slider.RegisterValueChangedCallback(e => log.Add("slider=" + e.newValue));
        yield return null; yield return null;
        slider.Focus(); log.Clear();
        foreach (var way in new[] { NavigationMoveEvent.Direction.Right, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Down }) { Send(NavigationMoveEvent.GetPooled(way)); Step("slider " + way); o.Write("focus after slider " + way, Focused()); slider.Focus(); log.Clear(); }
        slider.RemoveFromHierarchy();

        // The focus: a grid of buttons, one without focus, one disabled, one with a tab index, and one in a box.
        page.Clear(); yield return null;
        root.focusController.focusedElement?.Blur();
        log.Clear();
        Key(page, "g1", 20, 20); Key(page, "g2", 140, 20); Key(page, "g3", 260, 20);
        Key(page, "h1", 20, 80).SetEnabled(false); Key(page, "h2", 140, 80).focusable = false; Key(page, "h3", 260, 80);
        var box = Put(page, "box", 0, 140, 400, 60, new VisualElement());
        Key(box, "i1", 20, 0); Key(box, "i2", 150, 0); Key(page, "j1", 20, 200).tabIndex = -1; Key(page, "k1", 80, 260).tabIndex = 1;
        yield return null; yield return null;
        foreach (var way in new[] { NavigationMoveEvent.Direction.Next, NavigationMoveEvent.Direction.Previous, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Right }) {
            root.focusController.focusedElement?.Blur();
            var order = new List<string>();
            for (int i = 0; i < 9; i++) { Send(NavigationMoveEvent.GetPooled(way)); order.Add(Focused()); }
            o.Write("focus " + way, order.ToArray());
        }
        foreach (var from in new[] { "g1", "g2", "g3", "h3", "i1", "i2", "j1", "k1" }) {
            var order = new List<string>();
            foreach (var way in new[] { NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Right, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Next, NavigationMoveEvent.Direction.Previous }) {
                page.Q(from).Focus(); Send(NavigationMoveEvent.GetPooled(way)); order.Add(Focused());
            }
            o.Write("from " + from + ": left up right down next previous", order.ToArray());
        }
        page.Q("g1").Focus(); log.Clear(); Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right)); Step("g1 to g2");
        Send(NavigationSubmitEvent.GetPooled()); Step("submit g2");
        yield return new WaitForSeconds(0.3f); Step("after submit g2");
        Send(NavigationCancelEvent.GetPooled()); Step("cancel on g2");
        page.Q("g2").SetEnabled(false); yield return null; Step("g2 is disabled"); o.Write("focus after g2 is disabled", Focused());
        page.Q("g3").Focus(); log.Clear(); page.Q("g3").RemoveFromHierarchy(); yield return null; Step("g3 is removed"); o.Write("focus after g3 is removed", Focused());
        o.Write("defaults", new Button().focusable, new Label().focusable, new VisualElement().focusable, new Toggle().focusable, new Slider().focusable, new ScrollView().focusable, new Button().tabIndex);
        UnityEngine.Object.Destroy(g);
    }
    static void StopIt(PointerDownEvent e) { e.StopPropagation(); }
}
