using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Volumes {
    static int[] Ints(Color32[] c) { var a = new int[c.Length * 4]; for (int i = 0; i < c.Length; i++) { a[i * 4] = c[i].r; a[i * 4 + 1] = c[i].g; a[i * 4 + 2] = c[i].b; a[i * 4 + 3] = c[i].a; } return a; }
    static Color[] Pattern(int w, int h, int k) {
        var c = new Color[w * h];
        for (int i = 0; i < c.Length; i++) c[i] = new Color(((i * 7 + k) % 11) / 10f, ((i * 5 + k * 3) % 7) / 6f, ((i + k) % 5) / 4f, ((i + k * 2) % 4 + 1) / 4f);
        return c;
    }
    static void Meta(Oracle o, string key, Texture t) {
        o.Write(key, t.width, t.height, t.mipmapCount, (int)t.dimension, (int)t.filterMode, (int)t.wrapMode, t.anisoLevel, t.isReadable, t.isDataSRGB, t.texelSize, (long)t.updateCount);
    }

    public static IEnumerator Run(Oracle o) {
        o.Write("#vol", 0);
        var c = new Cubemap(4, TextureFormat.RGBA32, true);
        Meta(o, "cube", c);
        o.Write("cube.format", (int)c.format);
        for (int f = 0; f < 6; f++) c.SetPixels(Pattern(4, 4, f), (CubemapFace)f);
        o.Write("cube.get", c.GetPixel(CubemapFace.PositiveY, 1, 2), c.GetPixel(CubemapFace.NegativeZ, 5, -1), c.GetPixel(CubemapFace.PositiveX, 0, 0, 0));
        o.Write("cube.pixels", c.GetPixels(CubemapFace.NegativeX));
        c.SetPixel(CubemapFace.PositiveZ, 2, 3, new Color(0.5f, 0.25f, 1f, 0.75f));
        c.SetPixel(CubemapFace.PositiveZ, 1, 1, Color.green, 1);
        o.Write("cube.set", c.GetPixel(CubemapFace.PositiveZ, 2, 3), c.GetPixels(CubemapFace.PositiveZ, 1));
        c.Apply();
        o.Write("cube.mips", c.GetPixels(CubemapFace.PositiveY, 1), c.GetPixels(CubemapFace.PositiveY, 2));
        o.Write("cube.meta", (long)c.updateCount, c.streamingMipmaps, c.streamingMipmapsPriority, c.requestedMipmapLevel, c.desiredMipmapLevel,
            c.loadingMipmapLevel, c.loadedMipmapLevel, c.IsRequestedMipmapLevelLoaded());
        c.requestedMipmapLevel = 1; c.ClearRequestedMipmapLevel();
        o.Write("cube.requested", c.requestedMipmapLevel);
        var cc = new Cubemap(4, TextureFormat.RGBA32, true);
        cc.CopyPixels(c);
        o.Write("cube.copy", cc.GetPixels(CubemapFace.PositiveY, 1), cc.GetPixels(CubemapFace.NegativeY));
        cc.SetPixelData(new Color32[] { new Color32(1, 2, 3, 4), new Color32(5, 6, 7, 8), new Color32(9, 10, 11, 12), new Color32(13, 14, 15, 16) }, 1, CubemapFace.PositiveX);
        o.Write("cube.data", cc.GetPixels(CubemapFace.PositiveX, 1), Ints(cc.GetPixelData<Color32>(1, CubemapFace.PositiveX).ToArray()));
        var cn = new Cubemap(2, TextureFormat.RGB24, false);
        cn.Apply(false, true);
        o.Write("cube.gone", cn.isReadable, (int)cn.format, cn.mipmapCount);

        var v = new Texture3D(4, 3, 2, TextureFormat.RGBA32, true);
        Meta(o, "vol", v);
        o.Write("vol.shape", v.depth, (int)v.format);
        v.SetPixels(Pattern(4, 6, 1));
        o.Write("vol.get", v.GetPixel(1, 2, 1), v.GetPixel(5, -1, 3), v.GetPixel(0, 0, 0, 1));
        v.SetPixel(3, 2, 1, Color.green); v.SetPixel(0, 0, 0, new Color(0.3f, 0.6f, 0.9f, 1f), 1);
        o.Write("vol.set", v.GetPixel(3, 2, 1), v.GetPixel(0, 0, 0, 1), v.GetPixels(1));
        o.Write("vol.bilinear", v.GetPixelBilinear(0.3f, 0.7f, 0.4f), v.GetPixelBilinear(1.3f, -0.2f, 0.9f), v.GetPixelBilinear(0.4f, 0.2f, 0.1f, 1));
        v.wrapMode = TextureWrapMode.Clamp;
        o.Write("vol.clamp", v.GetPixelBilinear(1.3f, -0.2f, 0.9f), v.GetPixel(5, -1, 3));
        v.Apply();
        o.Write("vol.mips", v.GetPixels(1), v.GetPixels(2));
        v.SetPixels32(new Color32[24], 0);
        v.SetPixels32(new Color32[] { new Color32(1, 2, 3, 4), new Color32(5, 6, 7, 8) }, 1);
        o.Write("vol.32", Ints(v.GetPixels32(1)), Ints(v.GetPixels32()));
        v.SetPixelData(new Color32[] { new Color32(9, 9, 9, 9), new Color32(8, 8, 8, 8) }, 1);
        o.Write("vol.data", Ints(v.GetPixelData<Color32>(1).ToArray()), (long)v.updateCount);
        var v2 = new Texture3D(4, 3, 2, TextureFormat.RGBA32, true);
        v2.CopyPixels(v);
        o.Write("vol.copy", v2.GetPixels(1));

        var ar = new Texture2DArray(4, 2, 3, TextureFormat.RGBA32, true, false);
        Meta(o, "array", ar);
        o.Write("array.shape", ar.depth, (int)ar.format, ar.activeMipmapLimit, ar.ignoreMipmapLimit, ar.mipmapLimitGroup == "" || ar.mipmapLimitGroup == null);
        for (int e = 0; e < 3; e++) ar.SetPixels(Pattern(4, 2, e), e);
        ar.Apply();
        o.Write("array.get", ar.GetPixels(1), ar.GetPixels(2, 1));
        o.Write("array.get32", Ints(ar.GetPixels32(1)), Ints(ar.GetPixels32(2, 1)));
        ar.SetPixels32(new Color32[] { new Color32(1, 2, 3, 4), new Color32(5, 6, 7, 8) }, 0, 1);
        o.Write("array.set32", Ints(ar.GetPixels32(0, 1)));
        ar.SetPixelData(new Color32[] { new Color32(9, 9, 9, 9), new Color32(8, 8, 8, 8) }, 1, 2);
        o.Write("array.data", Ints(ar.GetPixelData<Color32>(1, 2).ToArray()), (long)ar.updateCount);
        var ar2 = new Texture2DArray(4, 2, 3, TextureFormat.RGBA32, true, false);
        ar2.CopyPixels(ar);
        o.Write("array.copy", Ints(ar2.GetPixels32(2, 0)));
        ar2.CopyPixels(ar, 0, 0, 2, 0);
        o.Write("array.copyElement", Ints(ar2.GetPixels32(2, 0)));
        var two = new Texture2D(4, 2, TextureFormat.RGBA32, true); two.CopyPixels(ar, 1, 0, 0);
        o.Write("array.to2d", Ints(two.GetPixels32()));
        ar.Apply(false, true);
        o.Write("array.gone", ar.isReadable);

        var ca = new CubemapArray(2, 2, TextureFormat.RGBA32, false);
        Meta(o, "cubes", ca);
        o.Write("cubes.shape", ca.cubemapCount, (int)ca.format);
        ca.SetPixels(Pattern(2, 2, 3), CubemapFace.NegativeY, 1);
        ca.SetPixels32(new Color32[] { new Color32(1, 2, 3, 4), new Color32(5, 6, 7, 8), new Color32(9, 10, 11, 12), new Color32(13, 14, 15, 16) }, CubemapFace.PositiveZ, 0);
        ca.Apply();
        o.Write("cubes.get", ca.GetPixels(CubemapFace.NegativeY, 1), ca.GetPixels(CubemapFace.PositiveZ, 0), Ints(ca.GetPixels32(CubemapFace.PositiveZ, 0)));
        ca.SetPixelData(new Color32[] { new Color32(7, 7, 7, 7), new Color32(6, 6, 6, 6), new Color32(5, 5, 5, 5), new Color32(4, 4, 4, 4) }, 0, CubemapFace.PositiveX, 1);
        o.Write("cubes.data", Ints(ca.GetPixelData<Color32>(0, CubemapFace.PositiveX, 1).ToArray()), (long)ca.updateCount);
        var ca2 = new CubemapArray(2, 2, TextureFormat.RGBA32, false);
        ca2.CopyPixels(ca);
        o.Write("cubes.copy", Ints(ca2.GetPixels32(CubemapFace.PositiveX, 1)));
        yield break;
    }
}
