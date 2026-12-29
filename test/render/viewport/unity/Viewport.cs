using System.Collections;
using UnityEngine;
public static class Viewport {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.backgroundColor=new Color32(49,77,121,255);
        c.clearFlags=CameraClearFlags.SolidColor;
        c.rect=new Rect(.25f,.25f,.5f,.5f);
        c.aspect=16f/9;
        c.orthographic=true;
        c.orthographicSize=2;
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.transform.position=Vector3.forward*5;
        g.transform.localScale=Vector3.one*2;
        g.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Unlit/Color")) { color=Color.red };
        o.Picture("scene28",c);
        yield break;
    }
}
