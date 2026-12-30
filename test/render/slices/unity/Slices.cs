using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class Slices {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.orthographic=true;
        c.orthographicSize=1;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        var m=new Material(Shader.Find("Unlit/Texture"));
        var src=new Texture2D(2,2,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        src.SetPixels(new[]{Color.red,Color.green,Color.blue,Color.white});
        src.Apply();
        var array=new RenderTexture(32,32,0) {dimension=TextureDimension.Tex2DArray,volumeDepth=3,filterMode=FilterMode.Point};
        array.Create();
        Graphics.Blit(src,array,m,0,1);
        Graphics.BlitMultiTap(src,array,m,2,new Vector2(1,0));
        for(int i=0;i<3;i++) {
            var target=new RenderTexture(32,32,0) {filterMode=FilterMode.Point};
            target.Create();
            if(i==0) Graphics.Blit(array,target,1,0);
            if(i==1) Graphics.Blit(array,target,new Vector2(-1,1),Vector2.right,1,0);
            if(i==2) Graphics.CopyTexture(array,2,target,0);
            var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.transform.position=new Vector3((i-1)*1.1f,0,4);
            q.GetComponent<Renderer>().sharedMaterial=new Material(m) {mainTexture=target};
        }
        o.Picture("scene106",c,1280,720);
        yield break;
    }
}
