// Generated from the public names in api/unity/api.json.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
public static class Enums {
    public static IEnumerator Run(Oracle o) {
        o.Write("#enum", 0);
        Put<AnisotropicFiltering>(o, "AnisotropicFiltering", "Disable", "Enable", "ForceEnable");
        Put<CubemapFace>(o, "CubemapFace", "NegativeX", "NegativeY", "NegativeZ", "PositiveX", "PositiveY", "PositiveZ", "Unknown");
        Put<FilterMode>(o, "FilterMode", "Bilinear", "Point", "Trilinear");
        Put<NPOTSupport>(o, "NPOTSupport", "Full", "Restricted");
        Put<CopyTextureSupport>(o, "Rendering.CopyTextureSupport", "Basic", "Copy3D", "DifferentTypes", "None", "RTToTexture", "TextureToRT");
        Put<TextureDimension>(o, "Rendering.TextureDimension", "Any", "Cube", "CubeArray", "None", "Tex2D", "Tex2DArray", "Tex3D", "Unknown");
        Put<RenderTextureCreationFlags>(o, "RenderTextureCreationFlags", "AllowVerticalFlip", "AutoGenerateMips", "BindMS", "CreatedFromScript", "DynamicallyScalable", "DynamicallyScalableExplicit", "EnableRandomWrite", "EyeTexture", "MipMap", "NoResolvedColorSurface", "SRGB", "ShadingRate");
        Put<RenderTextureFormat>(o, "RenderTextureFormat", "ARGB1555", "ARGB2101010", "ARGB32", "ARGB4444", "ARGB64", "ARGBFloat", "ARGBHalf", "ARGBInt", "BGR101010_XR", "BGRA10101010_XR", "BGRA32", "Default", "DefaultHDR", "Depth", "R16", "R8", "RFloat", "RG16", "RG32", "RGB111110Float", "RGB565", "RGBAUShort", "RGFloat", "RGHalf", "RGInt", "RHalf", "RInt", "Shadowmap");
        Put<RenderTextureMemoryless>(o, "RenderTextureMemoryless", "Color", "Depth", "MSAA", "None");
        Put<RenderTextureReadWrite>(o, "RenderTextureReadWrite", "Default", "Linear", "sRGB");
        Put<SpriteAlignment>(o, "SpriteAlignment", "BottomCenter", "BottomLeft", "BottomRight", "Center", "Custom", "LeftCenter", "RightCenter", "TopCenter", "TopLeft", "TopRight");
        Put<SpriteDrawMode>(o, "SpriteDrawMode", "Simple", "Sliced", "Tiled");
        Put<SpriteMaskInteraction>(o, "SpriteMaskInteraction", "None", "VisibleInsideMask", "VisibleOutsideMask");
        Put<SpriteMeshType>(o, "SpriteMeshType", "FullRect", "Tight");
        Put<SpritePackingMode>(o, "SpritePackingMode", "Rectangle", "Tight");
        Put<SpritePackingRotation>(o, "SpritePackingRotation", "Any", "FlipHorizontal", "FlipVertical", "None", "Rotate180");
        Put<SpriteSortPoint>(o, "SpriteSortPoint", "Center", "Pivot");
        Put<SpriteTileMode>(o, "SpriteTileMode", "Adaptive", "Continuous");
        Put<TextureFormat>(o, "TextureFormat", "ARGB32", "ARGB4444", "ASTC_10x10", "ASTC_12x12", "ASTC_4x4", "ASTC_5x5", "ASTC_6x6", "ASTC_8x8", "ASTC_HDR_10x10", "ASTC_HDR_12x12", "ASTC_HDR_4x4", "ASTC_HDR_5x5", "ASTC_HDR_6x6", "ASTC_HDR_8x8", "Alpha8", "BC4", "BC5", "BC6H", "BC7", "BGRA32", "DXT1", "DXT1Crunched", "DXT5", "DXT5Crunched", "EAC_R", "EAC_RG", "EAC_RG_SIGNED", "EAC_R_SIGNED", "ETC2_RGB", "ETC2_RGBA1", "ETC2_RGBA8", "ETC2_RGBA8Crunched", "ETC_RGB4", "ETC_RGB4Crunched", "R16", "R16_SIGNED", "R8", "R8_SIGNED", "RFloat", "RG16", "RG16_SIGNED", "RG32", "RG32_SIGNED", "RGB24", "RGB24_SIGNED", "RGB48", "RGB48_SIGNED", "RGB565", "RGB9e5Float", "RGBA32", "RGBA32_SIGNED", "RGBA4444", "RGBA64", "RGBA64_SIGNED", "RGBAFloat", "RGBAHalf", "RGFloat", "RGHalf", "RHalf", "YUY2");
        Put<TextureWrapMode>(o, "TextureWrapMode", "Clamp", "Mirror", "MirrorOnce", "Repeat");
        Put<VRTextureUsage>(o, "VRTextureUsage", "DeviceSpecific", "None", "OneEye", "TwoEyes");
        yield break;
    }
    static void Put<T>(Oracle o, string key, params string[] names) {
        var values = new List<int>();
        foreach (var n in names) values.Add((int)Convert.ToInt64(Enum.Parse(typeof(T), n)));
        o.Write(key, values);
    }
}
