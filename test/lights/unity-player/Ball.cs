using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// PRD-031 AC-2 (lane ua031b): the metal ball of the PRD-030 scene with a reflection of the real sky. A realtime
// ReflectionProbe around the ball, clearFlags Skybox and cullingMask 0, captures the skybox into the probe when
// RenderProbe() is called; the ball reflects that map. Scenes 25 to 33: gloss 0.3, 0.5, 0.8 with AmbientMode
// Skybox, Flat and Custom under the sun of the PRD-030 scene. Scenes 34 to 36: the same gloss values under a sun
// at 15 degrees and another azimuth. A mirror ball (gloss 1, metallic 1) proves the map follows the sun.
public static class Ball {
    static Texture2D Snap(Camera cam) {
        var target=new RenderTexture(640,360,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var before=cam.targetTexture;
        cam.targetTexture=target;
        cam.Render();
        cam.targetTexture=before;
        var active=RenderTexture.active;
        RenderTexture.active=target;
        var img=new Texture2D(640,360,TextureFormat.RGB24,false);
        img.ReadPixels(new Rect(0,0,640,360),0,0);
        img.Apply();
        RenderTexture.active=active;
        target.Release();
        return img;
    }
    static IEnumerator Shot(Oracle o,string name,Camera cam,ReflectionProbe probe) {
        int id=probe.RenderProbe();
        int waited=0;
        while(!probe.IsFinishedRendering(id) && waited<240) { waited++; yield return null; }
        Debug.Log(name+" probe id "+id+" waited "+waited+" finished "+probe.IsFinishedRendering(id)+" realtime "+QualitySettings.realtimeReflectionProbes+" mode "+probe.mode+" texture "+(probe.texture!=null));
        yield return null;
        o.Picture(name,cam,1280,720);
    }
    public static IEnumerator Run(Oracle o) {
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color32(49,77,121,255);
        cam.allowHDR=false; cam.allowMSAA=false;
        cam.fieldOfView=45; cam.nearClipPlane=.3f; cam.farClipPlane=60;
        cam.transform.position=new Vector3(0,2.3f,-8);
        cam.transform.rotation=Quaternion.Euler(11,0,0);
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.position=new Vector3(2.35f,.85f,.8f);
        ball.transform.localScale=Vector3.one*1.7f;
        var bm=new Material(Shader.Find("Standard"));
        bm.color=new Color(.6f,.58f,.55f);
        bm.SetFloat("_Metallic",.75f);
        ball.GetComponent<MeshRenderer>().sharedMaterial=bm;
        var sun=new GameObject().AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.color=Color.white;
        sun.intensity=1.25f;
        sun.shadows=LightShadows.None;
        sun.transform.rotation=Quaternion.Euler(48,-35,0);
        var procedural=new Material(Shader.Find("Skybox/Procedural"));
        procedural.SetFloat("_SunDisk",0);
        RenderSettings.fog=false;
        RenderSettings.reflectionIntensity=1;
        RenderSettings.ambientMode=AmbientMode.Skybox;
        RenderSettings.skybox=procedural;
        QualitySettings.realtimeReflectionProbes=true;
        var probeGo=new GameObject("probe");
        probeGo.transform.position=ball.transform.position;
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
        probe.farClipPlane=60;
        // A probe registers its realtime texture after a frame; a RenderProbe in the frame it was added does nothing.
        yield return null;
        yield return null;
        void Ambient(int slot) {
            // Without the update the ambient probe keeps the Custom light of the case before.
            if(slot==0) { RenderSettings.ambientMode=AmbientMode.Skybox; RenderSettings.skybox=procedural; DynamicGI.UpdateEnvironment(); }
            if(slot==1) { RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(.3f,.32f,.38f); RenderSettings.skybox=procedural; }
            if(slot==2) { var custom=new SphericalHarmonicsL2(); custom.AddAmbientLight(new Color(.3f,.32f,.38f)); RenderSettings.ambientMode=AmbientMode.Custom; RenderSettings.ambientProbe=custom; RenderSettings.skybox=procedural; }
        }
        int s=25;
        foreach(float gloss in new[]{.3f,.5f,.8f}) {
            bm.SetFloat("_Glossiness",gloss);
            for(int slot=0;slot<3;slot++) {
                Ambient(slot);
                yield return Shot(o,"scene"+(s++),cam,probe);
            }
        }
        sun.transform.rotation=Quaternion.Euler(15,110,0);
        foreach(float gloss in new[]{.3f,.5f,.8f}) {
            bm.SetFloat("_Glossiness",gloss);
            Ambient(0);
            yield return Shot(o,"scene"+(s++),cam,probe);
        }
        // The mirror ball: gloss 1, metallic 1. Its picture must change when the sun turns, because the probe
        // captures the sky of that sun.
        bm.color=Color.white;
        bm.SetFloat("_Metallic",1);
        bm.SetFloat("_Glossiness",1);
        Ambient(0);
        sun.transform.rotation=Quaternion.Euler(48,-35,0);
        int ma=probe.RenderProbe();
        int wa=0; while(!probe.IsFinishedRendering(ma) && wa<240) { wa++; yield return null; }
        Debug.Log("mirrorA id "+ma+" waited "+wa);
        yield return null;
        o.Picture("mirrorA",cam,640,360);
        var a=Snap(cam);
        sun.transform.rotation=Quaternion.Euler(15,110,0);
        int mb=probe.RenderProbe();
        int wb=0; while(!probe.IsFinishedRendering(mb) && wb<240) { wb++; yield return null; }
        Debug.Log("mirrorB id "+mb+" waited "+wb);
        yield return null;
        o.Picture("mirrorB",cam,640,360);
        var b=Snap(cam);
        var pa=a.GetPixels32(); var pb=b.GetPixels32();
        int changed=0;
        for(int i=0;i<pa.Length;i++) if(Mathf.Abs(pa[i].r-pb[i].r)>8 || Mathf.Abs(pa[i].g-pb[i].g)>8 || Mathf.Abs(pa[i].b-pb[i].b)>8) changed++;
        o.Write("ballMirror",changed);
        // RenderSettings.skybox = null with a probe that clears with the skybox: what Unity shows.
        sun.transform.rotation=Quaternion.Euler(48,-35,0);
        bm.color=new Color(.6f,.58f,.55f);
        bm.SetFloat("_Metallic",.75f);
        bm.SetFloat("_Glossiness",.5f);
        RenderSettings.ambientMode=AmbientMode.Skybox;
        RenderSettings.ambientLight=new Color(.3f,.32f,.38f);
        RenderSettings.skybox=null;
        // Without the update the ambient probe keeps the light of the case before.
        DynamicGI.UpdateEnvironment();
        yield return Shot(o,"ballNull",cam,probe);
        // Only the ambient light: the same ball without a reflection.
        RenderSettings.reflectionIntensity=0; probe.enabled=false;
        yield return null;
        o.Picture("ballNullAmbient",cam,1280,720);
        var ambient=RenderSettings.ambientProbe;
        o.Write("ballNullProbe",ambient[0,0],ambient[1,0],ambient[2,0]);
    }
}
