using UnityEngine;
using System.Collections;

public static class RenderCases {
    public static IEnumerator Run(Oracle o) {
        var c = new GameObject().AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color32(49,77,121,255);
        c.aspect = 640f/360;
        c.farClipPlane = 32;
        var p = new Vector3(1,2,7);
        foreach(bool ortho in new[]{false,true}) {
            c.orthographic = ortho;
            o.Write("projection"+ortho,c.projectionMatrix,c.worldToCameraMatrix,c.WorldToViewportPoint(p),c.ViewportToWorldPoint(p));
            foreach(var plane in GeometryUtility.CalculateFrustumPlanes(c))
                o.Write("plane"+ortho+System.Array.IndexOf(GeometryUtility.CalculateFrustumPlanes(c),plane),plane.normal,plane.distance);
        }
        c.targetTexture = new RenderTexture(640,360,24);
        c.rect = new Rect(.125f,.25f,.75f,.5f);
        c.orthographic = false;
        c.aspect = 640f/360;
        var screen = new Vector3(400,150,7);
        o.Write("screen",c.WorldToScreenPoint(p),c.ScreenToWorldPoint(screen),
            c.ScreenToViewportPoint(screen),c.ViewportToScreenPoint(p),
            c.pixelWidth,c.pixelHeight,c.rect.x,c.rect.y,c.rect.width,c.rect.height);
        c.targetTexture = null;
        c.rect = new Rect(0,0,1,1);
        var m = new Material(Shader.Find("Unlit/Color"));
        var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        a.transform.position = new Vector3(-1,0,6);
        b.transform.position = new Vector3(1,0,6);
        b.layer = 8;
        var r = b.GetComponent<MeshRenderer>();
        a.GetComponent<MeshRenderer>().sharedMaterial = r.sharedMaterial = m;
        var block = new MaterialPropertyBlock();
        for(int i=0;i<20;i++) {
            c.orthographic = i%2==1;
            c.orthographicSize = 3+i/10f;
            c.fieldOfView = 45+i;
            c.cullingMask = i%3==0?1:-1;
            c.transform.position = new Vector3(0,(i-10)*.09f,0);
            m.color = i%4<2?Color.red:Color.yellow;
            block.SetColor("_Color",i%5<3?Color.green:Color.cyan);
            r.SetPropertyBlock(block);
            o.Picture("scene"+i,c);
        }
        var own=r.material;
        own.color=Color.blue;
        var read=new MaterialPropertyBlock();
        r.GetPropertyBlock(read);
        o.Write("materials",own==r.material,own==m,r.sharedMaterial==own,m.color,own.color,r.HasPropertyBlock(),read.GetColor("_Color"));
        r.SetPropertyBlock(null);
        r.GetPropertyBlock(read);
        o.Write("clear",r.HasPropertyBlock(),read.isEmpty);
        a.SetActive(false);
        b.SetActive(false);
        c.cullingMask=-1;
        c.orthographicSize=3;
        c.transform.position=Vector3.zero;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        RenderSettings.reflectionIntensity=0;
        var l=new GameObject().AddComponent<Light>();
        l.type=LightType.Directional;
        l.transform.rotation=Quaternion.Euler(30,-30,0);
        var surface=GameObject.CreatePrimitive(PrimitiveType.Quad);
        surface.transform.position=new Vector3(0,0,6);
        surface.transform.localScale=Vector3.one*3;
        var renderer=surface.GetComponent<MeshRenderer>();
        var rear=GameObject.CreatePrimitive(PrimitiveType.Quad);
        rear.transform.position=new Vector3(.75f,0,7);
        rear.transform.localScale=Vector3.one*3;
        rear.SetActive(false);
        for(int i=0;i<7;i++){
            var shader=i==4?"Legacy Shaders/Diffuse":i==5?"Sprites/Default":"Standard";
            var mat=new Material(Shader.Find(shader));
            renderer.sharedMaterial=mat;
            mat.color=new Color(.8f,.3f,.15f,i==4?1:.375f);
            if(i<4 || i==6){
                int mode=i==6?2:i;
                mat.SetFloat("_Mode",mode);
                mat.SetFloat("_Metallic",.25f);
                mat.SetInt("_SrcBlend",mode==2?5:1);
                mat.SetInt("_DstBlend",mode>=2?10:0);
                mat.SetInt("_ZWrite",mode>=2?0:1);
                if(mode==1)mat.EnableKeyword("_ALPHATEST_ON");
                if(mode==2)mat.EnableKeyword("_ALPHABLEND_ON");
                if(mode==3)mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue=mode>=2?3000:mode==1?2450:2000;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",new Color(0,.125f,0,1));
                if(i==6){
                    var other=new Material(mat);
                    other.color=new Color(0,0,1,.5f);
                    other.renderQueue=3010;
                    rear.GetComponent<MeshRenderer>().sharedMaterial=other;
                    rear.SetActive(true);
                }
            }
            o.Picture("scene"+(21+i),c);
        }
        var probe=renderer.sharedMaterial;
        probe.SetTexture("_BumpMap",Texture2D.grayTexture);
        probe.SetTexture("_OcclusionMap",Texture2D.whiteTexture);
        o.Write("surface",probe.renderQueue,probe.IsKeywordEnabled("_EMISSION"),probe.GetFloat("_Mode"),
            probe.GetFloat("_Metallic"),probe.GetFloat("_Glossiness"),probe.GetColor("_EmissionColor"),
            probe.GetTexture("_BumpMap")==Texture2D.grayTexture,probe.GetTexture("_OcclusionMap")==Texture2D.whiteTexture);
        probe.DisableKeyword("_EMISSION");
        var props=new MaterialPropertyBlock();
        props.SetFloat("_Glossiness",.75f);
        props.SetColor("_EmissionColor",Color.red);
        renderer.SetPropertyBlock(props);
        props.Clear();
        renderer.GetPropertyBlock(props);
        o.Write("props",probe.IsKeywordEnabled("_EMISSION"),props.GetFloat("_Glossiness"),props.GetColor("_EmissionColor"));
        surface.SetActive(false);
        rear.SetActive(false);
        for(int i=0;i<25;i++){
            var s=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.transform.position=new Vector3(i%5-2,i/5-2,6);
            var mat=new Material(Shader.Find("Standard"));
            mat.SetFloat("_Metallic",i%5*.25f);
            mat.SetFloat("_Glossiness",i/5*.25f);
            s.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        o.Picture("chart",c,1280,720);
        yield break;
    }
}
