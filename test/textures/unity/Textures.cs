using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Textures {
    static readonly Color[] Probe = {
        new Color(0.2f, 0.55f, 0.9f, 0.4f), new Color(1.2f, -0.1f, 0.5f, 1f),
        new Color(0.001f, 0.999f, 0.498f, 0.502f), new Color(0.75f, 0.25f, 0.0627f, 0.0039f) };

    static int[] Ints(byte[] bytes) { var a = new int[bytes.Length]; for (int i = 0; i < a.Length; i++) a[i] = bytes[i]; return a; }
    static int[] Ints(Color32[] c) { var a = new int[c.Length * 4]; for (int i = 0; i < c.Length; i++) { a[i * 4] = c[i].r; a[i * 4 + 1] = c[i].g; a[i * 4 + 2] = c[i].b; a[i * 4 + 3] = c[i].a; } return a; }

    static void Meta(Oracle o, string key, Texture2D t) {
        o.Write(key, t.width, t.height, (int)t.format, t.mipmapCount, (int)t.filterMode, (int)t.wrapMode, (int)t.wrapModeU, (int)t.wrapModeV, (int)t.wrapModeW,
            t.anisoLevel, t.mipMapBias, t.isReadable, t.isDataSRGB, (int)t.dimension, t.texelSize, (long)t.updateCount);
    }

    // A pattern that is the same on both sides.
    static Color[] Pattern(int w, int h) {
        var c = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            c[y * w + x] = new Color(((x * 7 + y * 3) % 11) / 10f, ((x * 5 + y * 9) % 7) / 6f, ((x + y * 13) % 5) / 4f, ((x * 3 + y) % 4 + 1) / 4f);
        return c;
    }

    public static IEnumerator Run(Oracle o) {
        o.Write("#tex", 0);
        Meta(o, "new4", new Texture2D(4, 4));
        Meta(o, "newLinear", new Texture2D(8, 2, TextureFormat.RGB24, false, true));
        Meta(o, "newFloat", new Texture2D(3, 5, TextureFormat.RGBAFloat, true, false));
        Meta(o, "newMipCount", new Texture2D(16, 16, TextureFormat.RGBA32, 3, false));
        Meta(o, "new1", new Texture2D(1, 1));

        var formats = new[] { TextureFormat.Alpha8, TextureFormat.ARGB4444, TextureFormat.RGB24, TextureFormat.RGBA32, TextureFormat.ARGB32, TextureFormat.RGB565,
            TextureFormat.R16, TextureFormat.RGBA4444, TextureFormat.BGRA32, TextureFormat.RHalf, TextureFormat.RGHalf, TextureFormat.RGBAHalf,
            TextureFormat.RFloat, TextureFormat.RGFloat, TextureFormat.RGBAFloat, TextureFormat.R8, TextureFormat.RG16 };
        foreach (var f in formats) {
            var t = new Texture2D(2, 2, f, false, false);
            for (int i = 0; i < 4; i++) t.SetPixel(i % 2, i / 2, Probe[i]);
            o.Write(f + ".raw", Ints(t.GetRawTextureData()));
            var got = new List<Color>(); for (int i = 0; i < 4; i++) got.Add(t.GetPixel(i % 2, i / 2));
            o.Write(f + ".get", got);
            o.Write(f + ".get32", Ints(t.GetPixels32()));
            var t2 = new Texture2D(2, 2, f, false, false);
            t2.SetPixels32(new[] { new Color32(51, 140, 229, 102), new Color32(255, 0, 128, 255), new Color32(1, 254, 127, 128), new Color32(191, 64, 16, 1) });
            o.Write(f + ".raw32", Ints(t2.GetRawTextureData()));
        }

        foreach (var size in new[] { new Vector2Int(8, 8), new Vector2Int(5, 3), new Vector2Int(7, 6), new Vector2Int(1, 8) })
            foreach (var linear in new[] { false, true }) {
                var t = new Texture2D(size.x, size.y, TextureFormat.RGBA32, true, linear);
                t.SetPixels(Pattern(size.x, size.y));
                t.Apply();
                var key = "mip" + size.x + "x" + size.y + (linear ? "L" : "S");
                o.Write(key + ".count", t.mipmapCount);
                for (int m = 1; m < t.mipmapCount; m++) o.Write(key + "." + m, Ints(t.GetPixels32(m)));
            }
        var mf = new Texture2D(5, 5, TextureFormat.RGBAFloat, true, false);
        mf.SetPixels(Pattern(5, 5)); mf.Apply();
        o.Write("mipFloat", mf.GetPixels(1)); o.Write("mipFloat2", mf.GetPixels(2));

        var s = new Texture2D(4, 3, TextureFormat.RGBA32, true, false);
        s.SetPixels(Pattern(4, 3)); s.Apply();
        var uvs = new[] { -1.3f, -0.6f, -0.1f, 0f, 0.05f, 0.125f, 0.4f, 0.5f, 0.9f, 1f, 1.1f, 1.7f, 2.3f };
        foreach (var w in new[] { TextureWrapMode.Repeat, TextureWrapMode.Clamp, TextureWrapMode.Mirror, TextureWrapMode.MirrorOnce }) {
            s.wrapMode = w;
            var a = new List<Color>(); foreach (var u in uvs) a.Add(s.GetPixelBilinear(u, 0.3f)); foreach (var v in uvs) a.Add(s.GetPixelBilinear(0.3f, v));
            o.Write("bilinear" + w, a);
            var p = new List<Color>(); for (int x = -5; x <= 8; x++) p.Add(s.GetPixel(x, 1)); for (int y = -4; y <= 6; y++) p.Add(s.GetPixel(2, y));
            o.Write("point" + w, p);
            o.Write("bilinearMip" + w, s.GetPixelBilinear(0.3f, 0.7f, 1), s.GetPixel(1, 0, 1), s.GetPixel(-1, 0, 1));
        }
        s.wrapModeU = TextureWrapMode.Clamp; s.wrapModeV = TextureWrapMode.Mirror;
        o.Write("mixed", (int)s.wrapMode, s.GetPixelBilinear(1.4f, 1.4f), s.GetPixel(-2, 4));
        foreach (var fm in new[] { FilterMode.Point, FilterMode.Trilinear }) { s.filterMode = fm; o.Write("filter" + fm, (int)s.filterMode, s.GetPixelBilinear(0.3f, 0.6f)); }
        s.anisoLevel = 4; s.mipMapBias = 0.5f;
        o.Write("aniso", s.anisoLevel, s.mipMapBias);
        s.anisoLevel = 99; o.Write("anisoClamp", s.anisoLevel);
        s.anisoLevel = -3; o.Write("anisoLow", s.anisoLevel);

        var b = new Texture2D(6, 4, TextureFormat.RGBA32, true, false);
        b.SetPixels(Pattern(6, 4));
        b.SetPixels(1, 1, 3, 2, Pattern(3, 2));
        o.Write("block", Ints(b.GetPixels32()));
        o.Write("blockGet", b.GetPixels(2, 1, 3, 2));
        b.SetPixels(Pattern(3, 2), 1);
        o.Write("blockMip", b.GetPixels(1));
        b.SetPixels(0, 0, 2, 1, Pattern(2, 1), 1);
        o.Write("blockMipRect", b.GetPixels(0, 0, 2, 2, 1));
        b.SetPixels32(1, 2, 2, 1, new[] { new Color32(1, 2, 3, 4), new Color32(5, 6, 7, 8) });
        o.Write("block32", Ints(b.GetPixels32(0)));
        b.SetPixel(1, 1, Color.red, 1);
        b.SetPixel(9, -1, Color.green);
        o.Write("setMip", b.GetPixel(1, 1, 1), b.GetPixel(3, 3));
        o.Write("data32", Ints(b.GetPixelData<Color32>(1).ToArray()));
        b.Apply(false);
        o.Write("apply", (long)b.updateCount, b.isReadable, Ints(b.GetPixels32(1)));
        b.IncrementUpdateCount();
        o.Write("increment", (long)b.updateCount);

        var r = new Texture2D(4, 4);
        o.Write("reinit", r.Reinitialize(3, 2)); Meta(o, "reinit3x2", r);
        r.Reinitialize(5, 5, TextureFormat.RGB24, false); Meta(o, "reinit5x5", r);
        r.Reinitialize(2, 2, TextureFormat.RGBA32, true); Meta(o, "reinit2x2", r);

        var load = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        load.LoadRawTextureData(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 });
        o.Write("loadRaw", load.GetPixels());
        load.SetPixelData(new byte[] { 0, 0, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55 }, 0, 2);
        o.Write("setData", Ints(load.GetRawTextureData()));
        var pm = new Texture2D(4, 4, TextureFormat.RGBA32, true);
        pm.SetPixelData(new Color32[] { new Color32(9, 8, 7, 6), new Color32(5, 4, 3, 2), new Color32(1, 0, 1, 0), new Color32(2, 3, 4, 5) }, 1);
        o.Write("setDataMip", Ints(pm.GetPixels32(1)));

        var src = new Texture2D(4, 4, TextureFormat.RGBA32, true); src.SetPixels(Pattern(4, 4)); src.Apply();
        var dst = new Texture2D(4, 4, TextureFormat.RGBA32, true);
        dst.CopyPixels(src);
        o.Write("copyAll", Ints(dst.GetPixels32(0)), Ints(dst.GetPixels32(2)));
        var d2 = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        d2.CopyPixels(src, 0, 1, 0);
        o.Write("copyMip", Ints(d2.GetPixels32()));
        var d3 = new Texture2D(4, 4, TextureFormat.RGBA32, false); d3.SetPixels(new Color[16]);
        d3.CopyPixels(src, 0, 0, 1, 2, 2, 2, 0, 0, 1);
        o.Write("copyRect", Ints(d3.GetPixels32()));

        var gone = new Texture2D(2, 2); gone.Apply(true, true);
        o.Write("gone", gone.isReadable, (long)gone.updateCount);

        var st = new[] { Texture2D.whiteTexture, Texture2D.blackTexture, Texture2D.redTexture, Texture2D.grayTexture, Texture2D.linearGrayTexture, Texture2D.normalTexture };
        for (int i = 0; i < st.Length; i++) {
            o.Write("static" + i, st[i].width, st[i].height, (int)st[i].format, st[i].mipmapCount, st[i].isDataSRGB, st[i].isReadable);
            o.Write("static" + i + ".pixel", st[i].GetPixel(0, 0), st[i].GetPixel(st[i].width - 1, st[i].height - 1));
        }
        o.Write("same", Texture2D.whiteTexture == Texture2D.whiteTexture, Texture2D.whiteTexture == null);

        var d = new Texture2D(2, 2);
        o.Write("defaultsExtra", d.alphaIsTransparency, d.minimumMipmapLevel, d.requestedMipmapLevel, d.streamingMipmaps, d.streamingMipmapsPriority,
            d.ignoreMipmapLimit, d.activeMipmapLimit, d.desiredMipmapLevel, d.loadingMipmapLevel, d.loadedMipmapLevel, d.calculatedMipmapLevel, d.vtOnly,
            d.IsRequestedMipmapLevelLoaded(), d.mipmapLimitGroup == "" || d.mipmapLimitGroup == null);
        d.minimumMipmapLevel = 1; d.requestedMipmapLevel = 2; d.alphaIsTransparency = true;
        o.Write("defaultsSet", d.minimumMipmapLevel, d.requestedMipmapLevel, d.alphaIsTransparency);
        d.ClearMinimumMipmapLevel(); d.ClearRequestedMipmapLevel();
        o.Write("cleared", d.minimumMipmapLevel, d.requestedMipmapLevel);
        o.Write("statics", Texture.GenerateAllMips, (int)Texture.anisotropicFiltering, Texture.allowThreadedTextureCreation, Texture2DArray.allSlices,
            Texture.streamingTextureDiscardUnusedMips, Texture.streamingTextureForceLoadAll, ImageConversion.EnableLegacyPngGammaRuntimeLoadBehavior);
        Texture.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        Texture.SetGlobalAnisotropicFilteringLimits(2, 8);
        o.Write("staticsSet", (int)Texture.anisotropicFiltering);
        Texture.anisotropicFiltering = AnisotropicFiltering.Enable;
        var all = new[] { TextureFormat.Alpha8, TextureFormat.ARGB4444, TextureFormat.RGB24, TextureFormat.RGBA32, TextureFormat.ARGB32, TextureFormat.RGB565, TextureFormat.R16, TextureFormat.RGBA4444, TextureFormat.BGRA32, TextureFormat.RHalf, TextureFormat.RGHalf, TextureFormat.RGBAHalf, TextureFormat.RFloat, TextureFormat.RGFloat, TextureFormat.RGBAFloat, TextureFormat.R8, TextureFormat.RG16, TextureFormat.DXT1, TextureFormat.DXT5, TextureFormat.BC4, TextureFormat.BC5 };
        var gf = new System.Collections.Generic.List<int>();
        foreach (var f in all) { gf.Add((int)new Texture2D(4, 4, f, false, false).graphicsFormat); gf.Add((int)new Texture2D(4, 4, f, false, true).graphicsFormat); }
        o.Write("graphicsFormats", gf);
        yield break;
    }
}
