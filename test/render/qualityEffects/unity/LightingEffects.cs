using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class LightingEffects {
    public static IEnumerator Run(Oracle o) {
        foreach (var g in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (g.name!="Oracle") Object.DestroyImmediate(g);
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.orthographic=true;
        c.orthographicSize=2;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        c.renderingPath=RenderingPath.Forward;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        RenderSettings.reflectionIntensity=0;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.position=Vector3.forward*5;
        q.transform.localScale=Vector3.one*3;
        var m=new Material(Shader.Find("Legacy Shaders/Diffuse"));
        q.GetComponent<Renderer>().sharedMaterial=m;
        var l=new GameObject().AddComponent<Light>();
        l.type=LightType.Point;
        l.transform.position=Vector3.forward*4;
        l.range=2;
        var count=QualitySettings.pixelLightCount;
        QualitySettings.pixelLightCount=0;
        o.Picture("scene99",c,1280,720);
        QualitySettings.pixelLightCount=4;
        o.Picture("scene100",c,1280,720);
        QualitySettings.pixelLightCount=count;
        l.type=LightType.Directional;
        l.transform.rotation=Quaternion.Euler(0,30,0);
        l.shadows=LightShadows.Hard;
        l.shadowCustomResolution=256;
        var caster=GameObject.CreatePrimitive(PrimitiveType.Cube);
        caster.transform.position=new Vector3(-.5f,0,3);
        var projection=QualitySettings.shadowProjection;
        var offset=QualitySettings.shadowNearPlaneOffset;
        QualitySettings.shadowProjection=ShadowProjection.StableFit;
        o.Picture("scene101",c,1280,720);
        QualitySettings.shadowProjection=ShadowProjection.CloseFit;
        o.Picture("scene102",c,1280,720);
        QualitySettings.shadowNearPlaneOffset=10;
        o.Picture("scene103",c,1280,720);
        QualitySettings.shadowNearPlaneOffset=offset;
        QualitySettings.shadowProjection=projection;
        Object.DestroyImmediate(caster);
        c.depthTextureMode=DepthTextureMode.Depth;
        var particle=GameObject.CreatePrimitive(PrimitiveType.Quad);
        particle.transform.position=Vector3.forward*4.95f;
        particle.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Legacy Shaders/Particles/Additive"));
        m.color=Color.black;
        var soft=QualitySettings.softParticles;
        QualitySettings.softParticles=false;
        o.Picture("scene104",c,1280,720);
        QualitySettings.softParticles=true;
        o.Picture("scene105",c,1280,720);
        QualitySettings.softParticles=soft;
        yield break;
    }
}
