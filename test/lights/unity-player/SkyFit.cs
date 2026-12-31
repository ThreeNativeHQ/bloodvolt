using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// PRD-031 AC-2 (lane ua031b): measurements of Unity's procedural skybox for the sky function and the sky ambient.
// For each sun elevation the realtime probe captures the sky in HDR (half float), read back at 32x32 per face;
// RenderSettings.ambientProbe is read as the ambient of AmbientMode.Skybox. The skybox is the project's sky:
// Skybox/Procedural with _SunDisk 0.
public static class SkyFit {
    static float[] ReadSky(ReflectionProbe probe,Camera cam) {
        var t=probe.texture;
        var rt=new Texture2D(128,128,t.graphicsFormat,UnityEngine.Experimental.Rendering.TextureCreationFlags.None);
        var all=new List<float>();
        for(int face=0;face<6;face++) {
            Graphics.CopyTexture(t,face,0,rt,0,0);
            var req=AsyncGPUReadback.Request(rt,0,TextureFormat.RGBAFloat);
            req.WaitForCompletion();
            var d=req.GetData<Vector4>();
            for(int y=0;y<128;y+=4) for(int x=0;x<128;x+=4) {
                var p=d[y*128+x];
                all.Add(p.x); all.Add(p.y); all.Add(p.z);
            }
        }
        return all.ToArray();
    }
    public static IEnumerator Run(Oracle o) {
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.black;
        var sun=new GameObject().AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.color=Color.white;
        sun.intensity=1.25f;
        sun.shadows=LightShadows.None;
        var procedural=new Material(Shader.Find("Skybox/Procedural"));
        procedural.SetFloat("_SunDisk",0);
        RenderSettings.fog=false;
        RenderSettings.reflectionIntensity=1;
        RenderSettings.ambientMode=AmbientMode.Skybox;
        RenderSettings.skybox=procedural;
        QualitySettings.realtimeReflectionProbes=true;
        var probeGo=new GameObject("probe");
        var probe=probeGo.AddComponent<ReflectionProbe>();
        probe.mode=ReflectionProbeMode.Realtime;
        probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        probe.clearFlags=ReflectionProbeClearFlags.Skybox;
        probe.cullingMask=0;
        probe.size=new Vector3(10,10,10);
        probe.resolution=128;
        probe.hdr=true;
        probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.nearClipPlane=.3f;
        probe.farClipPlane=60f;
        yield return null;
        yield return null;
        foreach(var euler in new[]{new Vector3(48,-35,0),new Vector3(15,110,0),new Vector3(70,0,0),new Vector3(30,0,0)}) {
            string tag=euler.x+"_"+euler.y;
            sun.transform.rotation=Quaternion.Euler(euler);
            int id=probe.RenderProbe();
            int waited=0;
            while(!probe.IsFinishedRendering(id) && waited<240) { waited++; yield return null; }
            DynamicGI.UpdateEnvironment();
            yield return null;
            yield return null;
            Debug.Log("skyfit "+tag+" waited "+waited);
            o.Write("sky_"+tag,ReadSky(probe,cam));
            var sh=RenderSettings.ambientProbe;
            var c=new List<float>();
            for(int k=0;k<3;k++) for(int j=0;j<9;j++) c.Add(sh[k,j]);
            o.Write("sh_"+tag,c.ToArray());
        }
    }
}
