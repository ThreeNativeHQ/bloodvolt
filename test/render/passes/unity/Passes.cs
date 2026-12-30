using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
public static class Passes {
    public static IEnumerator Run(Oracle o) {
        var s=Shader.Find("Standard");
        var m=new Material(s);
        o.Write("passNames",s.FindPassTagValue(0,new ShaderTagId("LightMode")).name,s.FindPassTagValue(1,new ShaderTagId("LightMode")).name,s.FindPassTagValue(2,new ShaderTagId("LightMode")).name,s.FindPassTagValue(3,new ShaderTagId("LightMode")).name,s.FindPassTagValue(4,new ShaderTagId("LightMode")).name);
        o.Write("tags",s.FindPassTagValue(0,new ShaderTagId("LightMode")).name=="ForwardBase",s.FindSubshaderTagValue(0,new ShaderTagId("RenderType")).name=="Opaque",s.keywordSpace.FindKeyword("_EMISSION").isValid);
        m.SetPropertyLock("_Color",true);
        o.Write("lock",m.IsPropertyLocked("_Color"));
        m.SetPropertyLock("_Color",false);
        var child=new Material(s);
        child.parent=m;
        child.color=Color.red;
        o.Write("child",child.isVariant,child.IsChildOf(m),child.IsPropertyOverriden("_Color"),child.color);
        child.ApplyPropertyOverride(m,"_Color",false);
        o.Write("apply",m.color);
        child.color=Color.blue;
        child.RevertPropertyOverride("_Color");
        o.Write("revert",child.color);
        child.color=Color.green;
        child.RevertAllPropertyOverrides();
        o.Write("all",child.color);
        var camera=new GameObject().AddComponent<Camera>();
        o.Write("initialVP",camera.previousViewProjectionMatrix);
        o.Write("gpu",GL.GetGPUProjectionMatrix(camera.projectionMatrix,false),GL.GetGPUProjectionMatrix(camera.projectionMatrix,true));
        camera.enabled=false;
        camera.aspect=1.5f;
        camera.targetTexture=new RenderTexture(64,32,16);
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.position=Vector3.forward*5;
        var r=cube.GetComponent<Renderer>();
        var group=cube.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.5f,new[]{r})});
        group.RecalculateBounds();
        group.ForceLOD(0);
        camera.Render();
        yield return null;
        camera.Render();
        o.Write("force",r.isVisible,camera.previousViewProjectionMatrix.m00);
        cube.SetActive(false);
        camera.targetTexture.Release();
        yield break;
    }
}
