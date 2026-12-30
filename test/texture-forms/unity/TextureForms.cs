using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

// The constructor forms of textures that take a graphics format, creation flags or createUninitialized.
// test/texture-forms/app/ makes the same calls in the same order.
public static class TextureForms {
    static readonly List<float> n = new List<float>();
    static void Put(Texture t) {
        n.Add(t.width); n.Add(t.height); n.Add((int)t.graphicsFormat); n.Add(t.mipmapCount); n.Add((int)t.dimension); n.Add(t.isReadable ? 1 : 0); n.Add(t.isDataSRGB ? 1 : 0);
    }
    static void Add(Texture2D t) { Put(t); n.Add((int)t.format); Object.DestroyImmediate(t); }
    static void Add(Cubemap t) { Put(t); n.Add((int)t.format); Object.DestroyImmediate(t); }
    static void Add(CubemapArray t) { Put(t); n.Add((int)t.format); n.Add(t.cubemapCount); Object.DestroyImmediate(t); }
    static void Add(Texture2DArray t) { Put(t); n.Add((int)t.format); n.Add(t.depth); Object.DestroyImmediate(t); }
    static void Add(Texture3D t) { Put(t); n.Add((int)t.format); n.Add(t.depth); Object.DestroyImmediate(t); }
    static void Add(RenderTexture t) {
        Put(t); n.Add((int)t.format); n.Add(t.depth); n.Add((int)t.depthStencilFormat); n.Add(t.sRGB ? 1 : 0); n.Add(t.antiAliasing); n.Add((int)t.memorylessMode); n.Add((int)t.vrUsage); n.Add(t.useDynamicScale ? 1 : 0);
        RenderTexture.ReleaseTemporary(t);
    }
    static void Add(RenderTextureDescriptor d) {
        n.Add(d.width); n.Add(d.height); n.Add((int)d.colorFormat); n.Add((int)d.graphicsFormat); n.Add((int)d.depthStencilFormat); n.Add(d.depthBufferBits); n.Add(d.mipCount); n.Add(d.sRGB ? 1 : 0); n.Add(d.msaaSamples); n.Add(d.volumeDepth); n.Add((int)d.dimension);
    }

