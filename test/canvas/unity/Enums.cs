// Generated from the public names in api/unity/api.json.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public static class Enums {
    public static IEnumerator Run(Oracle o) {
        o.Write("#enum", 0);
        Put<RectTransform.Axis>(o, "RectTransform.Axis", "Horizontal", "Vertical");
        Put<RectTransform.Edge>(o, "RectTransform.Edge", "Bottom", "Left", "Right", "Top");
        Put<RectTransform.FitResult>(o, "RectTransform.FitResult", "AlreadyInside", "FailInvalidSizeTarget", "FailLargerThanTarget", "FailNotCoplanar", "FailZRotationMismatch", "Success");
        Put<SpriteMaskInteraction>(o, "SpriteMaskInteraction", "None", "VisibleInsideMask", "VisibleOutsideMask");
        Put<SpriteMask.MaskSource>(o, "SpriteMask.MaskSource", "Sprite", "SupportedRenderers");
        Put<FontStyle>(o, "FontStyle", "Bold", "BoldAndItalic", "Italic", "Normal");
        Put<HorizontalWrapMode>(o, "HorizontalWrapMode", "Overflow", "Wrap");
        Put<TextAlignment>(o, "TextAlignment", "Center", "Left", "Right");
        Put<TextAnchor>(o, "TextAnchor", "LowerCenter", "LowerLeft", "LowerRight", "MiddleCenter", "MiddleLeft", "MiddleRight", "UpperCenter", "UpperLeft", "UpperRight");
        Put<TextGeneratorType>(o, "TextGeneratorType", "Advanced", "Standard");
        Put<VerticalWrapMode>(o, "VerticalWrapMode", "Overflow", "Truncate");
        Put<AdditionalCanvasShaderChannels>(o, "AdditionalCanvasShaderChannels", "None", "Normal", "Tangent", "TexCoord1", "TexCoord2", "TexCoord3");
        Put<Canvas.BatchingInterval>(o, "Canvas.BatchingInterval", "AlwaysUpdate", "GatedByRendering");
        Put<RenderMode>(o, "RenderMode", "ScreenSpaceCamera", "ScreenSpaceOverlay", "WorldSpace");
        Put<StandaloneRenderResize>(o, "StandaloneRenderResize", "Disabled", "Enabled");
        Put<UISystemProfilerApi.SampleType>(o, "UISystemProfilerApi.SampleType", "Layout", "Render");
        yield break;
    }
    static void Put<T>(Oracle o, string key, params string[] names) {
        var values = new List<int>();
        foreach (var n in names) values.Add(Convert.ToInt32(Enum.Parse(typeof(T), n)));
        o.Write(key, values);
    }
}
