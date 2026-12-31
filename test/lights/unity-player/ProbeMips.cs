using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// PRD-031 AC-2 (lane ua031b): the mip levels of a realtime reflection probe, read back.
// The sky is white above the horizon and black below (a hard edge). The probe is captured with RenderProbe() and
// its mips are copied into a cubemap; AsyncGPUReadback brings each level to the CPU. For every level the centre
// column of the +Z face, bottom to top, says how the probe stores the blur at that level.
public static class ProbeMips {
    static Cubemap EdgeSky() {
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
                pixels[y*n+x]=d.y>0f?Color.white:Color.black;
            }
            cube.SetPixels(pixels,(CubemapFace)face);
        }
        cube.Apply();
        return cube;
    }
    public static IEnumerator Run(Oracle o) {
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.black;
        RenderSettings.fog=false;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        QualitySettings.realtimeReflectionProbes=true;
        var mat=new Material(Shader.Find("Skybox/Cubemap"));
        mat.SetTexture("_Tex",EdgeSky());
        mat.SetColor("_Tint",Color.white);
        mat.SetFloat("_Exposure",1f);
        RenderSettings.skybox=mat;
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
        yield return null;
        yield return null;
        int id=probe.RenderProbe();
        int waited=0;
        while(!probe.IsFinishedRendering(id) && waited<240) { waited++; yield return null; }
        yield return null;
        yield return null;
        o.Write("waited",waited);
        var t=probe.texture;
        o.Write("format",t.graphicsFormat.ToString());
        o.Write("width",t.width);
        var names=new[]{"mip0","mip1","mip2","mip3","mip4","mip5","mip6"};
        for(int mip=0;mip<7;mip++) {
            int n=Mathf.Max(1,128>>mip);
            var rt=new Texture2D(n,n,t.graphicsFormat,UnityEngine.Experimental.Rendering.TextureCreationFlags.None);
            for(int face=0;face<6;face++) {
                Graphics.CopyTexture(t,face,mip,rt,0,0);
                var req=AsyncGPUReadback.Request(rt,0,TextureFormat.RGBAFloat);
                req.WaitForCompletion();
                if(req.hasError) { o.Write("err_"+face+"_"+names[mip],true); continue; }
                var d=req.GetData<Vector4>();
                float sum=0;
                for(int i=0;i<d.Length;i++) sum+=d[i].x;
                o.Write("face"+face+"_"+names[mip],sum/d.Length);
                if(face==4 || face==0) {
                    var col=new List<float>();
                    for(int y=0;y<n;y++) col.Add(d[y*n+n/2].x);
                    o.Write((face==4?"plusZ_":"plusX_")+names[mip],col.ToArray());
                }
            }
        }
    }
}
