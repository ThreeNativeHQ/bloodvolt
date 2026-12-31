// PRD-031: the reflection weight for each gloss in a white map of 0.5, and the sky ambient for ten sun elevations.
// A white sky of 1.0 or more clamps in the picture and hides the weight, so the map is 0.5.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
public static class SkyLight {
    public static IEnumerator Run(Oracle o) {
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Color.black;
        cam.allowHDR=false; cam.allowMSAA=false; cam.fieldOfView=20; cam.nearClipPlane=.3f; cam.farClipPlane=60;
        cam.transform.position=new Vector3(0,0,-8);
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.localScale=Vector3.one*2f;
        var bm=new Material(Shader.Find("Standard")); bm.color=Color.white; bm.SetFloat("_Metallic",1f);
        ball.GetComponent<MeshRenderer>().sharedMaterial=bm;
        RenderSettings.fog=false; RenderSettings.reflectionIntensity=1;
        RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=Color.black;
        // A custom white cubemap at 0.5: no exposure, no clamp, no probe.
        var cube=new Cubemap(64,TextureFormat.RGBAHalf,true);
        var px=new Color[64*64]; for(int i=0;i<px.Length;i++) px[i]=new Color(.5f,.5f,.5f,1);
        for(int f=0;f<6;f++) cube.SetPixels(px,(CubemapFace)f);
        cube.Apply(true);
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture=cube;
        yield return null; yield return null;
        foreach(float metal in new[]{1f,0f}) foreach(float g in new[]{1f,.8f,.5f,.3f,0f}) {
            bm.SetFloat("_Metallic",metal); bm.color=metal>0?Color.white:Color.black; bm.SetFloat("_Glossiness",g);
            yield return null;
            o.Picture("w"+metal+"_g"+Mathf.RoundToInt(g*100),cam,640,360);
        }
        ball.SetActive(false);
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Skybox;
        var sun=new GameObject().AddComponent<Light>(); sun.type=LightType.Directional; sun.intensity=1.25f; sun.color=Color.white;
        RenderSettings.ambientMode=AmbientMode.Skybox;
        foreach(int disk in new[]{0,2}) {
            var sky=new Material(Shader.Find("Skybox/Procedural")); if(disk==0) sky.SetFloat("_SunDisk",0);
            o.Write("disk_default_"+disk,sky.GetFloat("_SunDisk"),sky.GetFloat("_SunSize"));
            RenderSettings.skybox=sky;
            foreach(float e in new[]{0f,4f,8f,15f,22f,30f,48f,60f,75f,90f}) {
                sun.transform.rotation=Quaternion.Euler(e,0,0);
                yield return null;
                DynamicGI.UpdateEnvironment();
                yield return null; yield return null;
                var sh=RenderSettings.ambientProbe; var c=new List<float>();
                for(int k=0;k<3;k++) for(int j=0;j<9;j++) c.Add(sh[k,j]);
                o.Write("sh_"+disk+"_"+e,c.ToArray());
            }
            sun.transform.rotation=Quaternion.Euler(30,0,0);
            cam.clearFlags=CameraClearFlags.Skybox; cam.fieldOfView=30; cam.transform.rotation=Quaternion.Euler(-30,180,0);
            yield return null; yield return null;
            o.Picture("disk"+disk,cam,640,360);
        }
    }
}
