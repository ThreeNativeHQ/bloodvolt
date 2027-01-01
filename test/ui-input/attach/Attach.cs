// When element.schedule runs (PRD-038, AC-1): on which elements, and what a UIDocument that is turned off and on does.
// tools/oracle/run test/ui-input/attach <out> writes values.json, kept as test/golden/ui/attached.json.
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public static class Attach {
    static readonly string[] names = { "root", "child", "detached, two levels", "display none", "in display none", "visibility hidden", "disabled" };

    public static IEnumerator Run(Oracle o) {
        var panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.targetTexture = new RenderTexture(400, 400, 24);
        var g = new GameObject("attach");
        g.SetActive(false);
        var document = g.AddComponent<UIDocument>();
        document.panelSettings = panel;
        g.SetActive(true);
        var root = document.rootVisualElement;
        var elements = new VisualElement[7];
        for (int i = 1; i < 7; i++) elements[i] = new VisualElement();
        elements[0] = root;
        root.Add(elements[1]);
        var outer = new VisualElement();
        outer.Add(elements[2]);
        elements[3].style.display = DisplayStyle.None;
        root.Add(elements[3]);
        elements[3].Add(elements[4]);
        elements[5].style.visibility = Visibility.Hidden;
        root.Add(elements[5]);
        elements[6].SetEnabled(false);
        root.Add(elements[6]);
        yield return null; yield return null;
        var ran = new int[7];
        for (int i = 0; i < 7; i++) { int n = i; elements[i].schedule.Execute(() => ran[n]++).Every(20); }
        var wait = Wait(); while (wait.MoveNext()) yield return null;
        for (int i = 0; i < 7; i++) { o.Write(names[i], ran[i] > 0); ran[i] = 0; }
        root.Add(outer);
        wait = Wait(); while (wait.MoveNext()) yield return null;
        o.Write("detached, then added", ran[2] > 0);
        document.enabled = false;
        yield return null;
        ran[0] = ran[1] = 0;
        wait = Wait(); while (wait.MoveNext()) yield return null;
        o.Write("document off: root", ran[0] > 0);
        o.Write("document off: child", ran[1] > 0);
        document.enabled = true;
        yield return null;
        ran[0] = ran[1] = 0;
        wait = Wait(); while (wait.MoveNext()) yield return null;
        o.Write("document on again: old root", ran[0] > 0);
        o.Write("document on again: old child", ran[1] > 0);
        o.Write("document on again: same root", ReferenceEquals(document.rootVisualElement, root));
    }
    static IEnumerator Wait() {
        var until = Time.realtimeSinceStartup + 0.3f;
        while (Time.realtimeSinceStartup < until) yield return null;
    }
}
