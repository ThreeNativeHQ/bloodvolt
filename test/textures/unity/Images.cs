using System.Collections;
using UnityEngine;

public static class Images {
    static int[] Ints(byte[] bytes) { var a = new int[bytes.Length]; for (int i = 0; i < a.Length; i++) a[i] = bytes[i]; return a; }
    static int[] Ints(Color32[] c) { var a = new int[c.Length * 4]; for (int i = 0; i < c.Length; i++) { a[i * 4] = c[i].r; a[i * 4 + 1] = c[i].g; a[i * 4 + 2] = c[i].b; a[i * 4 + 3] = c[i].a; } return a; }
    static Texture2D Make(TextureFormat f) {
        var t = new Texture2D(5, 3, f, false);
        var c = new Color32[15];
        for (int i = 0; i < 15; i++) c[i] = new Color32((byte)(i * 17), (byte)(255 - i * 11), (byte)(i * i), (byte)(100 + i * 10));
        t.SetPixels32(c); t.Apply();
        return t;
    }
    static Texture2D Smooth(int w, int h, TextureFormat f) {
        var t = new Texture2D(w, h, f, true);
        var c = new Color32[w * h];
        for (int i = 0; i < c.Length; i++) c[i] = new Color32((byte)(i % w * 12 + 20), (byte)(i / w * 12 + 30), (byte)(200 - i % w * 6), (byte)(255 - i / w * 10));
        t.SetPixels32(c); t.Apply();
        return t;
    }
    public static IEnumerator Run(Oracle o) {
        o.Write("#img", 0);
        var names = new[] { "rgba", "rgb", "r8" };
        var formats = new[] { TextureFormat.RGBA32, TextureFormat.RGB24, TextureFormat.R8 };
        for (int i = 0; i < 3; i++) {
            var t = Make(formats[i]);
            var png = t.EncodeToPNG();
            o.Write(names[i] + ".png", Ints(png));
            o.Write(names[i] + ".tga", Ints(t.EncodeToTGA()));
            var l = new Texture2D(2, 2);
            o.Write(names[i] + ".loaded", l.LoadImage(png), l.width, l.height, (int)l.format, l.mipmapCount, l.isReadable, Ints(l.GetPixels32()), Ints(l.GetPixels32(1)));
        }
        var n = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        o.Write("loadedNoMip", n.LoadImage(Make(TextureFormat.RGBA32).EncodeToPNG(), true), n.width, (int)n.format, n.mipmapCount, n.isReadable);
        var bad = new Texture2D(2, 2);
        o.Write("loadedBad", bad.LoadImage(new byte[] { 1, 2, 3 }), bad.width, (int)bad.format);
        // A smooth 16x8 picture, so that two JPEG decoders agree within a few levels.
        var j = new Texture2D(16, 8, TextureFormat.RGB24, false);
        var jc = new Color32[128];
        for (int i = 0; i < 128; i++) jc[i] = new Color32((byte)(i % 16 * 16), (byte)(i / 16 * 32), (byte)(255 - i), 255);
        j.SetPixels32(jc); j.Apply();
        var gray = new Texture2D(16, 8, TextureFormat.R8, false);
        gray.SetPixels32(jc); gray.Apply();
        var files = new[] { j.EncodeToJPG(), j.EncodeToJPG(100), gray.EncodeToJPG() };
        for (int i = 0; i < 3; i++) {
            var l = new Texture2D(2, 2);
            o.Write("jpg" + i, Ints(files[i]));
            o.Write("jpg" + i + ".loaded", l.LoadImage(files[i]), l.width, l.height, (int)l.format, l.mipmapCount, l.isReadable, Ints(l.GetPixels32()));
        }
        o.Write("#dxt", 0);
        var cf = new[] { TextureFormat.RGBA32, TextureFormat.RGB24, TextureFormat.ARGB32, TextureFormat.R8, TextureFormat.Alpha8, TextureFormat.RGB565, TextureFormat.RGBA4444, TextureFormat.RG16, TextureFormat.RGBAHalf, TextureFormat.ARGB4444, TextureFormat.BGRA32, TextureFormat.R16, TextureFormat.RHalf, TextureFormat.RGHalf, TextureFormat.RFloat, TextureFormat.RGFloat, TextureFormat.RGBAFloat };
        var sizes = new[] { new Vector2Int(8, 8), new Vector2Int(16, 4), new Vector2Int(6, 5), new Vector2Int(12, 8), new Vector2Int(2, 2) };
        for (int k = 0; k < cf.Length; k++) {
            var t = Smooth(8, 8, cf[k]);
            t.Compress(false);
            o.Write("dxt." + cf[k], (int)t.format, t.width, t.height, t.mipmapCount, t.isReadable, t.GetRawTextureData().Length);
        }
        for (int k = 0; k < sizes.Length; k++) {
            var t = Smooth(sizes[k].x, sizes[k].y, TextureFormat.RGBA32);
            t.Compress(k % 2 == 1);
            o.Write("size" + k, (int)t.format, t.width, t.height, t.mipmapCount, t.GetRawTextureData().Length);
            o.Write("size" + k + ".pixels", Ints(t.GetPixels32()));
            var rgb = Smooth(sizes[k].x, sizes[k].y, TextureFormat.RGB24);
            rgb.Compress(true);
            o.Write("rgb" + k, (int)rgb.format, rgb.GetRawTextureData().Length);
            o.Write("rgb" + k + ".pixels", Ints(rgb.GetPixels32()));
        }
        var m = Smooth(8, 8, TextureFormat.RGBA32);
        m.Compress(false);
        o.Write("mip1.pixels", Ints(m.GetPixels32(1)));
        o.Write("texel.pixels", m.GetPixel(3, 5), m.GetPixelBilinear(0.4f, 0.6f));
        var made = new Texture2D(4, 4, TextureFormat.DXT1, false);
        made.LoadRawTextureData(new byte[] { 0, 248, 31, 0, 0, 85, 170, 255 });
        o.Write("made", (int)made.format, made.GetRawTextureData().Length, Ints(made.GetPixels32()));
        var made5 = new Texture2D(4, 4, TextureFormat.DXT5, false);
        made5.LoadRawTextureData(new byte[] { 200, 40, 136, 198, 250, 136, 198, 250, 0, 248, 31, 0, 0, 85, 170, 255 });
        o.Write("made5", (int)made5.format, Ints(made5.GetPixels32()));
        made5.LoadRawTextureData(new byte[] { 40, 200, 136, 198, 250, 136, 198, 250, 31, 0, 0, 248, 0, 85, 170, 255 });
        o.Write("made5b", Ints(made5.GetPixels32()));
        var half = new Texture2D(4, 4, TextureFormat.DXT1, false);
        half.LoadRawTextureData(new byte[] { 31, 0, 0, 248, 0, 85, 170, 255 });
        o.Write("madeThree", Ints(half.GetPixels32()));
        // Endpoints whose thirds, halves and sevenths are not whole numbers, for the rounding of a reader.
        var blocks = new[] {
            new byte[] { 0x5a, 0xbd, 0x34, 0x12, 0x1b, 0xe4, 0x4e, 0xb1 },
            new byte[] { 0x34, 0x12, 0x5a, 0xbd, 0x1b, 0xe4, 0x4e, 0xb1 },
            new byte[] { 0xff, 0x07, 0x01, 0x00, 0xe4, 0xe4, 0xe4, 0xe4 } };
        for (int k = 0; k < blocks.Length; k++) {
            var t = new Texture2D(4, 4, TextureFormat.DXT1, false);
            t.LoadRawTextureData(blocks[k]);
            o.Write("block" + k, Ints(t.GetPixels32()));
        }
        var b4 = new Texture2D(4, 4, TextureFormat.BC4, false);
        b4.LoadRawTextureData(new byte[] { 201, 34, 136, 198, 250, 136, 198, 250 });
        o.Write("block4", (int)b4.format, Ints(b4.GetPixels32()));
        var b5 = new Texture2D(4, 4, TextureFormat.BC5, false);
        b5.LoadRawTextureData(new byte[] { 201, 34, 136, 198, 250, 136, 198, 250, 34, 201, 136, 198, 250, 136, 198, 250 });
        o.Write("block5", (int)b5.format, Ints(b5.GetPixels32()));
        yield break;
    }
}
