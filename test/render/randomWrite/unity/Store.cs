using System.Collections;
using UnityEngine;
public static class Store {
    public static IEnumerator Run(Oracle o) {
        var m=new Material(Shader.Find("Tests/Store"));
        var rt=new RenderTexture(8,8,0);
        Graphics.SetRenderTarget(rt);
        using var a=new GraphicsBuffer(GraphicsBuffer.Target.Structured,1,4);
        using var b=new ComputeBuffer(1,4);
        var data=new uint[]{0};
        a.SetData(data);
        b.SetData(data);
        Graphics.SetRandomWriteTarget(1,a);
        m.SetPass(0);
        Graphics.DrawProceduralNow(MeshTopology.Triangles,3);
        Graphics.ClearRandomWriteTargets();
        a.GetData(data);
        o.Write("first",(int)data[0]);
        Graphics.SetRandomWriteTarget(1,b,true);
        m.SetPass(0);
        Graphics.DrawProceduralNow(MeshTopology.Triangles,3);
        Graphics.ClearRandomWriteTargets();
        b.GetData(data);
        o.Write("second",(int)data[0]);
        Graphics.SetRenderTarget(null);
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=data[0]==37 ? Color.green : Color.red;
        o.Picture("scene108",c,1280,720);
        var image=new RenderTexture(8,8,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear) {enableRandomWrite=true};
        image.Create();
        Graphics.SetRenderTarget(rt);
        Graphics.SetRandomWriteTarget(1,image);
        var paint=new Material(Shader.Find("Tests/StoreImage"));
        paint.SetPass(0);
        Graphics.DrawProceduralNow(MeshTopology.Triangles,3);
        Graphics.ClearRandomWriteTargets();
        Graphics.SetRenderTarget(null);
        c.orthographic=true;
        c.orthographicSize=1;
        c.backgroundColor=Color.black;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.position=Vector3.forward*4;
        q.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Unlit/Texture")) {mainTexture=image};
        o.Picture("scene109",c,1280,720);
        yield break;
    }
}
