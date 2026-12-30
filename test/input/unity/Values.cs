// tools/oracle/run test/input/unity test/golden/input   The numbers of the enums, the value types and the messages of the
// wrong calls. test/input.mjs compares each with the engine.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Values {
    static string Message(Action call) {
        try { call(); } catch (Exception e) { return e.Message.Split('\n')[0]; }
        return "no error";
    }

    public static IEnumerator Run(Oracle o) {
        var enums = new[] { typeof(ApplicationInstallMode), typeof(ApplicationMemoryUsage), typeof(ApplicationSandboxType), typeof(BatteryStatus),
            typeof(CursorLockMode), typeof(CursorMode), typeof(DeviceOrientation), typeof(DeviceType), typeof(EventModifiers), typeof(FullScreenMode),
            typeof(IMECompositionMode), typeof(KeyCode), typeof(LocationServiceStatus), typeof(NetworkReachability), typeof(OperatingSystemFamily),
            typeof(PenEventType), typeof(PenStatus), typeof(RuntimePlatform), typeof(ScreenOrientation), typeof(SystemLanguage), typeof(ThreadPriority),
            typeof(TouchPhase), typeof(TouchType), typeof(UserAuthorization), typeof(HDRDisplaySupportFlags), typeof(UnityEngine.Rendering.RenderingThreadingMode),
            typeof(UnityEngine.Experimental.Rendering.DefaultFormat), typeof(UnityEngine.Experimental.Rendering.GraphicsFormatUsage) };
        foreach (var type in enums)
            o.Write("enum " + type.Name, Enum.GetNames(type).Select(n => (object)(n + "=" + Convert.ToInt64(Enum.Parse(type, n)))).ToArray());

        var rates = new[] { new RefreshRate { numerator = 60, denominator = 1 }, new RefreshRate { numerator = 120, denominator = 2 },
            new RefreshRate { numerator = 60000, denominator = 1001 }, new RefreshRate() };
        var numbers = new List<object>();
        foreach (var a in rates) {
            numbers.Add(a.numerator); numbers.Add(a.denominator); numbers.Add((float)a.value);
            foreach (var b in rates) { numbers.Add(a.CompareTo(b)); numbers.Add(a.Equals(b)); numbers.Add(a == b); numbers.Add(a != b); }
        }
        o.Write("RefreshRate", numbers.ToArray());

        var sizes = new[] { new Resolution { width = 640, height = 480, refreshRateRatio = rates[0] }, new Resolution { width = 640, height = 480, refreshRateRatio = rates[1] },
            new Resolution { width = 800, height = 480, refreshRateRatio = rates[0] }, new Resolution { width = 640, height = 480, refreshRateRatio = rates[2] } };
        numbers = new List<object>();
        foreach (var a in sizes) {
            numbers.Add(a.width); numbers.Add(a.height); numbers.Add(a.refreshRateRatio.numerator);
            foreach (var b in sizes) { numbers.Add(a.Equals(b)); numbers.Add(a == b); numbers.Add(a != b); }
        }
        o.Write("Resolution", numbers.ToArray());

        var one = new DisplayInfo { width = 1280, height = 720, refreshRate = rates[0], workArea = new RectInt(1, 2, 3, 4), name = "screen", physicalDpi = 96 };
        var same = one;
        var other = one; other.name = "other";
        o.Write("DisplayInfo", one.width, one.height, one.refreshRate.numerator, one.workArea.width, one.name, one.physicalDpi,
            new DisplayInfo().width, one.Equals(same), one.Equals(other));

        var t = new Touch { fingerId = 2, position = new Vector2(1, 2), rawPosition = new Vector2(3, 4), deltaPosition = new Vector2(5, 6), deltaTime = 0.5f,
            tapCount = 2, phase = TouchPhase.Moved, type = TouchType.Stylus, pressure = 0.5f, maximumPossiblePressure = 1, radius = 3, radiusVariance = 1,
            altitudeAngle = 0.25f, azimuthAngle = 0.75f };
        o.Write("Touch", t.fingerId, t.position.x, t.position.y, t.rawPosition.x, t.rawPosition.y, t.deltaPosition.x, t.deltaPosition.y, t.deltaTime,
            t.tapCount, (int)t.phase, (int)t.type, t.pressure, t.maximumPossiblePressure, t.radius, t.radiusVariance, t.altitudeAngle, t.azimuthAngle);

        var pen = new PenData { position = new Vector2(1, 2), tilt = new Vector2(3, 4), deltaPos = new Vector2(5, 6), pressure = 0.5f, twist = 0.25f,
            penStatus = PenStatus.Contact, contactType = PenEventType.PenDown };
        o.Write("PenData", pen.position.x, pen.position.y, pen.tilt.x, pen.tilt.y, pen.deltaPos.x, pen.deltaPos.y, pen.pressure, pen.twist,
            (int)pen.penStatus, (int)pen.contactType);

        var a0 = new AccelerationEvent();
        var l = new LocationInfo();
        o.Write("readonly", a0.acceleration.x, a0.deltaTime, l.latitude, l.longitude, l.altitude, l.horizontalAccuracy, l.verticalAccuracy, (float)l.timestamp,
            (int)new ApplicationMemoryUsageChange(ApplicationMemoryUsage.High).memoryUsage);

        // SystemInfo: the Editor gives these on the card of this PC. test/input.mjs names each difference.
        Func<object, long> number = v => v is bool b ? (b ? 1 : 0) : Convert.ToInt64(v);
        var info = new[] { "maxTextureSize", "maxCubemapSize", "maxTexture3DSize", "maxTextureArraySlices", "maxAnisotropyLevel", "maxConstantBufferSize", "constantBufferOffsetAlignment", "maxGraphicsBufferSize", "maxComputeWorkGroupSize", "maxComputeWorkGroupSizeX", "maxComputeWorkGroupSizeY", "maxComputeWorkGroupSizeZ", "maxComputeBufferInputsCompute", "maxComputeBufferInputsFragment", "maxComputeBufferInputsVertex", "maxComputeBufferInputsGeometry", "maxComputeBufferInputsHull", "maxComputeBufferInputsDomain", "supportedRenderTargetCount", "supportedRandomWriteTargetCount", "maxDrawIndirectCount", "supportsMultisampledTextures", "supportsTextureWrapMirrorOnce", "batteryLevel", "batteryStatus", "copyTextureSupport", "renderingThreadingMode", "hdrDisplaySupportFlags", "supports32bitsIndexBuffer", "supportsAnisotropicFilter", "supportsRendering", "supportsMultisampleAutoResolve", "hasDynamicUniformArrayIndexingInFragmentShaders", "hasMipMaxLevel", "usesLoadStoreActions", "graphicsMultiThreaded", "usesReversedZBuffer", "supports3DRenderTextures", "supportsAsyncCompute", "supportsAsyncGPUReadback", "supportsBackbufferInMultipleRenderTargets", "supportsCompressed3DTextures", "supportsConservativeRaster", "supportsCubemapArrayTextures", "supportsDepthAttachmentAsInputAttachment", "supportsDepthFetchInRenderPass", "supportsDynamicResolution", "supportsGeometryShaders", "supportsGraphicsFence", "supportsHardwareQuadTopology", "supportsIndirectArgumentsBuffer", "supportsIndirectDispatchRays", "supportsInlineRayTracing", "supportsMipStreaming", "supportsMotionVectors", "supportsMultiDrawIndirect", "supportsMultiDrawIndirectCountBuffer", "supportsMultisampleResolveDepth", "supportsMultisampleResolveStencil", "supportsMultisampled2DArrayTextures", "supportsMultisampledBackBuffer", "supportsMultisampledShaderResolve", "supportsParallelPSOCreation", "supportsRawShadowDepthSampling", "supportsRayTracing", "supportsRayTracingShaders", "supportsRenderTargetArrayIndexFromVertexShader", "supportsSeparatedRenderTargetsBlend", "supportsSetConstantBuffer", "supportsSparseTextures", "supportsStoreAndResolveAction", "supportsTessellationShaders", "supportsVariableRateShading" }
            .Select(n => n + "=" + number(typeof(SystemInfo).GetProperty(n).GetValue(null))).ToList();
        foreach (var f in new[] { 1, 63, 2, 5, 7, 9, 62, 15, 3, 4, 14, 19, 18, 16, 17, 20, 10, 26, 12, 27, 13, 28, 73, 45, 48, 25, 24, 22 }) info.Add($"SupportsTextureFormat({f})={number(SystemInfo.SupportsTextureFormat((TextureFormat)f))}");
        foreach (var f in new[] { 7, 9, 0, 2, 11, 16, 14, 1, 3 }) {
            var format = (RenderTextureFormat)f;
            info.Add($"SupportsRenderTextureFormat({f})={number(SystemInfo.SupportsRenderTextureFormat(format))}");
            info.Add($"SupportsBlendingOnRenderTextureFormat({f})={number(SystemInfo.SupportsBlendingOnRenderTextureFormat(format))}");
            info.Add($"SupportsRandomWriteOnRenderTextureFormat({f})={number(SystemInfo.SupportsRandomWriteOnRenderTextureFormat(format))}");
        }
        foreach (var f in new[] { 0, 4, 5, 8, 48, 49, 52 }) {
            var format = (UnityEngine.Experimental.Rendering.GraphicsFormat)f;
            foreach (var u in new[] { 1, 2, 16, 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192 }) {
                var usage = (UnityEngine.Experimental.Rendering.GraphicsFormatUsage)u;
                info.Add($"IsFormatSupported({f},{u})={number(SystemInfo.IsFormatSupported(format, usage))}");
                info.Add($"GetCompatibleFormat({f},{u})={number(SystemInfo.GetCompatibleFormat(format, usage))}");
            }
            info.Add($"SupportsTypedUAVShaderLoadStoreOnGraphicsFormat({f})={number(SystemInfo.SupportsTypedUAVShaderLoadStoreOnGraphicsFormat(format, true))}");
        }
        for (var d = 0; d < 5; d++) info.Add($"GetGraphicsFormat({d})={number(SystemInfo.GetGraphicsFormat((UnityEngine.Experimental.Rendering.DefaultFormat)d))}");
        foreach (var n in new[] { 1, 2, 4, 8 })
            info.Add($"GetRenderTextureSupportedMSAASampleCount({n})={number(SystemInfo.GetRenderTextureSupportedMSAASampleCount(new RenderTextureDescriptor(16, 16) { msaaSamples = n }))}");
        for (var f = 0; f < 12; f++)
            for (var d = 1; d <= 4; d++)
                info.Add($"SupportsVertexAttributeFormat({f},{d})={number(SystemInfo.SupportsVertexAttributeFormat((UnityEngine.Rendering.VertexAttributeFormat)f, d))}");
        o.Write("SystemInfo", info.ToArray<object>());
        yield return null;
        o.Write("errors", Message(() => Input.GetKey("nope")), Message(() => Input.GetMouseButton(7)), Message(() => Input.GetTouch(0)),
            Message(() => Input.GetPenEvent(0)), Message(() => Input.GetAccelerationEvent(0)), Message(() => Application.IsPlaying(null)));
    }
}
