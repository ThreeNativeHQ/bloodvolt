using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// PRD-031 round 2: is the default reflection cubemap baked at the load of the scene from its sky, or a constant?
// A sun at 15 degrees elevation and another azimuth from the start, read before the first frame and after three.
public static class DefaultProbe2 {
    static void Read(Oracle o,string name) {
        var t=ReflectionProbe.defaultTexture;
        var h=ReflectionProbe.defaultTextureHDRDecodeValues;
        var row=new List<object>{t.width,t.mipmapCount,t.graphicsFormat.ToString(),h.x,h.y,h.z,h.w};
        var rt=new Texture2D(t.width,t.width,t.graphicsFormat,UnityEngine.Experimental.Rendering.TextureCreationFlags.None);
        Graphics.CopyTexture(t,2,0,rt,0,0);
        var req=UnityEngine.Rendering.AsyncGPUReadback.Request(rt,0,TextureFormat.RGBAFloat);
        req.WaitForCompletion();
        if(req.hasError) { row.Add("error"); o.Write(name,row.ToArray()); return; }
        var d=req.GetData<Vector4>();
        for(int y=0;y<8;y++) for(int x=0;x<8;x++) { var c=d[(y*8+y/2)*(t.width>>0)+x*8+x/2]; row.Add(c.x); row.Add(c.y); row.Add(c.z); row.Add(c.w); }
        o.Write(name,row.ToArray());
    }
    public static IEnumerator Run(Oracle o) {
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        var sky=new Material(Shader.Find("Skybox/Procedural"));
        RenderSettings.skybox=sky;
        var sun=new GameObject().AddComponent<Light>();
        sun.type=LightType.Directional; sun.color=Color.white; sun.intensity=1.25f;
        sun.transform.rotation=Quaternion.Euler(15,110,0);
        Read(o,"earlyB");
        yield return null;
        Read(o,"frame1B");
        yield return null;
        yield return null;
        Read(o,"frame3B");
        DynamicGI.UpdateEnvironment();
        yield return null;
        Read(o,"callB");
    }
}
