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
            ReflectionProbe.UpdateCachedState();
            yield return null;
            yield return null;
            o.Write("auto"+active,p.texture!=null,p.realtimeTexture!=null);
            int job = p.RenderProbe();
            yield return null;
            yield return null;
            o.Write("manual"+active,job>=0,p.IsFinishedRendering(job),p.texture!=null);
            Object.Destroy(p.gameObject);
        }
        QualitySettings.realtimeReflectionProbes = saved;
    }
}
