// Render targets, Blit, DrawTexture and texture copies, each shown on quads.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class Targets {
    static Camera NewCamera() {
        foreach (var old in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (old.name != "Oracle") Object.DestroyImmediate(old);
        var c = new GameObject("cam").AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.orthographic = true;
        c.orthographicSize = 1;
        c.farClipPlane = 32;
        return c;
    }
    static RenderTexture Target() => new RenderTexture(64, 64, 16) { filterMode = FilterMode.Point };
    // Eight places in two rows.
    static void Show(int place, Texture texture) {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.position = new Vector3(-1.35f + .9f * (place % 4), .45f - .9f * (place / 4), 3);
        q.transform.localScale = new Vector3(.8f, .8f, 1);
        q.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = texture };
    }
    static Texture2D Four() {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(new[] { Color.red, Color.green, Color.blue, Color.white });
        t.Apply();
        return t;
    }
    // An 8 x 8 texture with a ring of white around a red and green inside, for borders and regions.
    static Texture2D Ring() {
        var t = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (var y = 0; y < 8; y++) for (var x = 0; x < 8; x++)
            t.SetPixel(x, y, x < 2 || x > 5 || y < 2 || y > 5 ? new Color(1, 1, 1, 1) : x < 4 ? Color.red : y < 4 ? Color.green : Color.blue);
        t.Apply();
        return t;
    }
    public static IEnumerator Run(Oracle o) {
        // Targets set in every form, a command buffer that runs at once, and fences.
        var c = NewCamera();
        var a = Target();
        Graphics.SetRenderTarget(a.colorBuffer, a.depthBuffer);
        o.Write("setBuffers", RenderTexture.active == a);
        var color = Graphics.activeColorBuffer; var depth = Graphics.activeDepthBuffer;
        Graphics.SetRenderTarget(null);
        Graphics.SetRenderTarget(color, depth);
        o.Write("again", RenderTexture.active == a);
        var cmd = new CommandBuffer { name = "clear" };
        cmd.ClearRenderTarget(true, true, new Color(.2f, .4f, .6f));
        Graphics.ExecuteCommandBuffer(cmd);
        Show(0, a);
        var b = Target();
        Graphics.SetRenderTarget(new RenderTargetSetup(b.colorBuffer, b.depthBuffer));
        o.Write("setSetup", RenderTexture.active == b);
        GL.Clear(true, true, new Color(.6f, .4f, .2f));
        Show(1, b);
        var d = Target();
        Graphics.SetRenderTarget(new[] { d.colorBuffer }, d.depthBuffer);
        o.Write("setArray", RenderTexture.active == d);
        cmd.Clear();
        cmd.ClearRenderTarget(true, true, new Color(.7f, .2f, .7f));
        Graphics.ExecuteCommandBufferAsync(cmd, ComputeQueueType.Default);
        Show(2, d);
        var cube = new RenderTexture(64, 64, 16) { dimension = TextureDimension.Cube };
        Graphics.SetRenderTarget(cube, 0, CubemapFace.PositiveZ);
        o.Write("face", (int)Graphics.activeColorBuffer.GetNativeRenderBufferPtr().ToInt64() != 0);
        GL.Clear(true, true, new Color(.1f, .8f, .3f));
        var face = Target();
        Graphics.CopyTexture(cube, (int)CubemapFace.PositiveZ, face, 0);
        Show(3, face);
        Graphics.SetRenderTarget(null);
        var fence = Graphics.CreateAsyncGraphicsFence();
        var other = Graphics.CreateGraphicsFence(GraphicsFenceType.AsyncQueueSynchronisation, SynchronisationStageFlags.PixelProcessing);
        Graphics.WaitOnAsyncGraphicsFence(fence);
        Graphics.WaitOnAsyncGraphicsFence(other, SynchronisationStage.PixelProcessing);
        o.Write("info", (int)Graphics.activeColorGamut, Graphics.preserveFramebufferAlpha, (int)Graphics.activeTier);
        Graphics.activeTier = GraphicsTier.Tier1;
        o.Write("tier", (int)Graphics.activeTier);
        Graphics.activeTier = GraphicsTier.Tier3;
        o.Picture("scene68", c, 1280, 720);

        // Blit with a material, with scale and offset, into the active target, with slices and with taps.
        c = NewCamera();
        var src = Four();
        var t0 = Target(); Graphics.Blit(src, t0); Show(0, t0);
        var t1 = Target(); Graphics.Blit(src, t1, new Vector2(.5f, 2), new Vector2(.5f, -.5f)); Show(1, t1);
        var opaque = new Material(Shader.Find("Unlit/Texture"));
        var t2 = Target(); Graphics.Blit(src, t2, opaque); Show(2, t2);
        o.Write("blitMain", opaque.mainTexture == src, RenderTexture.active == t2);
        var tinted = new Material(Shader.Find("Sprites/Default")) { color = new Color(.5f, 1, .5f) };
        var t3 = Target(); Graphics.Blit(src, t3, tinted, 0); Show(3, t3);
        var t4 = Target(); Graphics.SetRenderTarget(t4); GL.Clear(true, true, Color.black); Graphics.Blit(src, opaque); Show(4, t4);
        var t5 = Target(); Graphics.Blit(src, t5, 0, 0); Show(5, t5);
        var t6 = Target(); Graphics.Blit(Ring(), t6, new Vector2(1, 1), new Vector2(0, 0), 0, 0); Show(6, t6);
        var t7 = Target(); Graphics.BlitMultiTap(Ring(), t7, opaque, new Vector2(2, 1), new Vector2(-2, -1)); Show(7, t7);
        Graphics.SetRenderTarget(null);
        o.Picture("scene69", c, 1280, 720);

        // DrawTexture in pixels of a target, from the top left.
        c = NewCamera();
        var canvas = new RenderTexture(512, 256, 16) { filterMode = FilterMode.Point };
        var ring = Ring();
        var half = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        half.SetPixel(0, 0, new Color(1, 1, 1, .5f)); half.Apply();
        Graphics.SetRenderTarget(canvas);
        GL.Clear(true, true, new Color(.05f, .05f, .2f));
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, 512, 256, 0);
        Graphics.DrawTexture(new Rect(8, 8, 112, 112), ring);
        Graphics.DrawTexture(new Rect(136, 8, 112, 112), ring, 2, 2, 2, 2);
        Graphics.DrawTexture(new Rect(264, 8, 112, 112), ring, new Rect(.25f, .25f, .5f, .5f), 0, 0, 0, 0);
        Graphics.DrawTexture(new Rect(392, 8, 112, 112), ring, new Rect(0, 0, 1, 1), 2, 2, 2, 2, new Color(.5f, .25f, .5f, .5f));
        Graphics.DrawTexture(new Rect(8, 136, 112, 112), ring, new Material(Shader.Find("Unlit/Texture")));
        Graphics.DrawTexture(new Rect(136, 136, 112, 112), ring, 8, 8, 8, 8, new Material(Shader.Find("Unlit/Texture")), 0);
        Graphics.DrawTexture(new Rect(264, 136, 112, 112), half);
        GL.PopMatrix();
        Graphics.SetRenderTarget(null);
        var wide = GameObject.CreatePrimitive(PrimitiveType.Quad);
        wide.transform.position = new Vector3(0, 0, 3);
        wide.transform.localScale = new Vector3(3.2f, 1.6f, 1);
        wide.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = canvas };
        o.Picture("scene70", c, 1280, 720);

        // Copies of textures and of regions, and conversions of the format.
        c = NewCamera();
        var whole = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Graphics.CopyTexture(ring, whole); Show(0, whole);
        var part = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (var y = 0; y < 8; y++) for (var x = 0; x < 8; x++) part.SetPixel(x, y, Color.gray);
        part.Apply();
        Graphics.CopyTexture(ring, 0, 0, 3, 2, 4, 5, part, 0, 0, 1, 2); Show(1, part);
        var same = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Graphics.CopyTexture(ring, 0, same, 0); Show(2, same);
        var mip = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Graphics.CopyTexture(ring, 0, 0, mip, 0, 0); Show(3, mip);
        o.Write("copied", part.GetPixel(1, 2), part.GetPixel(0, 0), whole.GetPixel(3, 3));
        var gpu0 = Target(); Graphics.Blit(Four(), gpu0);
        // Measured: whether a conversion is possible, for targets of the same size and of another size.
        var same8 = new RenderTexture(8, 8, 0) { filterMode = FilterMode.Point };
        var bare = new RenderTexture(64, 64, 0) { filterMode = FilterMode.Point };
        var cpu = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var cpu2 = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        same8.Create(); bare.Create();
        o.Write("converted", Graphics.ConvertTexture(ring, same8), Graphics.ConvertTexture(ring, bare), Graphics.ConvertTexture(ring, 0, same8, 0), Graphics.ConvertTexture(ring, cpu), Graphics.ConvertTexture(gpu0, same8), Graphics.ConvertTexture(ring, 0, cpu2, 0));
        Show(4, same8); Show(5, bare);
        var gpu = Target(); Graphics.Blit(src, gpu);
        var gpuCopy = Target(); Graphics.CopyTexture(gpu, gpuCopy); Show(6, gpuCopy);
        Show(7, cpu2);
        o.Picture("scene71", c, 1280, 720);
        yield break;
    }
}