    // Unity gives a span, which an iterator cannot hold.
    static void Outline() {
        var texture = new Texture2D(4, 4);
        var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.zero, true);
        for (int i = 0; i < sprite.GetPhysicsOutlineCount(); i++) {
            var points = sprite.GetPhysicsOutline(i);
            n.Add(points.Length);
            foreach (var p in points) { n.Add(p.x); n.Add(p.y); }
        }
    }

    public static IEnumerator Run(Oracle o) {
        foreach (DefaultFormat d in new[] { DefaultFormat.LDR, DefaultFormat.HDR, DefaultFormat.DepthStencil, DefaultFormat.Shadow, DefaultFormat.Video }) n.Add((int)d);
        foreach (TextureCreationFlags f in new[] { TextureCreationFlags.None, TextureCreationFlags.MipChain, TextureCreationFlags.DontInitializePixels, TextureCreationFlags.Crunch, TextureCreationFlags.DontUploadUponCreate }) n.Add((int)f);
        n.Add((int)(TextureCreationFlags.MipChain | TextureCreationFlags.DontInitializePixels));
        var none = TextureCreationFlags.None;
        var chain = TextureCreationFlags.MipChain;
        var limit = new MipmapLimitDescriptor(false, "");
        var linear = GraphicsFormat.R8G8B8A8_UNorm;
        var srgb = GraphicsFormat.R8G8B8A8_SRGB;
        var half = GraphicsFormat.R16G16B16A16_SFloat;

        Add(new Texture2D(8, 4, DefaultFormat.LDR, none));
        Add(new Texture2D(8, 4, DefaultFormat.HDR, chain));
        Add(new Texture2D(8, 4, DefaultFormat.LDR, 3, chain));
        Add(new Texture2D(8, 4, DefaultFormat.HDR, 2, chain, limit));
        Add(new Texture2D(8, 4, linear, none));
        Add(new Texture2D(8, 4, half, chain));
        Add(new Texture2D(8, 4, srgb, 2, chain));
        Add(new Texture2D(8, 4, GraphicsFormat.R32_SFloat, 2, chain, limit));
        Add(new Texture2D(8, 4, TextureFormat.RGBA32, 3, true, true));
        Add(new Texture2D(8, 4, TextureFormat.RGBAHalf, 2, false, true, limit));
        Add(new Texture2D(8, 4, TextureFormat.RGBA32, true, false, true));

        Add(new Cubemap(8, DefaultFormat.LDR, none));
        Add(new Cubemap(8, DefaultFormat.HDR, chain, 2));
        Add(new Cubemap(8, linear, chain));
        Add(new Cubemap(8, half, chain, 3));
        Add(new Cubemap(8, TextureFormat.RGBA32, true, true));
        Add(new Cubemap(8, TextureFormat.RGBAHalf, 2, true));

        Add(new CubemapArray(8, 2, DefaultFormat.LDR, none));
        Add(new CubemapArray(8, 2, DefaultFormat.HDR, chain, 2));
        Add(new CubemapArray(8, 2, linear, chain));
        Add(new CubemapArray(8, 2, half, chain, 3));
        Add(new CubemapArray(8, 2, TextureFormat.RGBA32, 2, true, true));
        Add(new CubemapArray(8, 2, TextureFormat.RGBAHalf, true, false, true));

        Add(new Texture2DArray(8, 4, 3, DefaultFormat.LDR, none));
        Add(new Texture2DArray(8, 4, 3, DefaultFormat.HDR, chain, 2));
        Add(new Texture2DArray(8, 4, 3, DefaultFormat.LDR, chain, 2, limit));
        Add(new Texture2DArray(8, 4, 3, linear, chain));
        Add(new Texture2DArray(8, 4, 3, half, chain, 3));
        Add(new Texture2DArray(8, 4, 3, srgb, none, 1, limit));
        Add(new Texture2DArray(8, 4, 3, TextureFormat.RGBA32, 2, true, true, limit));
        Add(new Texture2DArray(8, 4, 3, TextureFormat.RGBAHalf, 3, false, true));
        Add(new Texture2DArray(8, 4, 3, TextureFormat.RGBA32, true, false, true));

        Add(new Texture3D(8, 4, 2, DefaultFormat.LDR, none));
        Add(new Texture3D(8, 4, 2, DefaultFormat.HDR, chain, 2));
        Add(new Texture3D(8, 4, 2, linear, chain));
        Add(new Texture3D(8, 4, 2, half, chain, 3));
        Add(new Texture3D(8, 4, 2, TextureFormat.RGBA32, true, true));

        Add(new RenderTexture(8, 4, 24, DefaultFormat.LDR));
        Add(new RenderTexture(8, 4, 0, DefaultFormat.HDR));
        Add(new RenderTexture(8, 4, 16, linear));
        Add(new RenderTexture(8, 4, 24, half, 2));
        Add(new RenderTexture(8, 4, linear, GraphicsFormat.D16_UNorm, 2));
        Add(new RenderTexture(8, 4, srgb, GraphicsFormat.D32_SFloat_S8_UInt));
        Add(new RenderTexture(8, 4, linear, GraphicsFormat.None));
        Add(new RenderTexture(8, 4, 16, RenderTextureFormat.ARGBHalf, 3));
        Add(RenderTexture.GetTemporary(8, 4, 24, linear, 4, RenderTextureMemoryless.None, VRTextureUsage.None, true));
        Add(RenderTexture.GetTemporary(8, 4, 16, half, 2, RenderTextureMemoryless.None, VRTextureUsage.None));
        Add(RenderTexture.GetTemporary(8, 4, 0, srgb, 1, RenderTextureMemoryless.None));
        Add(RenderTexture.GetTemporary(8, 4, 24, linear, 4));
        Add(RenderTexture.GetTemporary(8, 4, 16, half));

        Add(new RenderTextureDescriptor(8, 4, linear, 24));
        Add(new RenderTextureDescriptor(8, 4, half, 16, 3));
        Add(new RenderTextureDescriptor(8, 4, srgb, GraphicsFormat.D32_SFloat_S8_UInt));
        Add(new RenderTextureDescriptor(8, 4, linear, GraphicsFormat.D16_UNorm, 2));

        var rt = new RenderTexture(8, 4, 24);
        var other = new RenderTexture(8, 4, 24);
        var setup = new RenderTargetSetup(new[] { rt.colorBuffer, other.colorBuffer }, rt.depthBuffer, 2);
        n.Add(setup.color.Length); n.Add(setup.mipLevel); n.Add((int)setup.cubemapFace); n.Add(setup.depthSlice); n.Add(setup.colorLoad.Length); n.Add((int)setup.colorLoad[1]); n.Add((int)setup.colorStore[1]); n.Add((int)setup.depthLoad); n.Add((int)setup.depthStore);
        setup = new RenderTargetSetup(new[] { rt.colorBuffer }, rt.depthBuffer, 1, CubemapFace.NegativeX,
            new[] { RenderBufferLoadAction.DontCare }, new[] { RenderBufferStoreAction.DontCare }, RenderBufferLoadAction.Clear, RenderBufferStoreAction.DontCare);
        n.Add(setup.color.Length); n.Add(setup.mipLevel); n.Add((int)setup.cubemapFace); n.Add(setup.depthSlice); n.Add((int)setup.colorLoad[0]); n.Add((int)setup.colorStore[0]); n.Add((int)setup.depthLoad); n.Add((int)setup.depthStore);

        Outline();

        var reused = new Texture2D(4, 4);
        n.Add(reused.Reinitialize(16, 8, GraphicsFormat.R16G16B16A16_SFloat, true) ? 1 : 0);
        Add(reused);
        // The plain constructors, to compare the forms with createUninitialized against.
        Add(new Cubemap(8, TextureFormat.RGBA32, true));
        Add(new Texture3D(8, 4, 2, TextureFormat.RGBA32, true));
        Add(new CubemapArray(8, 2, TextureFormat.RGBA32, true));
        Add(new Texture2DArray(8, 4, 3, TextureFormat.RGBA32, true));
        o.Write("numbers", n);
        yield break;
    }
}
