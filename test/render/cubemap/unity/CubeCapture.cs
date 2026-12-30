using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class CubeCapture {
    public static IEnumerator Run(Oracle o) {
        var eye=new GameObject().AddComponent<Camera>();
        eye.enabled=false;
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=Color.black;
        var target=new RenderTexture(32,32,16) { dimension=TextureDimension.Cube };
        var dirs=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
        var colors=new[]{Color.red,Color.green,Color.blue,Color.white,Color.cyan,Color.magenta};
        var cubes=new GameObject[6];
        for(int i=0;i<6;i++) {
            var cube=cubes[i]=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position=dirs[i]*3;
            cube.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Unlit/Color")) {color=colors[i]};
        }
        if(!eye.RenderToCubemap(target,21) || !eye.RenderToCubemap(target,42)) throw new System.Exception("cube faces");
        var pixels=new Cubemap(32,TextureFormat.RGBA32,false);
        if(!eye.RenderToCubemap(pixels)) throw new System.Exception("readable cube");
        foreach(var cube in cubes) cube.SetActive(false);
        eye.orthographic=true;
        eye.orthographicSize=2;
        var quads=new GameObject[6];
        for(int i=0;i<6;i++) {
            var part=new Texture2D(32,32,TextureFormat.RGBA32,false);
            Graphics.CopyTexture(target,i,0,part,0,0);
            var q=quads[i]=GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.transform.position=new Vector3(i-2.5f,0,4);
            var m=new Material(Shader.Find("Unlit/Texture")) {mainTexture=part};
            m.mainTextureScale=Vector2.zero;
            m.mainTextureOffset=Vector2.one*.5f;
            q.GetComponent<Renderer>().sharedMaterial=m;
        }
        o.Picture("scene47",eye);
        for(int i=0;i<6;i++)
            quads[i].GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Unlit/Color")) { color=pixels.GetPixel((CubemapFace)i,16,16) };
        o.Picture("scene53",eye);
        foreach(var q in quads) q.SetActive(false);
        target.Release();
        yield break;
    }
}
