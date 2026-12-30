using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Q = UnityEngine.QualitySettings;
public static class Profiles {
    static object[] Row() {
        return new object[] {
            (int)Q.anisotropicFiltering, Q.antiAliasing, Q.asyncUploadBufferSize, Q.asyncUploadPersistentBuffer, Q.asyncUploadTimeSlice,
            Q.billboardsFaceCameraPosition, Q.disableSwapChainPreTransform, Q.enableLODCrossFade, Q.globalTextureMipmapLimit, Q.lodBias,
            Q.maxQueuedFrames, Q.maximumLODLevel, Q.meshLodThreshold, Q.particleRaycastBudget, Q.pixelLightCount,
            Q.realtimeGICPUUsage, Q.realtimeReflectionProbes, Q.resolutionScalingFixedDPIFactor, Q.shadowCascades, Q.shadowDistance,
            Q.shadowNearPlaneOffset, (int)Q.shadowProjection, (int)Q.shadowResolution, (int)Q.shadowmaskMode, (int)Q.shadows,
            (int)Q.skinWeights, Q.softParticles, Q.softVegetation, Q.streamingMipmapsActive, Q.streamingMipmapsAddAllCameras,
            Q.streamingMipmapsMaxFileIORequests, Q.streamingMipmapsMaxLevelReduction, Q.streamingMipmapsMemoryBudget, Q.streamingMipmapsRenderersPerFrame, Q.terrainBasemapDistance,
            Q.terrainBillboardStart, Q.terrainDetailDensityScale, Q.terrainDetailDistance, Q.terrainFadeLength, Q.terrainMaxTrees,
            Q.terrainPixelError, (int)Q.terrainQualityOverrides, Q.terrainTreeDistance, Q.useLegacyDetailDistribution, Q.vSyncCount,
            Q.shadowCascade2Split, Q.shadowCascade4Split
        };
    }
    static void Set() {
        Q.anisotropicFiltering = AnisotropicFiltering.ForceEnable; Q.asyncUploadBufferSize = 7; Q.asyncUploadPersistentBuffer = false; Q.asyncUploadTimeSlice = 3;
        Q.billboardsFaceCameraPosition = true; Q.disableSwapChainPreTransform = true; Q.enableLODCrossFade = false; Q.globalTextureMipmapLimit = 2; Q.lodBias = 1.25f;
        Q.maxQueuedFrames = 3; Q.maximumLODLevel = 1; Q.meshLodThreshold = 2.5f; Q.particleRaycastBudget = 17; Q.pixelLightCount = 3;
        Q.realtimeGICPUUsage = 50; Q.realtimeReflectionProbes = false; Q.resolutionScalingFixedDPIFactor = 0.5f; Q.shadowCascades = 2; Q.shadowDistance = 33;
        Q.shadowNearPlaneOffset = 4; Q.shadowProjection = ShadowProjection.CloseFit; Q.shadowResolution = ShadowResolution.Low; Q.shadowmaskMode = ShadowmaskMode.Shadowmask; Q.shadows = ShadowQuality.HardOnly;
        Q.skinWeights = SkinWeights.OneBone; Q.softParticles = true; Q.softVegetation = false; Q.streamingMipmapsActive = true; Q.streamingMipmapsAddAllCameras = false;
        Q.streamingMipmapsMaxFileIORequests = 12; Q.streamingMipmapsMaxLevelReduction = 3; Q.streamingMipmapsMemoryBudget = 99; Q.streamingMipmapsRenderersPerFrame = 44; Q.terrainBasemapDistance = 11;
        Q.terrainBillboardStart = 12; Q.terrainDetailDensityScale = 0.5f; Q.terrainDetailDistance = 13; Q.terrainFadeLength = 14; Q.terrainMaxTrees = 15;
        Q.terrainPixelError = 16; Q.terrainQualityOverrides = TerrainQualityOverrides.PixelError; Q.terrainTreeDistance = 18; Q.useLegacyDetailDistribution = false; Q.vSyncCount = 0;
        Q.shadowCascade2Split = 0.4f; Q.shadowCascade4Split = new Vector3(0.1f, 0.3f, 0.5f); Q.antiAliasing = 4;
    }
    public static IEnumerator Run(Oracle o) {
        var start = Q.GetQualityLevel();
        o.Write("start", start);
        for (var i = 0; i < Q.count; i++) { Q.SetQualityLevel(i); o.Write("level" + i, Row()); }
        // A change belongs to the level. It is still there after a switch away and back.
        Q.SetQualityLevel(4);
        var changes = new List<int>();
        var renames = new List<string>();
        System.Action<int, int> changed = (a, b) => { changes.Add(a); changes.Add(b); };
        Q.activeQualityLevelChanged += changed;
        Set();
        o.Write("set", Row());
        Q.SetQualityLevel(1);
        o.Write("other", Row());
        Q.SetQualityLevel(4);
        o.Write("back", Row());
        Q.SetQualityLevel(4);
        Q.IncreaseLevel(); Q.DecreaseLevel(); Q.SetQualityLevel(99); Q.SetQualityLevel(-3); Q.SetQualityLevel(start);
        Q.activeQualityLevelChanged -= changed;
        o.Write("changes", changes);
        var seen = new List<string>();
        var levels = new List<int>();
        Q.SetQualityLevel(2);
        Q.ForEach(() => seen.Add(Q.names[Q.GetQualityLevel()]));
        o.Write("forEach", seen);
        Q.ForEach((i, n) => { levels.Add(i); levels.Add(Q.GetQualityLevel()); seen.Add(n); });
        o.Write("forEachIndex", levels);
        o.Write("after", Q.GetQualityLevel());
        Q.SetQualityLevel(start);
        o.Write("platformStandalone", Q.GetActiveQualityLevelsForPlatform("Standalone"));
        o.Write("platformWeb", Q.GetActiveQualityLevelsForPlatform("WebGL"));
        o.Write("platformCounts", Q.GetActiveQualityLevelsForPlatformCount("Standalone"), Q.GetActiveQualityLevelsForPlatformCount("WebGL"), Q.IsPlatformIncluded("Standalone", 0), Q.IsPlatformIncluded("WebGL", 5));
        yield break;
    }
}

public static class Ranges {
    public static IEnumerator Run(Oracle o) {
        Q.SetQualityLevel(5);
        var cascades = new List<int>();
        foreach (var v in new[] { 0, 1, 2, 3, 4, 8, -1 }) { Q.shadowCascades = v; cascades.Add(Q.shadowCascades); }
        o.Write("cascades", cascades);
        Q.shadowDistance = -5; Q.lodBias = -1; Q.pixelLightCount = -1; Q.vSyncCount = 9; Q.maximumLODLevel = -1; Q.globalTextureMipmapLimit = -2;
        o.Write("negative", Q.shadowDistance, Q.lodBias, Q.pixelLightCount, Q.vSyncCount, Q.maximumLODLevel, Q.globalTextureMipmapLimit);
        var aa = new List<int>();
        foreach (var v in new[] { 0, 1, 2, 3, 4, 8, 16 }) { Q.antiAliasing = v; aa.Add(Q.antiAliasing); }
        o.Write("antiAliasing", aa);
        Q.shadowCascades = 4; Q.shadowDistance = 150; Q.lodBias = 2; Q.pixelLightCount = 4; Q.vSyncCount = 1; Q.maximumLODLevel = 0; Q.globalTextureMipmapLimit = 0; Q.antiAliasing = 2;
        yield break;
    }
}
