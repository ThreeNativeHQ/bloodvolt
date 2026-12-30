using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The command buffers of a light: the list, and the light on a floor inside a shadow. test/light-events/app/ does the same.
public static class LightEvents {
    static readonly LightEvent[] Events = { LightEvent.BeforeShadowMap, LightEvent.AfterShadowMap, LightEvent.BeforeScreenspaceMask,
        LightEvent.AfterScreenspaceMask, LightEvent.BeforeShadowMapPass, LightEvent.AfterShadowMapPass };

    static int Count(Light light) {
        int n = 0;
        foreach (var e in Events) n += light.GetCommandBuffers(e).Length;
        return n;
    }
    // The red byte of the floor in the shadow of the box, and beside it.
    static string Look(Camera camera) {
        var target = new RenderTexture(64, 64, 24);
        camera.targetTexture = target;
        camera.Render();
        camera.targetTexture = null;
        RenderTexture.active = target;
        var image = new Texture2D(64, 64, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var at = (Color32)image.GetPixel(44, 32);
        var beside = (Color32)image.GetPixel(8, 8);
        return at.r + " " + beside.r;
    }
    public static IEnumerator Run(Oracle o) {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 40;
        var camera = new GameObject("Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0, 10, 0);
        camera.transform.rotation = Quaternion.Euler(90, 0, 0);
        camera.orthographic = true;
        camera.orthographicSize = 4;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        var matte = new Material(Shader.Find("Standard"));
        matte.color = new Color(0.8f, 0.8f, 0.8f, 1);
        matte.SetFloat("_Glossiness", 0);
        GameObject.CreatePrimitive(PrimitiveType.Plane).GetComponent<MeshRenderer>().sharedMaterial = matte;
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.GetComponent<MeshRenderer>().sharedMaterial = matte;
        box.transform.position = new Vector3(0, 1.5f, 0);
        var light = new GameObject("Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Hard;
        light.transform.rotation = Quaternion.Euler(45, 90, 0);

        var buffer = new CommandBuffer { name = "clear" };
        buffer.ClearRenderTarget(true, false, Color.black);
        var other = new CommandBuffer { name = "other" };
        yield return null;
        o.Write("none", Look(camera));
        foreach (var e in Events) {
            light.AddCommandBuffer(e, buffer);
            yield return null;
            o.Write(e.ToString(), Look(camera));
            light.RemoveCommandBuffer(e, buffer);
        }
        yield return null;
        o.Write("removed", Look(camera));
        // The pass mask: a directional light draws none of the passes of a point light.
        light.AddCommandBuffer(LightEvent.AfterShadowMapPass, buffer, ShadowMapPass.Pointlight);
        yield return null;
        o.Write("mask.point", Look(camera));
        light.RemoveAllCommandBuffers();
        light.AddCommandBuffer(LightEvent.AfterShadowMapPass, buffer, ShadowMapPass.Directional);
        yield return null;
        o.Write("mask.directional", Look(camera));
        light.RemoveAllCommandBuffers();

        light.AddCommandBuffer(LightEvent.AfterShadowMap, buffer, ShadowMapPass.Pointlight);
        yield return null;
        o.Write("mask.map", Look(camera));
        light.RemoveAllCommandBuffers();
        // A buffer that clears the color only, and one that changes after it is added.
        var later = new CommandBuffer { name = "later" };
        later.ClearRenderTarget(false, true, Color.white);
        light.AddCommandBuffer(LightEvent.AfterShadowMap, later);
        yield return null;
        o.Write("color.map", Look(camera));
        light.RemoveAllCommandBuffers();
        light.AddCommandBuffer(LightEvent.AfterScreenspaceMask, later);
        yield return null;
        o.Write("color.screen", Look(camera));
        light.RemoveAllCommandBuffers();
        light.AddCommandBuffer(LightEvent.AfterShadowMap, later);
        later.ClearRenderTarget(true, false, Color.black);
        yield return null;
        o.Write("changed", Look(camera));
        light.RemoveAllCommandBuffers();

        var counts = new List<int>();
        light.AddCommandBuffer(LightEvent.AfterShadowMap, other);
        light.AddCommandBuffer(LightEvent.AfterShadowMap, other);
        light.AddCommandBuffer(LightEvent.AfterShadowMap, buffer);
        light.AddCommandBuffer(LightEvent.BeforeShadowMap, other);
        counts.Add(light.GetCommandBuffers(LightEvent.AfterShadowMap).Length);
        counts.Add(light.commandBufferCount);
        o.Write("names", new List<string> { light.GetCommandBuffers(LightEvent.AfterShadowMap)[0].name,
            light.GetCommandBuffers(LightEvent.AfterShadowMap)[2].name });
        light.RemoveCommandBuffer(LightEvent.AfterShadowMap, other);
        counts.Add(light.GetCommandBuffers(LightEvent.AfterShadowMap).Length);
        counts.Add(Count(light));
        light.RemoveCommandBuffers(LightEvent.AfterShadowMap);
        counts.Add(light.GetCommandBuffers(LightEvent.AfterShadowMap).Length);
        counts.Add(Count(light));
        light.RemoveAllCommandBuffers();
        counts.Add(Count(light));
        light.AddCommandBufferAsync(LightEvent.AfterShadowMap, other, ComputeQueueType.Background);
        counts.Add(Count(light));
        light.AddCommandBufferAsync(LightEvent.AfterShadowMap, other, ShadowMapPass.All, ComputeQueueType.Default);
        counts.Add(Count(light));
        o.Write("counts", counts);
        light.RemoveAllCommandBuffers();
        light.AddCommandBufferAsync(LightEvent.AfterShadowMap, buffer, ComputeQueueType.Default);
        o.Write("async.clear", Count(light));
        yield return null;
        o.Write("async.look", Look(camera));
        light.RemoveAllCommandBuffers();
        var values = new List<int>();
        foreach (var e in Events) values.Add((int)e);
        foreach (var p in (ShadowMapPass[])System.Enum.GetValues(typeof(ShadowMapPass))) values.Add((int)p);
        values.Add((int)ComputeQueueType.Default); values.Add((int)ComputeQueueType.Background); values.Add((int)ComputeQueueType.Urgent);
        o.Write("values", values);
    }
}
