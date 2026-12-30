using System.Collections;
using UnityEngine;
public static class Indirect {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        c.orthographic=true;
        c.orthographicSize=1;
        c.transform.position=Vector3.back*5;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.SetActive(false);
        var mesh=q.GetComponent<MeshFilter>().sharedMesh;
        var m=new Material(Shader.Find("Standard")) {color=Color.black,enableInstancing=true};
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor",Color.white);
        var bounds=new Bounds(Vector3.zero,Vector3.one*4);
        var data=new uint[]{6,0,0,0,0,6,1,0,0,0};
        using var args=new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments,2,20);
        args.SetData(data);
        var p=new RenderParams(m) {camera=c,worldBounds=bounds};
        Graphics.RenderMeshIndirect(p,mesh,args,1,1);
        o.Picture("scene40",c);
        yield return null;
        Graphics.RenderMeshIndirect(p,mesh,args,1,0);
        o.Picture("scene41",c);
        yield return null;
        using var buffer=new ComputeBuffer(2,20,ComputeBufferType.IndirectArguments);
        buffer.SetData(data);
        Graphics.DrawMeshInstancedIndirect(mesh,0,m,bounds,buffer,20,camera:c);
        o.Picture("scene42",c);
        yield break;
    }
}
