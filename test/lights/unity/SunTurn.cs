using System.Collections;
using UnityEngine;

// PRD-031 review 1 point 2: what Unity shows when the directional light turns after the start, without and with
// DynamicGI.UpdateEnvironment. The camera sees the floor (gloss 0.15) and the metal ball (0.75 metallic, gloss 0.5).
public static class SunTurn {
    public static IEnumerator Run(Oracle o) {
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color32(49,77,121,255);
        cam.allowHDR=false; cam.allowMSAA=false;
        cam.fieldOfView=45; cam.nearClipPlane=.3f; cam.farClipPlane=60;
        cam.transform.position=new Vector3(0,2.3f,-8);
        cam.transform.rotation=Quaternion.Euler(11,0,0);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Quad);
        floor.transform.position=new Vector3(0,0,48);
        floor.transform.rotation=Quaternion.Euler(90,0,0);
        floor.transform.localScale=new Vector3(200,200,1);
        var fm=new Material(Shader.Find("Standard"));
        fm.color=Color.white;
        fm.SetFloat("_Glossiness",.15f);
        fm.SetFloat("_Metallic",0);
        floor.GetComponent<MeshRenderer>().sharedMaterial=fm;
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.position=new Vector3(2.35f,.85f,.8f);
        ball.transform.localScale=Vector3.one*1.7f;
        var bm=new Material(Shader.Find("Standard"));
        bm.color=new Color(.6f,.58f,.55f);
        bm.SetFloat("_Metallic",.75f);
        bm.SetFloat("_Glossiness",.5f);
        ball.GetComponent<MeshRenderer>().sharedMaterial=bm;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.reflectionIntensity=1;
        RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        RenderSettings.fog=false;
        var sky=new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunDisk",0);
        RenderSettings.skybox=sky;
        var sun=new GameObject().AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.color=Color.white;
        sun.intensity=1.25f;
        sun.shadows=LightShadows.None;
        sun.transform.rotation=Quaternion.Euler(48,-35,0);
        DynamicGI.UpdateEnvironment();
        for(int wait=0;wait<4;wait++) yield return null;
        float probe0=RenderSettings.ambientProbe[0,0];
        o.Picture("sun0",cam,1280,720);
        sun.transform.rotation=Quaternion.Euler(15,110,0);
        for(int wait=0;wait<4;wait++) yield return null;
        float probe1=RenderSettings.ambientProbe[0,0];
        o.Picture("sun1",cam,1280,720);
        DynamicGI.UpdateEnvironment();
        for(int wait=0;wait<4;wait++) yield return null;
        float probe2=RenderSettings.ambientProbe[0,0];
        o.Picture("sun2",cam,1280,720);
        o.Write("sunTurnProbe",probe0,probe1,probe2);
        Object.Destroy(floor); Object.Destroy(ball); Object.Destroy(sun.gameObject); Object.Destroy(cam.gameObject);
        yield return null;
    }
}
