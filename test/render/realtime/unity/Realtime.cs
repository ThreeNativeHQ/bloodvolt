using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class Realtime {
    public static IEnumerator Run(Oracle o) {
        var old = QualitySettings.anisotropicFiltering;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        o.Write("disable",(int)Texture.anisotropicFiltering);
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        o.Write("force",(int)Texture.anisotropicFiltering);
        Texture.anisotropicFiltering = AnisotropicFiltering.Enable;
        o.Write("texture",(int)QualitySettings.anisotropicFiltering);
        QualitySettings.anisotropicFiltering = old;
        var saved = QualitySettings.realtimeReflectionProbes;
        var camera = new GameObject().AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.blue;
        var mirror = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mirror.transform.position = Vector3.forward * 3;
        var material = mirror.GetComponent<Renderer>().material;
        material.SetFloat("_Metallic", 1);
        material.SetFloat("_Glossiness", 1);
        RenderSettings.reflectionIntensity = 0;
        foreach (bool active in new[]{false,true}) {
            QualitySettings.realtimeReflectionProbes = active;
            var p = new GameObject().AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
            p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            p.resolution = 16;
            p.clearFlags = ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = Color.green;
            p.cullingMask = 0;
            p.size = Vector3.one * 20;
            ReflectionProbe.UpdateCachedState();
            yield return null;
            yield return null;
            o.Write("auto"+active,p.texture!=null,p.realtimeTexture!=null);
            int job = p.RenderProbe();
            yield return null;
            yield return null;
            o.Write("manual"+active,job>=0,p.IsFinishedRendering(job),p.texture!=null);
            o.Picture(active ? "scene80" : "scene79", camera, 1280, 720);
            Object.Destroy(p.gameObject);
        }
        QualitySettings.realtimeReflectionProbes = saved;
    }
}
