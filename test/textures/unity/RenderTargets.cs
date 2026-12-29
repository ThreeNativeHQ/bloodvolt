using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class RenderTargets {
    static void Meta(Oracle o, string key, RenderTexture r) {
        o.Write(key, r.width, r.height, r.depth, r.antiAliasing, (int)r.format, r.sRGB, r.useMipMap, r.autoGenerateMips, (int)r.dimension, r.volumeDepth,
            r.useDynamicScale, r.useDynamicScaleExplicit, r.isPowerOfTwo, (int)r.filterMode, (int)r.wrapMode, r.anisoLevel, r.mipmapCount,
            (int)r.graphicsFormat, (int)r.depthStencilFormat, (int)r.stencilFormat, (int)r.memorylessMode, (int)r.vrUsage, r.bindTextureMS,
            r.enableRandomWrite, r.enableShadingRate, r.isDataSRGB, r.isReadable, r.texelSize, r.IsCreated());
    }
    static void Desc(Oracle o, string key, RenderTextureDescriptor d) {
        o.Write(key, d.width, d.height, d.volumeDepth, d.msaaSamples, d.mipCount, (int)d.colorFormat, (int)d.graphicsFormat, (int)d.depthStencilFormat,
            d.depthBufferBits, d.sRGB, (int)d.dimension, (int)d.flags, (int)d.memoryless, (int)d.vrUsage, (int)d.shadowSamplingMode, (int)d.stencilFormat,
            d.useMipMap, d.autoGenerateMips, d.enableRandomWrite, d.bindMS, d.useDynamicScale, d.useDynamicScaleExplicit, d.enableShadingRate);
    }

    public static IEnumerator Run(Oracle o) {
        o.Write("#rt", 0);
        var a = new RenderTexture(64, 32, 24);
        Meta(o, "a", a);
        o.Write("create", a.Create(), a.IsCreated());
        a.Release();
        o.Write("released", a.IsCreated());
        Meta(o, "b", new RenderTexture(100, 50, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear));
        Meta(o, "c", new RenderTexture(8, 8, 16, RenderTextureFormat.ARGBHalf));
        Meta(o, "d", new RenderTexture(16, 16, 32, RenderTextureFormat.ARGBFloat, 0));
        Meta(o, "e", new RenderTexture(16, 16, 24, RenderTextureFormat.Depth));
        Meta(o, "f", new RenderTexture(32, 16, 24, RenderTextureFormat.Default, RenderTextureReadWrite.sRGB));
        Meta(o, "g", new RenderTexture(32, 16, 0, RenderTextureFormat.R8));
        Meta(o, "h", new RenderTexture(32, 32, 0, RenderTextureFormat.RFloat, 3));
        Meta(o, "copy", new RenderTexture(a));
        var m = new RenderTexture(64, 64, 24) { useMipMap = true, antiAliasing = 4, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, anisoLevel = 2 };
        Meta(o, "set", m);
        m.width = 16; m.height = 8; m.depth = 0; m.format = RenderTextureFormat.ARGBHalf; m.volumeDepth = 3; m.dimension = TextureDimension.Tex2DArray; m.autoGenerateMips = false;
        Meta(o, "set2", m);

        Desc(o, "desc0", new RenderTextureDescriptor(20, 10));
        Desc(o, "desc1", new RenderTextureDescriptor(20, 10, RenderTextureFormat.ARGB32));
        Desc(o, "desc2", new RenderTextureDescriptor(20, 10, RenderTextureFormat.ARGBHalf, 24));
        Desc(o, "desc3", new RenderTextureDescriptor(20, 10, RenderTextureFormat.Depth, 16, 3));
        Desc(o, "desc4", new RenderTextureDescriptor(20, 10, RenderTextureFormat.Default, 32, 2, RenderTextureReadWrite.Linear));
        Desc(o, "descA", a.descriptor);
        Desc(o, "descM", m.descriptor);
        var dd = new RenderTextureDescriptor(4, 6) { colorFormat = RenderTextureFormat.ARGBFloat, sRGB = true, useMipMap = true, autoGenerateMips = false,
            msaaSamples = 2, volumeDepth = 2, dimension = TextureDimension.Cube, depthBufferBits = 16, enableRandomWrite = true, bindMS = true, mipCount = 2 };
        Desc(o, "descSet", dd);
        var fromDesc = new RenderTexture(dd);
        Meta(o, "fromDesc", fromDesc);

        var t = RenderTexture.GetTemporary(32, 16, 24);
        Meta(o, "temp", t);
        var t2 = RenderTexture.GetTemporary(32, 16, 24);
        o.Write("temp.distinct", t == t2);
        RenderTexture.ReleaseTemporary(t);
        var t3 = RenderTexture.GetTemporary(32, 16, 24);
        o.Write("temp.reused", t3 == t, t3 == t2);
        RenderTexture.ReleaseTemporary(t3); RenderTexture.ReleaseTemporary(t2);
        var t4 = RenderTexture.GetTemporary(32, 16, 0);
        o.Write("temp.other", t4 == t3, t4 == t2);
        RenderTexture.ReleaseTemporary(t4);
        var t5 = RenderTexture.GetTemporary(new RenderTextureDescriptor(12, 6, RenderTextureFormat.ARGBHalf, 0));
        Meta(o, "temp.desc", t5);
        RenderTexture.ReleaseTemporary(t5);
        var t6 = RenderTexture.GetTemporary(8, 8, 16, RenderTextureFormat.R8, RenderTextureReadWrite.Linear, 4);
        Meta(o, "temp.full", t6);
        RenderTexture.ReleaseTemporary(t6);

        o.Write("active0", RenderTexture.active == null);
        RenderTexture.active = a;
        o.Write("active1", RenderTexture.active == a, a.IsCreated());
        RenderTexture.active = null;
        o.Write("active2", RenderTexture.active == null);
        o.Write("stencil", RenderTexture.SupportsStencil(a), RenderTexture.SupportsStencil(new RenderTexture(4, 4, 0)),
            RenderTexture.SupportsStencil(new RenderTexture(4, 4, 16)), RenderTexture.SupportsStencil(new RenderTexture(4, 4, 32)));
        a.DiscardContents(); a.DiscardContents(true, false); a.GenerateMips(); a.ResolveAntiAliasedSurface(); a.ApplyDynamicScale();
        o.Write("discard", a.IsCreated());

        var setup = new RenderTargetSetup();
        o.Write("setup.empty", setup.mipLevel, (int)setup.cubemapFace, setup.depthSlice, setup.color == null, (int)setup.depthLoad, (int)setup.depthStore);
        var one = new RenderTargetSetup(a.colorBuffer, a.depthBuffer);
        o.Write("setup.two", one.mipLevel, (int)one.cubemapFace, one.depthSlice, one.color.Length, (int)one.colorLoad[0], (int)one.colorStore[0], (int)one.depthLoad, (int)one.depthStore);
        var all = new RenderTargetSetup(new[] { a.colorBuffer }, a.depthBuffer, 2, CubemapFace.PositiveY);
        o.Write("setup.four", all.mipLevel, (int)all.cubemapFace, all.depthSlice, all.color.Length, (int)all.colorLoad[0], (int)all.colorStore[0], (int)all.depthLoad, (int)all.depthStore);
        var list = new RenderTargetSetup(new[] { a.colorBuffer }, a.depthBuffer);
        o.Write("setup.list", list.mipLevel, (int)list.cubemapFace, list.depthSlice, list.color.Length, (int)list.colorLoad[0], (int)list.colorStore[0], (int)list.depthLoad, (int)list.depthStore);
        var deep = new RenderTargetSetup(a.colorBuffer, a.depthBuffer, 1, CubemapFace.PositiveX, 2);
        o.Write("setup.deep", deep.mipLevel, (int)deep.cubemapFace, deep.depthSlice, deep.color.Length, (int)deep.colorLoad[0], (int)deep.colorStore[0], (int)deep.depthLoad, (int)deep.depthStore);
        yield break;
    }
}
