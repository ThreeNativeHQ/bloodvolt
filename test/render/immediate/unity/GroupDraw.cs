using System.Collections;
using UnityEngine;
public static class GroupDraw {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        c.orthographic=true;
        c.orthographicSize=1;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.SetActive(false);
        var mesh=q.GetComponent<MeshFilter>().mesh;
        var t=mesh.triangles;
        mesh.subMeshCount=2;
        mesh.SetTriangles(new[]{t[0],t[1],t[2]},0);
        mesh.SetTriangles(new[]{t[3],t[4],t[5]},1);
        var m=new Material(Shader.Find("Unlit/Color")) {color=Color.red};
        var props=new MaterialPropertyBlock();
        props.SetColor("_Color",Color.green);
        Graphics.DrawMesh(mesh,Vector3.forward*5,Quaternion.identity,m,0,c,1,props);
        o.Picture("scene43",c);
        yield return null;
        o.Picture("scene44",c);
    }
}
