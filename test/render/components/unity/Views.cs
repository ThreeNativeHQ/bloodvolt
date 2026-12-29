using UnityEngine;
using System.Collections;

public static class Views {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject("View").AddComponent<Camera>();
        c.tag="MainCamera";
        c.targetTexture=new RenderTexture(640,360,24);
        c.aspect=640f/360;
        c.transform.position=new Vector3(1,2,3);
        c.transform.rotation=Quaternion.Euler(0,30,0);
        c.depth=3;
        o.Write("camera",c==Camera.main,c.depth,c.enabled,Camera.VerticalToHorizontalFieldOfView(60,c.aspect),Camera.HorizontalToVerticalFieldOfView(60,c.aspect));
        foreach(bool ortho in new[]{false,true}){
            c.orthographic=ortho;
            var ray=c.ScreenPointToRay(new Vector3(200,90,0));
            var other=c.ViewportPointToRay(new Vector3(.7f,.4f,0));
            o.Write("rays"+ortho,ray.origin,ray.direction,other.origin,other.direction);
        }
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.position=new Vector3(-1,2,6);
        cube.transform.localScale=new Vector3(2,1,3);
        cube.transform.rotation=Quaternion.Euler(0,30,0);
        var r=cube.GetComponent<Renderer>();
        r.sortingOrder=12;
        o.Write("bounds",r==cube.GetComponent<MeshRenderer>(),r.enabled,r.localBounds.center,r.localBounds.size,r.bounds.center,r.bounds.size,r.sortingOrder,r.isPartOfStaticBatch);
        r.enabled=false;
        o.Write("disabled",r.enabled);
        c.targetTexture.Release();
        yield break;
    }
}
