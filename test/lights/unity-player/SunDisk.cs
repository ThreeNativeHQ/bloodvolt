// PRD-031: the sun disk of Skybox/Procedural for each keyword, and the keyword of Default-Skybox.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class SunDisk {
    public static IEnumerator Run(Oracle o) {
        o.Write("scene_sky",RenderSettings.skybox!=null?RenderSettings.skybox.name:"none",RenderSettings.skybox!=null?string.Join(",",RenderSettings.skybox.shaderKeywords):"");
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox; cam.allowHDR=false; cam.allowMSAA=false; cam.fieldOfView=20;
        cam.transform.rotation=Quaternion.Euler(-30,180,0);
        var sun=new GameObject().AddComponent<Light>(); sun.type=LightType.Directional; sun.intensity=1.25f; sun.color=Color.white;
        sun.transform.rotation=Quaternion.Euler(30,0,0);
        RenderSettings.fog=false; RenderSettings.ambientMode=AmbientMode.Skybox;
        foreach(string k in new[]{"_SUNDISK_NONE","_SUNDISK_SIMPLE","_SUNDISK_HIGH_QUALITY"}) {
            var sky=new Material(Shader.Find("Skybox/Procedural"));
            o.Write("fresh"+k,string.Join(",",sky.shaderKeywords),sky.IsKeywordEnabled(k));
            sky.EnableKeyword(k); RenderSettings.skybox=sky;
            yield return null; yield return null;
            o.Picture("d"+k,cam,640,360);
        }
    }
}
