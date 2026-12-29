using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Collections.Generic;
public static class Targets {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        var target=new RenderTexture(64,32,16);
        target.Create();
        c.SetTargetBuffers(target.colorBuffer,target.depthBuffer);
        o.Write("target",c.targetTexture==target,c.pixelWidth,c.pixelHeight,c.reflectionProbeRendered==null);
        var m=new Material(Shader.Find("Standard"));
        var b=new MaterialPropertyBlock();
        m.SetTexture("_MainTex",target,RenderTextureSubElement.Color);
        b.SetTexture("_MainTex",target,RenderTextureSubElement.Color);
        Shader.SetGlobalTexture("_Lane",target,RenderTextureSubElement.Color);
        o.Write("textures",m.GetTexture("_MainTex")==target,b.GetTexture("_MainTex")==target,Shader.GetGlobalTexture("_Lane")==target);
        var local=new LocalKeyword(m.shader,"_EMISSION");
        m.SetKeyword(local,true);
        var global=GlobalKeyword.Create("LANE_ON");
        Shader.SetKeyword(global,true);
        o.Write("keywords",m.IsKeywordEnabled(local),m.enabledKeywords.Length,Shader.IsKeywordEnabled(global),System.Array.IndexOf(Shader.enabledGlobalKeywords,global)>=0,System.Array.IndexOf(Shader.globalKeywords,global)>=0);
        Shader.SetKeyword(global,false);
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var r=cube.GetComponent<Renderer>();
        var list=new List<ReflectionProbeBlendInfo>();
        r.GetClosestReflectionProbes(list);
        o.Write("renderer",list.Count,r.isVisible);
        c.targetTexture=target;
        c.enabled=false;
        cube.transform.position=Vector3.forward*4;
        var calls=0;
        Camera.CameraCallback first=cam=>{ if(cam==c) calls=calls*10+1; };
        Camera.CameraCallback second=cam=>{ if(cam==c) calls=calls*10+2; };
        Camera.CameraCallback third=cam=>{ if(cam==c) calls=calls*10+3; };
        Camera.onPreCull+=first;
        Camera.onPreRender+=second;
        Camera.onPostRender+=third;
        c.Render();
        Camera.onPreCull-=first;
        Camera.onPreRender-=second;
        Camera.onPostRender-=third;
        o.Write("render",calls,r.isVisible);
        c.targetTexture=null;
        target.Release();
        yield break;
    }
}
