using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class Batching {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=new Color32(49,77,121,255);
        c.enabled=false;
        c.allowHDR=false;
        c.farClipPlane=32;
        c.orthographic=true;
        c.orthographicSize=3;
        c.SetTargetBuffers(Display.main.colorBuffer,Display.main.depthBuffer);
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowDistance=20;
        QualitySettings.shadowCascade2Split=.35f;
        QualitySettings.shadowCascade4Split=new Vector3(.12f,.28f,.6f);
        RenderSettings.reflectionIntensity=0;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.2f,.2f,.2f);
        var l=new GameObject().AddComponent<Light>();
        l.type=LightType.Directional;
        l.transform.position=Vector3.forward*4;
        l.transform.rotation=Quaternion.Euler(0,30,0);
        l.intensity=.7f;
        l.shadows=LightShadows.Hard;
        l.shadowCustomResolution=1024;
        var root=new GameObject();
        for(int i=0;i<3;i++){
            var g=GameObject.CreatePrimitive(i==0?PrimitiveType.Quad:PrimitiveType.Cube);
            g.transform.parent=root.transform;
            g.transform.position=i==0?Vector3.forward*6:new Vector3(i==1?-1.5f:.5f,0,4);
            if(i==0)g.transform.localScale=Vector3.one*5;
            var m=new Material(Shader.Find("Standard"));
            m.color=i==0?new Color(.8f,.6f,.4f):new Color(.3f,.65f,.85f);
            m.SetFloat("_Glossiness",0);
            g.GetComponent<Renderer>().sharedMaterial=m;
        }
        StaticBatchingUtility.Combine(root);
        o.Write("settings",QualitySettings.shadowCascade2Split,QualitySettings.shadowCascade4Split,l.shadowCustomResolution);
        for(int i=0;i<3;i++){
            QualitySettings.shadowCascades=i*2;
            yield return null;
            o.Picture("scene"+(54+i),c);
        }
        root.SetActive(false);
        l.enabled=false;
        c.backgroundColor=Color.black;
        var white=new Material(Shader.Find("Unlit/Color")){color=Color.white};
        for(int i=0;i<16;i++){
            var bar=GameObject.CreatePrimitive(PrimitiveType.Quad);
            bar.transform.position=new Vector3((i*36-270)/60f,0,5);
            bar.transform.localScale=new Vector3(17.5f/60f,4,1);
            bar.GetComponent<Renderer>().sharedMaterial=white;
        }
        c.allowMSAA=true;
        QualitySettings.antiAliasing=4;
        yield return null;
        o.Picture("scene57",c,1280,720,samples:QualitySettings.antiAliasing);
        Screen.SetMSAASamples(4);
        yield return null;
        o.Picture("scene58",c,1280,720,samples:4);
    }
}
