using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Reads the default reflection of the sky after a sun change: each mip and face, at several waits.
public static class DefaultProbe {
    static void Read(Oracle o,string name) {
        var t=ReflectionProbe.defaultTexture;
        var h=ReflectionProbe.defaultTextureHDRDecodeValues;
        var row=new List<object>{t.width,t.mipmapCount,t.graphicsFormat.ToString(),h.x,h.y,h.z,h.w};
        var copy=new Cubemap(t.width,t.graphicsFormat,UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain,t.mipmapCount);
        Graphics.CopyTexture(t,copy);
        for(int mip=0;mip<t.mipmapCount;mip++) for(int face=0;face<6;face++) {
            int n=Mathf.Max(1,t.width>>mip);
            var rt=new Texture2D(n,n,t.graphicsFormat,UnityEngine.Experimental.Rendering.TextureCreationFlags.None);
            Graphics.CopyTexture(t,face,mip,rt,0,0);
            var req=UnityEngine.Rendering.AsyncGPUReadback.Request(rt,0,TextureFormat.RGBAFloat);
            req.WaitForCompletion();
            if(req.hasError) { row.Add("error"); continue; }
            var d=req.GetData<Vector4>();
            // eight by eight samples of each face, enough for direction and blur
            int k=Mathf.Min(8,n);
            for(int y=0;y<k;y++) for(int x=0;x<k;x++) { var c=d[(y*n/k+n/k/2)*n+x*n/k+n/k/2]; row.Add(c.x); row.Add(c.y); row.Add(c.z); row.Add(c.w); }
        }
        o.Write(name,row.ToArray());
    }
    public static IEnumerator Run(Oracle o) {
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        var sky=new Material(Shader.Find("Skybox/Procedural"));
        RenderSettings.skybox=sky;
        var sun=new GameObject().AddComponent<Light>();
        sun.type=LightType.Directional; sun.color=Color.white; sun.intensity=1.25f;
        sun.transform.rotation=Quaternion.Euler(48,-35,0);
        yield return null;
        Read(o,"start");
        DynamicGI.UpdateEnvironment();
        foreach(int wait in new[]{1,3,26,90}) { for(int i=0;i<wait;i++) yield return null; Read(o,"a"+wait); }
        sun.transform.rotation=Quaternion.Euler(15,110,0);
        foreach(int wait in new[]{4,116}) { for(int i=0;i<wait;i++) yield return null; Read(o,"turn"+wait); }
        DynamicGI.UpdateEnvironment();
        foreach(int wait in new[]{1,3,26,90}) { for(int i=0;i<wait;i++) yield return null; Read(o,"b"+wait); }
        sky.SetFloat("_SunDisk",0);
        DynamicGI.UpdateEnvironment();
        for(int i=0;i<120;i++) yield return null;
        Read(o,"noDisk");
        Object.Destroy(sun.gameObject);
        yield return null;
        DynamicGI.UpdateEnvironment();
        for(int i=0;i<120;i++) yield return null;
        Read(o,"noSun");
    }
}
