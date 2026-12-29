using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 20 curves at 200 points with each wrap mode, 20 gradients at 200 points with each mode, and two scripts that change
// keys and read them back. Cases are [inputs, results], both flat numbers.
public static class Curves {
    static System.Random random = new System.Random(1234);
    static float Raw(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
    static readonly WrapMode[] Modes = { WrapMode.Default, WrapMode.ClampForever, WrapMode.Loop, WrapMode.PingPong, WrapMode.Once };

    static Keyframe[] Keys(int c) {
        var count = c == 0 ? 0 : c == 1 ? 1 : 2 + random.Next(5);
        var keys = new Keyframe[count];
        var time = Raw(-5, 0);
        for (var i = 0; i < count; i++) {
            var k = new Keyframe(time, Raw(-10, 10), Raw(-8, 8), Raw(-8, 8));
            if (c >= 10) { k.inWeight = Raw(0.05f, 0.95f); k.outWeight = Raw(0.05f, 0.95f); k.weightedMode = (WeightedMode)random.Next(4); }
            if (c == 2 && i == 0) k.outTangent = float.PositiveInfinity;
            if (c == 3 && i == 1) k.inTangent = float.NegativeInfinity;
            keys[i] = k;
            time += Raw(0.1f, 3);
        }
        return keys;
    }
    static float[] Times(float start, float end) {
        var length = end - start > 0 ? end - start : 1;
        var times = new float[200];
        for (var j = 0; j < 200; j++) times[j] = start - length * 1.7f + length * 4.4f * j / 199f;
        times[0] = float.NaN; times[1] = float.PositiveInfinity; times[2] = float.NegativeInfinity; times[3] = start; times[4] = end; times[5] = start - length; times[6] = end + length;
        return times;
    }
    static void Add(List<object> to, params float[] values) { foreach (var v in values) to.Add(v); }
    static void Key(List<object> to, Keyframe k) { Add(to, k.time, k.value, k.inTangent, k.outTangent, k.inWeight, k.outWeight); to.Add((int)k.weightedMode); }
    static void Dump(List<object> to, AnimationCurve c) { to.Add(c.length); to.Add((int)c.preWrapMode); to.Add((int)c.postWrapMode); foreach (var k in c.keys) Key(to, k); }

    static void Dump(List<object> to, Gradient g) {
        to.Add((int)g.mode); to.Add((int)g.colorSpace); to.Add(g.colorKeyCount); to.Add(g.alphaKeyCount);
        foreach (var k in g.colorKeys) Add(to, k.color.r, k.color.g, k.color.b, k.color.a, k.time);
        foreach (var k in g.alphaKeys) Add(to, k.alpha, k.time);
        foreach (var t in new[] { -1f, 0f, 0.2f, 0.5f, 0.6f, 0.8f, 0.9f, 1f, 2f, float.NaN }) { var c = g.Evaluate(t); Add(to, c.r, c.g, c.b, c.a); }
    }

    static void Evaluations(Oracle o) {
        var cases = new List<object>();
        for (var c = 0; c < 20; c++) {
            var keys = Keys(c);
            var times = Times(keys.Length > 0 ? keys[0].time : 0, keys.Length > 0 ? keys[keys.Length - 1].time : 1);
            foreach (var mode in Modes) {
                var curve = new AnimationCurve(keys);
                curve.preWrapMode = mode;
                curve.postWrapMode = c % 4 == 3 ? Modes[(c + 2) % 5] : mode;
                // Unity's solver for weighted segments gives branch values for times that are not finite: not compared.
                var given = new List<object> { (int)mode, (int)(c % 4 == 3 ? Modes[(c + 2) % 5] : mode), keys.Length };
                var asked = (float[])times.Clone();
                if (c >= 10) { asked[0] = times[3]; if (mode == WrapMode.Loop || (c % 4 == 3 && Modes[(c + 2) % 5] == WrapMode.Loop)) { asked[1] = times[3]; asked[2] = times[3]; } }
                foreach (var k in keys) Key(given, k);
                given.Add(asked.Length);
                var got = new List<object>();
                foreach (var t in asked) { given.Add(t); got.Add(curve.Evaluate(t)); }
                cases.Add(new object[] { given, got });
            }
        }
        o.Write("AnimationCurve.Evaluate", cases);
    }

    static void GradientEvaluations(Oracle o) {
        var cases = new List<object>();
        for (var c = 0; c < 20; c++) {
            var colors = new GradientColorKey[2 + random.Next(7)];
            var alphas = new GradientAlphaKey[2 + random.Next(7)];
            for (var i = 0; i < colors.Length; i++) colors[i] = new GradientColorKey(new Color(Raw(0, 1), Raw(0, 1), Raw(0, 1)), Raw(0, 1));
            for (var i = 0; i < alphas.Length; i++) alphas[i] = new GradientAlphaKey(Raw(0, 1), Raw(0, 1));
            var space = c % 3 - 1;
            foreach (var mode in new[] { GradientMode.Blend, GradientMode.Fixed, GradientMode.PerceptualBlend }) {
                var g = new Gradient { mode = mode, colorSpace = (ColorSpace)space };
                g.SetKeys(colors, alphas);
                var given = new List<object> { (int)mode, space, colors.Length };
                foreach (var k in colors) Add(given, k.color.r, k.color.g, k.color.b, k.color.a, k.time);
                given.Add(alphas.Length);
                foreach (var k in alphas) Add(given, k.alpha, k.time);
                given.Add(200);
                var got = new List<object>();
                for (var j = 0; j < 200; j++) {
                    var t = j / 199f;
                    given.Add(t);
                    var v = g.Evaluate(t);
                    Add(got, v.r, v.g, v.b, v.a);
                }
                cases.Add(new object[] { given, got });
            }
        }
        o.Write("Gradient.Evaluate", cases);
    }

    // The same steps as curveKeys of sequences.blood.
    static void CurveKeys(Oracle o) {
        var got = new List<object>();
        Key(got, new Keyframe(1, 2)); Key(got, new Keyframe(1, 2, 3, 4)); Key(got, new Keyframe(1, 2, 3, 4, 0.1f, 0.2f));
        var a = new AnimationCurve();
        Dump(got, a); got.Add(a.Evaluate(3));
        got.Add(a.AddKey(1, 2)); Dump(got, a);
        got.Add(a.AddKey(0, 0)); got.Add(a.AddKey(3, 1)); got.Add(a.AddKey(1, 9)); Dump(got, a);
        got.Add(a.AddKey(new Keyframe(2, 5, 1, 1))); got.Add(a.AddKey(new Keyframe(2, 7))); Dump(got, a);
        got.Add(a.MoveKey(0, new Keyframe(2.5f, 4))); Dump(got, a);
        got.Add(a.MoveKey(0, new Keyframe(2.5f, 8, 1, 1))); Dump(got, a);
        a.RemoveKey(1); Dump(got, a);
        for (var w = 0; w < a.length; w++) a.SmoothTangents(w, 0.5f);
        Dump(got, a);
        a.SmoothTangents(1, -1); Dump(got, a);
        Dump(got, AnimationCurve.Linear(0, 1, 2, 5)); Dump(got, AnimationCurve.Linear(2, 5, 0, 1)); Dump(got, AnimationCurve.Linear(1, 5, 1, 9));
        Dump(got, AnimationCurve.EaseInOut(0, 1, 2, 5)); Dump(got, AnimationCurve.EaseInOut(2, 5, 0, 1)); Dump(got, AnimationCurve.EaseInOut(1, 2, 1, 3));
        Dump(got, AnimationCurve.Constant(0, 2, 7)); Dump(got, AnimationCurve.Constant(2, 1, 3));
        var b = new AnimationCurve(new Keyframe(2, 1), new Keyframe(0, 3), new Keyframe(1, 2), new Keyframe(1, 7));
        Dump(got, b); got.Add(b.Evaluate(1)); got.Add(b.Evaluate(0.5f)); got.Add(b.Evaluate(1.5f));
        Key(got, b[2]);
        foreach (var mode in new[] { WrapMode.Default, WrapMode.Once, WrapMode.Loop, WrapMode.PingPong, WrapMode.ClampForever, WrapMode.Clamp }) { b.preWrapMode = mode; b.postWrapMode = mode; got.Add((int)b.preWrapMode); got.Add((int)b.postWrapMode); }
        var copy = new AnimationCurve(); b.postWrapMode = WrapMode.Loop; copy.CopyFrom(b); Dump(got, copy);
        got.Add(copy.Equals(b)); copy.preWrapMode = WrapMode.PingPong; got.Add(copy.Equals(b)); copy.preWrapMode = b.preWrapMode; copy.MoveKey(0, new Keyframe(0, 4)); got.Add(copy.Equals(b));
        var span = new Keyframe[6]; b.GetKeys(span); foreach (var k in span) Key(got, k);
        b.keys = new[] { new Keyframe(3, 1), new Keyframe(1, 2) }; Dump(got, b);
        b.SetKeys(new[] { new Keyframe(5, 1), new Keyframe(4, 2), new Keyframe(6, 3) }); Dump(got, b);
        b.ClearKeys(); Dump(got, b);
        o.Write("AnimationCurve.keys", new List<object> { new object[] { new object[0], got } });
    }

    // The same steps as gradientKeys of sequences.blood.
    static void GradientKeys(Oracle o) {
        var got = new List<object>();
        var g = new Gradient(); Dump(got, g);
        g.SetKeys(new[] { new GradientColorKey(Color.red, 0.6f) }, new[] { new GradientAlphaKey(0.5f, 0.7f) }); Dump(got, g);
        g.SetKeys(new[] { new GradientColorKey(Color.green, 0.2f), new GradientColorKey(Color.red, 0.8f), new GradientColorKey(Color.blue, 0.8f) }, new[] { new GradientAlphaKey(0.1f, 0.2f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(1f, 0.6f) }); Dump(got, g);
        g.SetKeys(new GradientColorKey[0], new GradientAlphaKey[0]); Dump(got, g);
        var many = new GradientColorKey[10]; for (var i = 0; i < 10; i++) many[i] = new GradientColorKey(new Color(i / 10f, 0, 0), i / 10f);
        g.SetKeys(many, new[] { new GradientAlphaKey(1, 0) }); Dump(got, g);
        g.SetKeys(new[] { new GradientColorKey(Color.red, -1f), new GradientColorKey(new Color(2, 0, 0, 0.3f), 3f) }, new[] { new GradientAlphaKey(-1, -2), new GradientAlphaKey(5, 2) }); Dump(got, g);
        g.colorKeys = new[] { new GradientColorKey(Color.red, 0.1f), new GradientColorKey(Color.green, 0.333333f) }; g.alphaKeys = new[] { new GradientAlphaKey(0, 0.25f), new GradientAlphaKey(1, 0.7f) }; Dump(got, g);
        g.SetColorKeys(new[] { new GradientColorKey(Color.green, 0.6f), new GradientColorKey(Color.blue, 0.4f) }); g.SetAlphaKeys(new[] { new GradientAlphaKey(0.3f, 0.9f), new GradientAlphaKey(0.6f, 0.1f) }); Dump(got, g);
        g.mode = GradientMode.Fixed; g.colorSpace = ColorSpace.Linear; Dump(got, g);
        g.mode = GradientMode.PerceptualBlend; Dump(got, g);
        var h = new Gradient(); got.Add(h.Equals(new Gradient())); h.mode = GradientMode.Blend; got.Add(h.Equals(new Gradient())); h.mode = GradientMode.Fixed; got.Add(h.Equals(new Gradient()));
        h = new Gradient(); h.SetKeys(new[] { new GradientColorKey(Color.red, 0), new GradientColorKey(Color.red, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) }); got.Add(h.Equals(new Gradient()));
        var colors = new GradientColorKey[2]; h.GetColorKeys(colors); var alphas = new GradientAlphaKey[2]; h.GetAlphaKeys(alphas);
        foreach (var k in colors) Add(got, k.color.r, k.time);
        foreach (var k in alphas) Add(got, k.alpha, k.time);
        var key = new GradientColorKey(Color.red, 5f); var alpha = new GradientAlphaKey(7, -5f); Add(got, key.color.r, key.time, alpha.alpha, alpha.time);
        o.Write("Gradient.keys", new List<object> { new object[] { new object[0], got } });
    }

    // 20 random curves, each edited by each function. Times are multiples of 0.5, so that some keys have one time.
    static void CurveEdits(Oracle o) {
        var cases = new List<object>();
        float Time() => random.Next(12) * 0.5f;
        for (var c = 0; c < 20; c++) {
            var given = new List<object>();
            float Give(float v) { given.Add(v); return v; }
            int Int(int below) { var v = random.Next(below); given.Add(v); return v; }
            Keyframe Frame() => new Keyframe(Give(Time()), Give(Raw(-10, 10)), Give(Raw(-8, 8)), Give(Raw(-8, 8)));
            var keys = new Keyframe[Int(6)];
            for (var i = 0; i < keys.Length; i++) keys[i] = Frame();
            var got = new List<object>();
            var a = new AnimationCurve(keys); Dump(got, a);
            got.Add(a.AddKey(Give(Time()), Give(Raw(-10, 10)))); got.Add(a.AddKey(Give(Time()), Give(Raw(-10, 10)))); Dump(got, a);
            got.Add(a.AddKey(Frame())); Dump(got, a);
            got.Add(a.MoveKey(Int(100) % a.length, Frame())); Dump(got, a);
            a.SmoothTangents(Int(100) % a.length, Give(Raw(-2, 2))); Dump(got, a);
            var copy = new AnimationCurve(); copy.CopyFrom(a); got.Add(copy.Equals(a)); Dump(got, copy);
            a.RemoveKey(Int(100) % a.length); Dump(got, a); got.Add(copy.Equals(a));
            var others = new[] { Frame(), Frame(), Frame() };
            a.SetKeys(others); Dump(got, a);
            float t0 = Give(Time()), v0 = Give(Raw(-10, 10)), t1 = Give(Time()), v1 = Give(Raw(-10, 10));
            Dump(got, AnimationCurve.Linear(t0, v0, t1, v1)); Dump(got, AnimationCurve.EaseInOut(t0, v0, t1, v1)); Dump(got, AnimationCurve.Constant(t0, t1, v0));
            Key(got, new Keyframe(t0, v0)); Key(got, new Keyframe(t0, v0, t1, v1)); Key(got, new Keyframe(t0, v0, t1, v1, t0, v1));
            cases.Add(new object[] { given, got });
        }
        o.Write("AnimationCurve.AddKey", cases);
    }

    // 20 random key lists of 0 to 10 colors and alphas, with times outside 0..1 too.
    static void GradientEdits(Oracle o) {
        var cases = new List<object>();
        for (var c = 0; c < 20; c++) {
            var given = new List<object>();
            float Give(float v) { given.Add(v); return v; }
            int Int(int below) { var v = random.Next(below); given.Add(v); return v; }
            GradientColorKey[] Colors() { var k = new GradientColorKey[Int(11)]; for (var i = 0; i < k.Length; i++) k[i] = new GradientColorKey(new Color(Give(Raw(0, 1.5f)), Give(Raw(0, 1)), Give(Raw(0, 1))), Give(Raw(-0.2f, 1.2f))); return k; }
            GradientAlphaKey[] Alphas() { var k = new GradientAlphaKey[Int(11)]; for (var i = 0; i < k.Length; i++) k[i] = new GradientAlphaKey(Give(Raw(-0.2f, 1.2f)), Give(Raw(-0.2f, 1.2f))); return k; }
            var got = new List<object>();
            var g = new Gradient();
            g.SetKeys(Colors(), Alphas()); Dump(got, g);
            g.SetColorKeys(Colors()); Dump(got, g);
            g.SetAlphaKeys(Alphas()); Dump(got, g);
            // Two fresh gradients: Unity also compares slots that an earlier, longer list left behind.
            var h = new Gradient(); h.SetKeys(g.colorKeys, g.alphaKeys); var k = new Gradient(); k.SetKeys(g.colorKeys, g.alphaKeys); got.Add(h.Equals(k)); got.Add(h.Equals(new Gradient()));
            cases.Add(new object[] { given, got });
        }
        o.Write("Gradient.SetKeys", cases);
    }

    public static IEnumerator Run(Oracle o) {
        CurveEdits(o);
        GradientEdits(o);
        Evaluations(o);
        GradientEvaluations(o);
        CurveKeys(o);
        GradientKeys(o);
        yield break;
    }
}
