using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// ReflectionProbe.BlendCubemap, RenderProbe into a texture and realtimeTexture. test/probes/app/ does the same.
public static class Probes {
    static Cubemap Solid(Color color) {
        var cube = new Cubemap(4, TextureFormat.RGBA32, false);
        var pixels = new Color[16];
        for (int i = 0; i < 16; i++) pixels[i] = color;
        for (int face = 0; face < 6; face++) cube.SetPixels(pixels, (CubemapFace)face);
        cube.Apply();
        return cube;
    }
    static RenderTexture Cube() {
        var target = new RenderTexture(4, 4, 16) { dimension = TextureDimension.Cube };
        target.Create();
        return target;
    }
    // The centre of the face +X, in bytes.
    static string Read(RenderTexture cube) {
        var sample = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        Graphics.SetRenderTarget(cube, 0, CubemapFace.PositiveX);
        sample.ReadPixels(new Rect(2, 2, 1, 1), 0, 0);
        sample.Apply();
        RenderTexture.active = null;
        Color32 c = sample.GetPixel(0, 0);
        return c.r + " " + c.g + " " + c.b;
    }
    public static IEnumerator Run(Oracle o) {
        var red = Solid(new Color(1, 0, 0));
        var blue = Solid(new Color(0, 0, 1));
        var blended = Cube();
        o.Write("quarter.done", ReflectionProbe.BlendCubemap(red, blue, 0.25f, blended));
        o.Write("quarter", Read(blended));
        o.Write("whole.done", ReflectionProbe.BlendCubemap(red, blue, 1f, blended));
        o.Write("whole", Read(blended));
        var flat = new RenderTexture(4, 4, 0);
        o.Write("flat.done", ReflectionProbe.BlendCubemap(red, blue, 0.5f, flat));

        var p = new GameObject().AddComponent<ReflectionProbe>();
        p.mode = ReflectionProbeMode.Realtime;
        p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        p.clearFlags = ReflectionProbeClearFlags.SolidColor;
        p.backgroundColor = new Color32(51, 102, 153, 255);
        p.hdr = false;
        p.resolution = 16;
        var into = new RenderTexture(16, 16, 16) { dimension = TextureDimension.Cube };
        into.Create();
        int job = p.RenderProbe(into);
        yield return null;
        yield return null;
        yield return null;
        o.Write("into.job", job >= 0);
        o.Write("into.finished", p.IsFinishedRendering(job));
        o.Write("into.texture", p.texture == into);
        o.Write("into.realtime", p.realtimeTexture == into);
        o.Write("into", Read(into));
        p.realtimeTexture = into;
        o.Write("set.realtime", p.realtimeTexture == into);
        o.Write("set.texture", p.texture == into);
        yield break;
    }
}
