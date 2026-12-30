using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class Attachments {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.enabled=false;
        c.orthographic=true;
        c.orthographicSize=1;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        var src=new RenderTexture(8,8,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        src.Create();
        Graphics.SetRenderTarget(src);
        GL.Clear(true,true,Color.red,.75f);
        var shader=Resources.Load<ComputeShader>("ReadPlane");
        var k=shader.FindKernel("ReadPlane");
        for(int i=0;i<2;i++) {
            var target=new RenderTexture(8,8,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear) {enableRandomWrite=true};
            target.Create();
            if(i==0) shader.SetTexture(k,"plane",src,0,RenderTextureSubElement.Color);
            else shader.SetTexture(k,Shader.PropertyToID("plane"),src,0,RenderTextureSubElement.Depth);
            shader.SetTexture(k,"result",target);
            shader.Dispatch(k,1,1,1);
            var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.transform.position=new Vector3((i-.5f)*1.2f,0,4);
            q.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Unlit/Texture")) {mainTexture=target};
        }
        Graphics.SetRenderTarget(null);
        o.Picture("scene107",c,1280,720);
        yield break;
    }
}
