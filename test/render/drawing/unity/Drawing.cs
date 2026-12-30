using System.Collections;
using UnityEngine;
public static class Drawing {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.backgroundColor=new Color32(49,77,121,255);
        c.clearFlags=CameraClearFlags.SolidColor;
        c.orthographic=true;
        c.orthographicSize=2;
        var g=GameObject.CreatePrimitive(PrimitiveType.Quad);
        g.transform.position=5*Vector3.forward;
        g.transform.localScale=3*Vector3.one;
        var mesh=g.GetComponent<MeshFilter>().mesh;
        var t=mesh.triangles;
        mesh.subMeshCount=2;
        mesh.SetTriangles(new[]{t[0],t[1],t[2]},0);
        mesh.SetTriangles(new[]{t[3],t[4],t[5]},1);
        var r=g.GetComponent<Renderer>();
        var shader=Shader.Find("Unlit/Color");
        r.sharedMaterials=new[]{new Material(shader){color=Color.red},new Material(shader){color=Color.green}};
        o.Picture("scene29",c);
        var block=new MaterialPropertyBlock();
        block.SetColor("_Color",Color.blue);
        r.SetPropertyBlock(block,1);
        o.Picture("scene30",c);
        yield break;
    }
}
