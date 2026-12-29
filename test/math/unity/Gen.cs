using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Makes the inputs of each case and records them with the results. A case is [inputs, results], both flat numbers.
// Cases 0..19 are random. 20..32 are the edges: zero, NaN and infinity in the first or second input, parallel,
// opposite and equal vectors, tiny, huge and all NaN.
public class Gen {
    const int Cases = 33;
    List<object> given, got;
    System.Random random;
    int k, arg;
    Vector4? first;

    public void Spec(Oracle o, string id, Action body) {
        var seed = 2166136261u;
        foreach (var c in id) seed = (seed ^ c) * 16777619u;
        random = new System.Random((int)(seed & 0x7fffffff));
        var cases = new List<object>();
        for (k = 0; k < Cases; k++) {
            given = new List<object>(); got = new List<object>(); arg = 0; first = null;
            body();
            cases.Add(new object[] { given, got });
        }
        o.Write(id, cases);
    }

    float Raw(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
    // The special value of this case for the input number i, or null.
    float? Special(int i) {
        switch (k) {
            case 20: return 0f;
            case 21: return i == 0 ? float.NaN : (float?)null;
            case 22: return i == 1 ? float.NaN : (float?)null;
            case 23: return i == 0 ? float.PositiveInfinity : (float?)null;
            case 24: return i == 1 ? float.PositiveInfinity : (float?)null;
            case 25: return i == 0 ? float.NegativeInfinity : (float?)null;
            case 29: return Raw(-1e-6f, 1e-6f);
            case 30: return Raw(-1e6f, 1e6f);
            case 31: return float.NaN;
            default: return null;
        }
    }
    float One(float lo, float hi, bool edges = true) {
        var i = arg++;
        var v = Raw(lo, hi);
        if (edges) v = Special(i) ?? (k == 32 ? Mathf.Round(v * 2) / 2 : v);
        given.Add(v);
        return v;
    }
    public float F() => One(-10, 10);
    public float U() => One(-1, 1);
    public float T() => One(-0.5f, 1.5f);
    public float Ang() => One(-720, 720);
    public float P() => One(0.05f, 10);
    public float Kel() => One(500, 45000);
    int Whole(int lo, int hi) {
        var v = random.Next(lo, hi);
        if (k == 20) v = 0;
        if (k == 29) v = 1;
        if (k == 30) v = hi - 1;
        given.Add(v);
        arg++;
        return v;
    }
    public int I() => Whole(-100, 100);
    public int Ip() => Whole(0, 100000);
    public ushort U16() => (ushort)Whole(0, 65536);
    public bool B() { var v = random.Next(2) == 1; given.Add(v); arg++; return v; }

    // A vector input: up to four numbers. Parallel, opposite and equal cases follow the first vector of the case.
    Vector4 Vec(int n, float range) {
        var i = arg++;
        var v = new Vector4(Raw(-range, range), Raw(-range, range), Raw(-range, range), Raw(-range, range));
        for (var c = n; c < 4; c++) v[c] = 0;
        if (first == null) first = v;
        else if (k == 26) v = first.Value * 2;
        else if (k == 27) v = -first.Value;
        else if (k == 28) v = first.Value;
        var special = Special(i);
        if (special != null) {
            if (k == 20 || k == 31) for (var c = 0; c < n; c++) v[c] = special.Value;
            else if (k == 29 || k == 30) for (var c = 0; c < n; c++) v[c] *= k == 29 ? 1e-6f : 1e6f;
            else v[k <= 22 ? 0 : 1] = special.Value;
        }
        if (k == 32) for (var c = 0; c < n; c++) v[c] = c == random.Next(n) ? (random.Next(2) * 2 - 1) : 0;
        for (var c = 0; c < n; c++) given.Add(v[c]);
        return v;
    }
    public Vector2 V2() { var v = Vec(2, 10); return new Vector2(v.x, v.y); }
    public Vector3 V3() { var v = Vec(3, 10); return new Vector3(v.x, v.y, v.z); }
    public Vector4 V4() => Vec(4, 10);
    public Vector2Int V2i() => new Vector2Int(Whole(-20, 20), Whole(-20, 20));
    public Vector3Int V3i() => new Vector3Int(Whole(-20, 20), Whole(-20, 20), Whole(-20, 20));
    public Quaternion Q() { var v = Vec(4, 1); return new Quaternion(v.x, v.y, v.z, v.w); }
    Quaternion Unit() {
        var q = new Quaternion(Raw(-1, 1), Raw(-1, 1), Raw(-1, 1), Raw(-1, 1));
        return q.normalized;
    }
    public Quaternion Qu() {
        var i = arg++;
        var q = Unit();
        if (first == null) first = new Vector4(q.x, q.y, q.z, q.w);
        else if (k == 26 || k == 28) q = new Quaternion(first.Value.x, first.Value.y, first.Value.z, first.Value.w);
        else if (k == 27) q = new Quaternion(-first.Value.x, -first.Value.y, -first.Value.z, -first.Value.w);
        if (k == 20) q = Quaternion.identity;
        if ((k == 21 || k == 23) && i == 0 || k == 22 && i == 1) q.x = k == 23 ? float.PositiveInfinity : float.NaN;
        if (k == 32) q = Quaternion.Euler(random.Next(4) * 90, random.Next(4) * 90, random.Next(4) * 90);
        for (var c = 0; c < 4; c++) given.Add(q[c]);
        return q;
    }
    void Give(Matrix4x4 m) { for (var c = 0; c < 16; c++) given.Add(m[c]); }
    // A matrix of a position, rotation and scale, as a Transform makes.
    public Matrix4x4 M() {
        var i = arg++;
        var scale = new Vector3(Raw(0.2f, 3), Raw(0.2f, 3), Raw(0.2f, 3));
        if (k % 4 == 1) scale.x = -scale.x;
        var m = Matrix4x4.TRS(new Vector3(Raw(-10, 10), Raw(-10, 10), Raw(-10, 10)), Unit(), scale);
        if (k == 20) m = Matrix4x4.zero;
        if (k == 26) m = Matrix4x4.identity;
        if (k == 27) m = Matrix4x4.Scale(new Vector3(0, 1, 1)) * m;
        if (k == 29) m = Matrix4x4.Scale(Vector3.one * 1e-6f);
        if (k == 30) m = Matrix4x4.Scale(Vector3.one * 1e6f);
        if (k == 32) m = Matrix4x4.Rotate(Quaternion.Euler(random.Next(4) * 90, random.Next(4) * 90, 0));
        if ((k == 21 && i == 0) || (k == 22 && i == 1) || k == 31) m.m00 = float.NaN;
        if (k == 23 && i == 0) m.m03 = float.PositiveInfinity;
        Give(m);
        return m;
    }
    public Matrix4x4 Mg() {
        var i = arg++;
        var m = new Matrix4x4();
        for (var c = 0; c < 16; c++) m[c] = Raw(-3, 3);
        if (k == 20) m = Matrix4x4.zero;
        if (k == 26) m = Matrix4x4.identity;
        if (k == 28) m.SetColumn(1, m.GetColumn(0));
        if ((k == 21 && i == 0) || (k == 22 && i == 1) || k == 31) m[5] = float.NaN;
        if (k == 23 && i == 0) m[12] = float.PositiveInfinity;
        if (k == 32) m.SetRow(3, new Vector4(0, 0, 0, 1));
        Give(m);
        return m;
    }
    public Color C() { var v = Vec(4, 1); var c = new Color(v.x, v.y, v.z, v.w); if (k < 20) { c = new Color(Raw(0, 1), Raw(0, 1), Raw(0, 1), Raw(0, 1)); given.RemoveRange(given.Count - 4, 4); for (var n = 0; n < 4; n++) given.Add(c[n]); } return c; }
    public Color32 C32() { return new Color32((byte)Whole(0, 256), (byte)Whole(0, 256), (byte)Whole(0, 256), (byte)Whole(0, 256)); }
    public Ray Ray() => new Ray(V3(), V3());
    public Ray2D Ray2() => new Ray2D(V2(), V2());
    public Plane Plane() => new Plane(V3(), F());
    public Bounds Bounds() { var c = V3(); var size = V3(); return new Bounds(c, size); }
    public Rect Rect() => new Rect(F(), F(), F(), F());
    public RectInt RectI() => new RectInt(Whole(-20, 20), Whole(-20, 20), Whole(-20, 20), Whole(-20, 20));
    public BoundsInt BoundsI() => new BoundsInt(V3i(), V3i());
    public Pose Pose() { var p = V3(); return new Pose(p, Qu()); }

    int Count(int n) { given.Add(n); return n; }
    public float[] Fs() { var a = new float[Count(k == 20 ? 0 : 1 + k % 6)]; for (var n = 0; n < a.Length; n++) a[n] = F(); return a; }
    public int[] Is() { var a = new int[Count(k == 20 ? 0 : 1 + k % 6)]; for (var n = 0; n < a.Length; n++) a[n] = I(); return a; }
    public Vector3[] V3s() { var a = new Vector3[Count(k == 20 ? 0 : 1 + k % 7)]; for (var n = 0; n < a.Length; n++) { arg = 0; a[n] = V3(); } return a; }
    public Vector2[] V2s() { var a = new Vector2[Count(k == 20 ? 0 : 1 + k % 7)]; for (var n = 0; n < a.Length; n++) { arg = 0; a[n] = V2(); } return a; }
    string Text(string s) { W(given, s); return s; }
    public string Str() {
        var words = new[] { "", "a", "unity", "Hello, World!", "0123456789012345", "ÆØÅ", "a longer text than thirty two bytes, to cross a block of the hash" };
        return Text(k < words.Length ? words[k] : new string((char)('a' + k % 26), k * 7));
    }
    public string Html() {
        var words = new[] { "#ff0000", "#00ff0080", "#abc", "#abcd", "red", "Blue", "GREEN", "cyan", "magenta", "yellow", "white", "black", "gray",
            "grey", "clear", "aqua", "brown", "darkblue", "fuchsia", "lightblue", "lime", "maroon", "navy", "olive", "orange", "purple", "silver",
            "teal", "#12", "#gg0000", "ff0000", "", "#1234567" };
        return Text(words[k % words.Length]);
    }

    public void W(object value) => W(got, value);
    static void W(List<object> to, object value) {
        switch (value) {
            case null: to.Add(0); break;
            case bool b: to.Add(b); break;
            case string s: var bytes = System.Text.Encoding.UTF8.GetBytes(s); to.Add(bytes.Length); foreach (var x in bytes) to.Add((int)x); break;
            case float f: to.Add(f); break;
            case Enum e: to.Add(Convert.ToInt32(e)); break;
            case Vector2 a: W(to, a.x); W(to, a.y); break;
            case Vector3 a: W(to, a.x); W(to, a.y); W(to, a.z); break;
            case Vector4 a: W(to, a.x); W(to, a.y); W(to, a.z); W(to, a.w); break;
            case Vector2Int a: to.Add(a.x); to.Add(a.y); break;
            case Vector3Int a: to.Add(a.x); to.Add(a.y); to.Add(a.z); break;
            case Quaternion a: W(to, a.x); W(to, a.y); W(to, a.z); W(to, a.w); break;
            case Color a: W(to, a.r); W(to, a.g); W(to, a.b); W(to, a.a); break;
            case Color32 a: to.Add((int)a.r); to.Add((int)a.g); to.Add((int)a.b); to.Add((int)a.a); break;
            case Matrix4x4 m: for (var i = 0; i < 16; i++) W(to, m[i]); break;
            case Bounds b: W(to, b.center); W(to, b.extents); break;
            case BoundsInt b: W(to, b.position); W(to, b.size); break;
            case Rect r: W(to, r.x); W(to, r.y); W(to, r.width); W(to, r.height); break;
            case RectInt r: to.Add(r.x); to.Add(r.y); to.Add(r.width); to.Add(r.height); break;
            case Ray r: W(to, r.origin); W(to, r.direction); break;
            case Ray2D r: W(to, r.origin); W(to, r.direction); break;
            case Plane p: W(to, p.normal); W(to, p.distance); break;
            case Pose p: W(to, p.position); W(to, p.rotation); break;
            case Hash128 h: W(to, h.ToString()); break;
            case IEnumerable list: var at = to.Count; to.Add(0); var n = 0; foreach (var x in list) { W(to, x); n++; } to[at] = n; break;
            case IConvertible c: to.Add(c.ToDouble(System.Globalization.CultureInfo.InvariantCulture)); break;
            default: throw new ArgumentException("no writer for " + value.GetType());
        }
    }
}
