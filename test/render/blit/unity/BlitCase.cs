using System.Collections;
using UnityEngine;

public static class BlitCase {
    public static IEnumerator Run(Oracle o) {
        var src=new Texture2D(2,2,TextureFormat.RGBA32,false);
        src.filterMode=FilterMode.Point;
        src.SetPixels(new[]{Color.red,Color.green,Color.blue,Color.white});
        src.Apply();
        var dst=new RenderTexture(64,64,0) { filterMode=FilterMode.Point };
        Graphics.Blit(src,dst);
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.orthographic=true;
        c.orthographicSize=1;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.position=Vector3.forward*5;
        q.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Unlit/Texture")) { mainTexture=dst };
        o.Picture("scene46",c);
        q.SetActive(false);
        dst.Release();
        yield break;
    }
}
