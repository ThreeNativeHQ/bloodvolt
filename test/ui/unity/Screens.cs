// Draws the boxes that Chromium computed for each collected screen with real UI Toolkit elements: the colors of translucent
// boxes, their borders and their corners (PRD-037, AC-7). test/ui/reference.mjs writes Data.cs beside this file: one line
// for each element with its parent, box, colors, borders, corners and clip. Shadows and gradients are not in UI Toolkit.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

public static class Screens {
    static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    public static IEnumerator Run(Oracle o) {
        foreach (var screen in Data.Screens) {
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.Create();
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.targetTexture = target;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = 1;
            var g = new GameObject(screen.Key);
            g.SetActive(false);
            var document = g.AddComponent<UIDocument>();
            document.panelSettings = panel;
            g.SetActive(true);
            // Not colorClearValue: a linear project does not convert it. Measured.
            var under = new VisualElement();
            under.style.position = Position.Absolute;
            under.style.width = 1280; under.style.height = 720;
            under.style.backgroundColor = (Color)new Color32(64, 96, 128, 255);
            document.rootVisualElement.Add(under);
            var made = new List<VisualElement>();
            foreach (var line in screen.Value.Trim().Split('\n')) {
                var f = line.Trim().Split(' ');
                var n = new float[14];
                for (int i = 0; i < 14; i++) n[i] = float.Parse(f[i], CultureInfo.InvariantCulture);
                var e = new VisualElement();
                var s = e.style;
                s.position = Position.Absolute;
                s.left = n[1]; s.top = n[2]; s.width = n[3]; s.height = n[4];
                s.borderLeftWidth = n[5]; s.borderTopWidth = n[6]; s.borderRightWidth = n[7]; s.borderBottomWidth = n[8];
                s.borderTopLeftRadius = n[9]; s.borderTopRightRadius = n[10]; s.borderBottomRightRadius = n[11]; s.borderBottomLeftRadius = n[12];
                s.overflow = n[13] > 0 ? Overflow.Hidden : Overflow.Visible;
                s.backgroundColor = C(f[14]);
                s.borderLeftColor = C(f[15]); s.borderTopColor = C(f[16]); s.borderRightColor = C(f[17]); s.borderBottomColor = C(f[18]);
                (n[0] < 0 ? document.rootVisualElement : made[(int)n[0]]).Add(e);
                made.Add(e);
            }
            for (int i = 0; i < 4; i++) yield return null;
            o.Grab(screen.Key + "-unity", target, 1280, 720);
            UnityEngine.Object.Destroy(g);
            yield return null;
        }
    }
}
