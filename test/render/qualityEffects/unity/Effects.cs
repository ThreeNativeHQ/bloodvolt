using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class Effects {
    public static IEnumerator Run(Oracle o) {
        var c = new GameObject().AddComponent<Camera>();
        c.enabled = false;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.orthographic = true;
        c.orthographicSize = 1;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.position = Vector3.forward * 5;
        var r = q.GetComponent<Renderer>();
        var m = new Material(Shader.Find("Unlit/Texture"));
        r.sharedMaterial = m;
        const string group = "Detail";
        TextureMipmapLimitGroups.CreateGroup(group);
        var oldLimit = QualitySettings.globalTextureMipmapLimit;
        var oldFilter = QualitySettings.anisotropicFiltering;
        try {
            var t = new Texture2D(64,64,TextureFormat.RGBA32,-1,false,false,new MipmapLimitDescriptor(true,group));
            t.filterMode = FilterMode.Point;
            for(int i=0; i<t.mipmapCount; i++) {
                var colors = new Color[4096 >> (2*i)];
                System.Array.Fill(colors,i==0 ? Color.red : i==1 ? Color.green : Color.blue);
                t.SetPixels(colors,i);
            }
            t.Apply(false);
            m.mainTexture = t;
            for(int i=90;i<=92;i++) {
                if(i==91) QualitySettings.globalTextureMipmapLimit=1;
                if(i==92) QualitySettings.SetTextureMipmapLimitSettings(group,new TextureMipmapLimitSettings { limitBias=1,limitBiasMode=TextureMipmapLimitBiasMode.OffsetGlobalLimit });
                yield return null;
                o.Write("mip"+i,t.activeMipmapLimit,QualitySettings.GetTextureMipmapLimitSettings(group).limitBias);
                o.Picture("scene"+i,c,1280,720);
            }
            Object.DestroyImmediate(t);
            QualitySettings.globalTextureMipmapLimit=oldLimit;
            var stripes = new Texture2D(256,256,TextureFormat.RGBA32,true);
            stripes.filterMode=FilterMode.Trilinear;
            stripes.anisoLevel=8;
            for(int y=0;y<256;y++) for(int x=0;x<256;x++) stripes.SetPixel(x,y,(x/4)%2==0 ? Color.white : Color.black);
            stripes.Apply();
            m.mainTexture=stripes;
            q.transform.rotation=Quaternion.Euler(80,0,0);
            foreach(bool enable in new[]{false,true}) {
                QualitySettings.anisotropicFiltering=enable?AnisotropicFiltering.Enable:AnisotropicFiltering.Disable;
                o.Picture(enable?"scene94":"scene93",c,1280,720);
            }
        } finally {
            TextureMipmapLimitGroups.RemoveGroup(group);
            QualitySettings.globalTextureMipmapLimit=oldLimit;
            QualitySettings.anisotropicFiltering=oldFilter;
        }
        q.transform.rotation=Quaternion.identity;
        r.sharedMaterial=new Material(Shader.Find("Unlit/Color")) {color=Color.red};
        var mesh=q.GetComponent<MeshFilter>().mesh;
        mesh.lodCount=2;
        mesh.lodSelectionCurve=new Mesh.LodSelectionCurve(1,1);
        mesh.SetLods(new[]{new MeshLodRange(0,6),new MeshLodRange(0,3)},0);
        var threshold=QualitySettings.meshLodThreshold;
        QualitySettings.meshLodThreshold=.01f;
        o.Picture("scene95",c,1280,720);
        QualitySettings.meshLodThreshold=1000;
        o.Picture("scene96",c,1280,720);
        QualitySettings.meshLodThreshold=threshold;
        var lod=new GameObject().AddComponent<LODGroup>();
        var other=GameObject.CreatePrimitive(PrimitiveType.Quad);
        other.transform.position=q.transform.position;
        var low=other.GetComponent<Renderer>();
        low.sharedMaterial=new Material(Shader.Find("Unlit/Color")) {color=Color.green};
        lod.SetLODs(new[]{new LOD(.4f,new[]{r}) {fadeTransitionWidth=.5f},new LOD(.1f,new[]{low})});
        lod.RecalculateBounds();
        lod.fadeMode=LODFadeMode.CrossFade;
        var bias=QualitySettings.lodBias;
        QualitySettings.lodBias=1;
        var fade=QualitySettings.enableLODCrossFade;
        QualitySettings.enableLODCrossFade=false;
        o.Picture("scene97",c,1280,720);
        QualitySettings.enableLODCrossFade=true;
        o.Picture("scene98",c,1280,720);
        QualitySettings.enableLODCrossFade=fade;
        QualitySettings.lodBias=bias;
    }
}
