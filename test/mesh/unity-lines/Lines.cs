// What Unity 6000.7 bakes for the lines and trails of test/mesh/app/lines.blood. The two files make the same calls.
using System.Collections;
using UnityEngine;

public static class Lines {
    static LineRenderer Line(params Vector3[] p) {
        var l = new GameObject("l").AddComponent<LineRenderer>(); l.positionCount = p.Length; l.SetPositions(p); return l;
    }
    static Vector3 V(float x, float y, float z = 0) => new Vector3(x, y, z);
    static void Bake(Oracle o, string name, LineRenderer l, bool useTransform = false) {
        var m = new Mesh(); l.BakeMesh(m, useTransform);
        o.Write(name, m.vertices, m.uv, m.colors, m.triangles, m.bounds);
    }
    static void Lit(Oracle o, string name, LineRenderer l) {
        var m = new Mesh(); l.BakeMesh(m, false);
        o.Write(name, m.vertices, m.normals, m.tangents, m.triangles);
    }
    static void Trail(Oracle o, string name, TrailRenderer t) {
        var m = new Mesh(); t.BakeMesh(m, false);
        var p = new Vector3[32]; var n = t.GetPositions(p); var q = new Vector3[n]; System.Array.Copy(p, q, n);
        o.Write(name, m.vertices, m.uv, m.colors, m.triangles, q, t.positionCount);
    }
    static Gradient Three() {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.blue, 0), new GradientColorKey(Color.red, 0.4f), new GradientColorKey(Color.green, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.2f, 1) });
        return g;
    }

    public static IEnumerator Run(Oracle o) {
        var cam = new GameObject("cam").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.transform.position = V(1, 1, -10);

        var d = new GameObject("d").AddComponent<LineRenderer>();
        o.Write("def", d.positionCount, d.startWidth, d.endWidth, d.widthMultiplier, d.loop, d.useWorldSpace, d.numCapVertices, d.numCornerVertices,
            d.alignment.ToString(), d.textureMode.ToString(), d.textureScale, d.generateLightingData, d.shadowBias, d.applyActiveColorSpace, d.startColor, d.endColor, d.widthCurve.length, d.colorGradient.colorKeys.Length);
        d.startWidth = 2; o.Write("w1", d.startWidth, d.endWidth, d.widthMultiplier, d.widthCurve.length);
        d.endWidth = 0.5f; o.Write("w2", d.startWidth, d.endWidth, d.widthCurve.length, d.widthCurve.Evaluate(0.3f));
        d.widthMultiplier = 3; o.Write("w3", d.startWidth, d.endWidth);
        d.widthCurve = new AnimationCurve(new Keyframe(0, 0.2f), new Keyframe(0.5f, 1f), new Keyframe(1, 0.3f)); d.startWidth = 0.7f;
        o.Write("w4", d.startWidth, d.endWidth, d.widthCurve.length, d.widthCurve.Evaluate(0.25f));
        d.startColor = Color.red; d.endColor = new Color(0, 1, 0, 0.5f);
        o.Write("g1", d.colorGradient.colorKeys.Length, d.colorGradient.alphaKeys.Length, d.colorGradient.Evaluate(0.5f), d.startColor, d.endColor);
        d.colorGradient = Three(); d.startColor = Color.white;
        o.Write("g2", d.colorGradient.colorKeys.Length, d.colorGradient.alphaKeys.Length, d.colorGradient.Evaluate(0.4f), d.startColor, d.endColor);
        d.positionCount = 4; d.SetPosition(1, V(1, 2, 3)); d.SetPosition(9, V(9, 9, 9));
        var got = new Vector3[3]; var count = d.GetPositions(got);
        o.Write("positions", d.positionCount, d.GetPosition(1), d.GetPosition(7), count, got);
        d.positionCount = -1; o.Write("none", d.positionCount);
        var s = Line(V(0, 0), V(1, 0.01f), V(2, 0), V(3, 1), V(4, 2), V(5, 0)); s.Simplify(0.1f);
        var kept = new Vector3[s.positionCount]; s.GetPositions(kept); o.Write("simplify", s.positionCount, kept);

        var two = Line(V(0, 0), V(4, 0)); two.startWidth = 2; two.endWidth = 1; Bake(o, "two", two);
        Bake(o, "bend", Line(V(0, 0), V(4, 0), V(4, 4)));
        Bake(o, "dup", Line(V(0, 0), V(2, 0), V(2, 0), V(2, 2)));
        var loop = Line(V(0, 0), V(2, 0), V(2, 2), V(0, 2)); loop.loop = true; Bake(o, "loop", loop);
        var cap = Line(V(0, 0), V(4, 0)); cap.numCapVertices = 3; Bake(o, "cap", cap);
        var corner = Line(V(0, 0), V(4, 0), V(4, 4)); corner.numCornerVertices = 3; Bake(o, "corner", corner);
        var uneven = Line(V(0, 0), V(2, 0), V(2, 6)); uneven.widthCurve = new AnimationCurve(new Keyframe(0, 0.2f), new Keyframe(1, 1.2f));
        uneven.numCornerVertices = 2; uneven.numCapVertices = 2; Bake(o, "uneven", uneven);
        var sharp = Line(V(0, 0), V(4, 0), V(0.0152f, 0.3486f)); sharp.numCornerVertices = 3; Bake(o, "sharp", sharp);
        Bake(o, "deep", Line(V(1, -1, 1), V(5, -1, 1), V(5, -1, 5)));
        var local = Line(V(0, 0), V(2, 0), V(2, 2)); local.useWorldSpace = false; local.transform.position = V(1, 0, 1);
        local.transform.rotation = Quaternion.Euler(20, 30, 40); local.transform.localScale = V(2, 3, 1);
        Bake(o, "local", local); Bake(o, "localT", local, true);
        var tz = Line(V(0, 0), V(4, 0), V(4, 4, 1)); tz.alignment = LineAlignment.TransformZ; tz.transform.rotation = Quaternion.Euler(30, 20, 10); Bake(o, "tz", tz);
        var color = Line(V(0, 0), V(2, 0), V(2, 6)); color.colorGradient = Three(); color.numCapVertices = 1; color.numCornerVertices = 1; Bake(o, "color", color);
        var third = Line(V(0, 0), V(1, 0), V(4, 0)); third.startWidth = 2; third.endWidth = 0.5f; Bake(o, "third", third);
        var moved = Line(V(0, 0), V(4, 0), V(4, 4)); moved.transform.position = V(3, 1, 2); moved.transform.rotation = Quaternion.Euler(0, 0, 90); moved.transform.localScale = V(2, 2, 2);
        Bake(o, "moved", moved); Bake(o, "movedT", moved, true);
        var lit = Line(V(0, 0), V(4, 0), V(4, 4, 1), V(8, 6)); lit.generateLightingData = true; Lit(o, "lit", lit);
        lit.numCornerVertices = 2; lit.numCapVertices = 1; Lit(o, "litc", lit);
        foreach (LineTextureMode mode in System.Enum.GetValues(typeof(LineTextureMode))) {
            var l = Line(V(0, 0), V(4, 0), V(4, 2)); l.textureMode = mode; l.textureScale = new Vector2(2, 0.5f); Bake(o, "tex" + mode, l);
        }

        var go = new GameObject("t"); var t = go.AddComponent<TrailRenderer>(); t.alignment = LineAlignment.TransformZ;
        o.Write("tdef", t.time, t.startWidth, t.endWidth, t.widthMultiplier, t.minVertexDistance, t.autodestruct, t.emitting, t.numCapVertices, t.numCornerVertices, t.positionCount, t.textureMode.ToString());
        t.time = 100;
        Trail(o, "t0", t);
        for (int i = 0; i < 4; i++) { go.transform.position = V(i, 0); yield return null; Trail(o, "move" + i, t); }
        go.transform.position = V(3.05f, 0); yield return null; Trail(o, "small", t);
        go.transform.position = V(4.2f, 0); yield return null; Trail(o, "small2", t);
        t.emitting = false; go.transform.position = V(8, 0); yield return null; Trail(o, "off", t);
        t.emitting = true; go.transform.position = V(9, 0); yield return null; Trail(o, "on", t);
        t.Clear(); Trail(o, "cleared", t); yield return null; Trail(o, "cleared2", t);

        var g2 = new GameObject("t2"); g2.transform.position = V(0, 5); var a = g2.AddComponent<TrailRenderer>(); a.alignment = LineAlignment.TransformZ; a.time = 100;
        yield return null;
        a.AddPosition(V(0, 0)); Trail(o, "add1", a); a.AddPosition(V(2, 0)); Trail(o, "add2", a); a.AddPositions(new[] { V(2, 2), V(4, 2) }); Trail(o, "add3", a);
        a.numCapVertices = 1; a.numCornerVertices = 1; a.widthCurve = AnimationCurve.Linear(0, 1, 1, 0.2f); a.startColor = Color.red; a.endColor = Color.blue; Trail(o, "styled", a);
        a.textureMode = LineTextureMode.Tile; a.textureScale = new Vector2(2, 1); Trail(o, "tile", a);
        a.SetPosition(1, V(9, 9)); Trail(o, "set", a);
        a.SetPositions(new[] { V(-1, 0), V(2, 0) }); Trail(o, "sets", a);
        var vis = new Vector3[8]; var n = a.GetVisiblePositions(vis); o.Write("visible", n, a.GetPosition(0), a.GetPosition(20), vis);

        var g3 = new GameObject("t3"); var life = g3.AddComponent<TrailRenderer>(); life.alignment = LineAlignment.TransformZ; life.time = 0.055f;
        for (int i = 0; i < 7; i++) { g3.transform.position = V(i, 0); yield return null; cam.Render(); Trail(o, "life" + i, life); }
        for (int i = 7; i < 12; i++) { yield return null; cam.Render(); Trail(o, "life" + i, life); }
        var g4 = new GameObject("t4"); var auto = g4.AddComponent<TrailRenderer>(); auto.time = 0.03f; auto.autodestruct = true;
        for (int i = 0; i < 3; i++) { g4.transform.position = V(i, 0); yield return null; cam.Render(); }
        for (int i = 0; i < 6; i++) { yield return null; cam.Render(); o.Write("auto" + i, g4 == null); }
        yield break;
    }
}
