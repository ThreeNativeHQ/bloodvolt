using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Mips {
    public static IEnumerator Run(Oracle o) {
        o.Write("#mip", 0);
        // One lit texel shows the weights of the filter.
        foreach (var n in new[] { 2, 3, 4, 5, 6, 7, 9 }) {
            var all = new List<float>();
            for (int i = 0; i < n; i++) {
                var t = new Texture2D(n, 1, TextureFormat.RGBAFloat, true, true);
                var c = new Color[n]; c[i] = new Color(1, 1, 1, 1);
                t.SetPixels(c); t.Apply();
                foreach (var p in t.GetPixels(1)) all.Add(p.r);
            }
            o.Write("weights" + n, all);
        }
        // Sums that are exact in 8 bits.
        var q = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
        var sums = new List<int>();
        var quads = new[] { new byte[] { 128, 43, 213, 128 }, new byte[] { 85, 0, 170, 85 }, new byte[] { 170, 85, 255, 170 }, new byte[] { 255, 255, 255, 255 }, new byte[] { 1, 2, 3, 2 }, new byte[] { 10, 20, 30, 41 }, new byte[] { 200, 100, 100, 200 } };
        foreach (var v in quads) {
            var c = new Color32[4];
            for (int i = 0; i < 4; i++) c[i] = new Color32(v[i], v[3 - i], v[(i + 1) % 4], v[(i + 2) % 4]);
            q.SetPixels32(c); q.Apply();
            var p = q.GetPixels32(1)[0];
            sums.Add(p.r); sums.Add(p.g); sums.Add(p.b); sums.Add(p.a);
        }
        o.Write("sums", sums);
        var counts = new List<long>();
        var u = new Texture2D(4, 4, TextureFormat.RGBA32, true);
        counts.Add(u.updateCount);
        u.SetPixels(new Color[16]); counts.Add(u.updateCount);
        u.SetPixel(0, 0, Color.red); counts.Add(u.updateCount);
        u.SetPixels32(new Color32[16]); counts.Add(u.updateCount);
        u.Apply(); counts.Add(u.updateCount);
        u.Apply(false); counts.Add(u.updateCount);
        u.GetPixels(); counts.Add(u.updateCount);
        u.GetPixelData<Color32>(0); counts.Add(u.updateCount);
        u.LoadRawTextureData(new byte[u.GetRawTextureData().Length]); counts.Add(u.updateCount);
        u.SetPixelData(new Color32[16], 0); counts.Add(u.updateCount);
        u.Reinitialize(2, 2); counts.Add(u.updateCount);
        u.filterMode = FilterMode.Point; u.wrapMode = TextureWrapMode.Clamp; counts.Add(u.updateCount);
        u.CopyPixels(new Texture2D(2, 2, TextureFormat.RGBA32, true)); counts.Add(u.updateCount);
        u.IncrementUpdateCount(); counts.Add(u.updateCount);
        o.Write("updateCounts", counts);
        yield break;
    }
}
