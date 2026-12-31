using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// PRD-031 AC-2 (lane ua031b): the blur of a realtime reflection probe, measured with artificial skies.
// A cubemap skybox with one small white spot on black (spot), one with a hard horizon edge, white above and
// black below (edge), and one white everywhere (white: the reflection weight alone), in a metal ball
// (metallic 1, white) at several gloss values. No light: the ball shows its reflection alone. Pictures go to
// the oracle output folder, not to test/golden.
public static class Blur {
    static Cubemap Sky(int kind) {
        const int n=256;
        var cube=new Cubemap(n,TextureFormat.RGBAHalf,false);
        var pixels=new Color[n*n];
        for(int face=0;face<6;face++) {
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++) {
                float u=2f*(x+.5f)/n-1f, v=2f*(y+.5f)/n-1f;
                Vector3 d;
                switch(face) {
                    case 0: d=new Vector3(1,-v,-u); break;
                    case 1: d=new Vector3(-1,-v,u); break;
                    case 2: d=new Vector3(u,1,v); break;
                    case 3: d=new Vector3(u,-1,-v); break;
                    case 4: d=new Vector3(u,-v,1); break;
                    default: d=new Vector3(-u,-v,-1); break;
                }
                d.Normalize();
                bool on;
                if(kind==0) {
                    // One spot of 3 degrees around elevation 30 degrees, azimuth 0.
                    Vector3 spot=new Vector3(0,.5f,.8660254f);
                    on=Vector3.Angle(d,spot)<=3f;
                } else if(kind==1) {
                    on=d.y>0f;
                } else {
                    on=true;
                }
                pixels[y*n+x]=on?Color.white:Color.black;
            }
            cube.SetPixels(pixels,(CubemapFace)face);
        }
        cube.Apply();
        return cube;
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
        bm.color=Color.white;
        bm.SetFloat("_Metallic",1f);
        ball.GetComponent<MeshRenderer>().sharedMaterial=bm;
        RenderSettings.fog=false;
        RenderSettings.reflectionIntensity=1;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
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
        yield return null;
        yield return null;
        // kind 0 spot, 1 edge, 2 white.
        for(int kind=0;kind<3;kind++) {
            var map=Sky(kind);
            var mat=new Material(Shader.Find("Skybox/Cubemap"));
            mat.SetTexture("_Tex",map);
            mat.SetColor("_Tint",Color.white);
            mat.SetFloat("_Exposure",1f);
            RenderSettings.skybox=mat;
            float[] glosses=kind==1?new float[]{1f,.9f,.8f,.7f,.6f,.5f,.4f,.3f,.2f}:new float[]{1f,.8f,.5f,.3f};
            foreach(float gloss in glosses) {
                bm.SetFloat("_Glossiness",gloss);
                int id=probe.RenderProbe();
                int waited=0;
                while(!probe.IsFinishedRendering(id) && waited<240) { waited++; yield return null; }
                yield return null;
                yield return null;
                string name=(kind==0?"spot":kind==1?"edge":"white")+"_g"+Mathf.RoundToInt(gloss*100f);
                o.Picture(name,cam,1280,720);
            }
        }
    }
}
