using System.Collections;
using UnityEngine;

public static class Submit {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.backgroundColor=new Color32(49,77,121,255);
        c.clearFlags=CameraClearFlags.SolidColor;
        c.orthographic=true;
        c.orthographicSize=2;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        var mesh=q.GetComponent<MeshFilter>().sharedMesh;
        q.SetActive(false);
        var m=new Material(Shader.Find("Unlit/Color")) {color=Color.red,enableInstancing=true};
        var p=new RenderParams(m) {camera=c};
        var matrices=new Matrix4x4[6];
        for(int i=0;i<6;i++) matrices[i]=Matrix4x4.Translate(new Vector3(i-2.5f,i%2-.5f,5));
        Graphics.DrawMesh(mesh,matrices[0],m,0,c);
        Graphics.RenderMesh(p,mesh,0,matrices[1]);
        m=new Material(Shader.Find("Standard")) {color=Color.black,enableInstancing=true};
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor",Color.white);
        p=new RenderParams(m) {camera=c,worldBounds=new Bounds(Vector3.forward*5,Vector3.one*10)};
        Graphics.DrawMeshInstanced(mesh,0,m,new[]{matrices[2],matrices[3]});
        Graphics.RenderMeshInstanced(p,mesh,0,matrices,2,4);
        o.Picture("scene31",c);
        yield break;
    }
}
