using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Cubes of one instanced material. After the first picture frames each of the first cubes changes in one way that
// takes its renderer out of the group (or back into one).
public static class Instancing {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=new Color32(49,77,121,255);
        c.enabled=false;
        c.allowHDR=false;
        c.farClipPlane=32;
        c.orthographic=true;
        c.orthographicSize=3;
        c.cullingMask=~(1<<8);
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowDistance=20;
        QualitySettings.shadowCascades=0;
        RenderSettings.reflectionIntensity=0;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.2f,.2f,.2f);
        var l=new GameObject().AddComponent<Light>();
        l.type=LightType.Directional;
        l.transform.position=Vector3.forward*4;
        l.transform.rotation=Quaternion.Euler(30,30,0);
        l.intensity=.7f;
        l.shadows=LightShadows.Hard;
        l.cullingMask=~(1<<9);
        l.shadowCustomResolution=4096;
        var wall=GameObject.CreatePrimitive(PrimitiveType.Quad);
        wall.transform.position=Vector3.forward*6;
        wall.transform.localScale=Vector3.one*12;
        var pale=new Material(Shader.Find("Standard")){color=new Color(.8f,.6f,.4f)};
        pale.SetFloat("_Glossiness",0);
        wall.GetComponent<Renderer>().sharedMaterial=pale;
        var mesh=wall.GetComponent<MeshFilter>().sharedMesh;
        var template=GameObject.CreatePrimitive(PrimitiveType.Cube);
        mesh=template.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(template);
        var blue=new Material(Shader.Find("Standard")){color=new Color(.3f,.65f,.85f),enableInstancing=true};
        blue.SetFloat("_Glossiness",0);
        var red=new Material(Shader.Find("Standard")){color=new Color(.85f,.2f,.2f),enableInstancing=true};
        red.SetFloat("_Glossiness",0);
        var cubes=new GameObject[40];
        for(int i=0;i<40;i++){
            var g=new GameObject();
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial=blue;
            g.transform.position=new Vector3((i%8)*.9f-3.15f,(i/8)*.9f-1.8f,4);
            g.transform.localScale=Vector3.one*.45f;
            g.transform.rotation=Quaternion.Euler(20,25,0);
            cubes[i]=g;
        }
        yield return null;
        yield return null;
        cubes[0].GetComponent<Renderer>().enabled=false;
        cubes[1].SetActive(false);
        Object.DestroyImmediate(cubes[2]);
        cubes[3].GetComponent<Renderer>().sharedMaterial=red;
        var block=new MaterialPropertyBlock();
        block.SetColor("_Color",new Color(.2f,.85f,.3f));
        cubes[4].GetComponent<Renderer>().SetPropertyBlock(block);
        cubes[5].transform.localScale=new Vector3(-.45f,.45f,.45f);
        cubes[6].layer=8;
        cubes[11].layer=9;
        cubes[7].transform.position+=new Vector3(0,.3f,0);
        cubes[8].GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        cubes[9].GetComponent<Renderer>().enabled=false;
        cubes[10].GetComponent<Renderer>().material.color=new Color(.9f,.8f,.2f);
        yield return null;
        cubes[9].GetComponent<Renderer>().enabled=true;
        yield return null;
        o.Picture("scene78",c,1280,720);
        l.cullingMask=1;
        yield return null;
        o.Picture("scene81",c,1280,720);
    }
}
