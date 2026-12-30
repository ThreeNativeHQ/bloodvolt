using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Collections.Generic;
public static class Overloads {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.cullingMask=1<<3;
        c.backgroundColor=Color.black;
        c.orthographic=true;
        c.orthographicSize=2;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.SetActive(false);
        var mesh=q.GetComponent<MeshFilter>().sharedMesh;
        var m=new Material(Shader.Find("Unlit/Color")) {color=Color.red};
        var block=new MaterialPropertyBlock();
        block.SetColor("_Color",Color.green);
        Graphics.DrawMesh(mesh,Matrix4x4.Translate(new Vector3(-2,0,5)),m,3,c,0,block,false,false);
        Graphics.DrawMesh(mesh,new Vector3(-1,0,5),Quaternion.identity,m,3,c,0,block,true);
        Graphics.DrawMesh(mesh,Matrix4x4.Translate(new Vector3(0,0,5)),m,1,c);
        var lit=new Material(Shader.Find("Standard")) {color=Color.black,enableInstancing=true};
        lit.EnableKeyword("_EMISSION");
        lit.SetColor("_EmissionColor",Color.white);
        var matrices=new List<Matrix4x4>{Matrix4x4.Translate(new Vector3(1,0,5)),Matrix4x4.Translate(new Vector3(2,0,5))};
        Graphics.DrawMeshInstanced(mesh,0,lit,matrices,new MaterialPropertyBlock(),ShadowCastingMode.Off,false,3,c);
        o.Picture("scene51",c);
        yield return null;
    }
}
