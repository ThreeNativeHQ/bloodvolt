using UnityEngine;
using System.Collections;

public static class Quad {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.allowHDR=true;
        c.allowMSAA=false;
        c.fieldOfView=10;
        c.targetTexture=new RenderTexture(9,9,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
        var sample=new Texture2D(1,1,TextureFormat.RGBAFloat,false,true);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        RenderSettings.reflectionIntensity=0;
        var l=new GameObject().AddComponent<Light>();
        l.type=LightType.Directional;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        var m=new Material(Shader.Find("Standard"));
        q.GetComponent<MeshRenderer>().sharedMaterial=m;
        foreach(int view in new[]{0,30,60})
        foreach(int light in new[]{-60,-30,0,30,60}) {
            c.transform.rotation=Quaternion.Euler(0,view,0);
            c.transform.position=-c.transform.forward*2;
            l.transform.rotation=Quaternion.Euler(0,light,0);
            var row=new float[25];
            for(int i=0;i<25;i++){
                m.SetFloat("_Metallic",i%5*.25f);
                m.SetFloat("_Glossiness",i/5*.25f);
                c.Render();
                RenderTexture.active=c.targetTexture;
                sample.ReadPixels(new Rect(4,4,1,1),0,0);
                sample.Apply();
                row[i]=sample.GetPixel(0,0).r;
            }
            o.Write(view+","+light,row);
        }
        RenderTexture.active=null;
        c.targetTexture.Release();
        yield break;
    }
}
