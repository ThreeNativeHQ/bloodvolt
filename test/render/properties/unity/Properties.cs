using UnityEngine;
using System.Collections;

public static class Properties {
    public static IEnumerator Run(Oracle o) {
        var id=Shader.PropertyToID("_LaneScalar");
        Shader.SetGlobalFloat("_LaneScalar",2.75f);
        Shader.SetGlobalInt("_LaneInt",-7);
        Shader.SetGlobalInteger("_LaneInteger",16777219);
        o.Write("scalar",id==Shader.PropertyToID("_LaneScalar"),id!=Shader.PropertyToID("_LaneInt"),Shader.GetGlobalFloat(id),Shader.GetGlobalInt("_LaneScalar"),Shader.GetGlobalFloat("_LaneInt"),Shader.GetGlobalInt("_LaneInt"),Shader.GetGlobalInteger("_LaneInteger")==16777219);
        Shader.SetGlobalColor("_LaneColor",new Color(.2f,.3f,.4f,.5f));
        Shader.SetGlobalVector("_LaneVector",new Vector4(1,2,3,4));
        Shader.SetGlobalMatrix("_LaneMatrix",Matrix4x4.Translate(Vector3.one));
        o.Write("vectors",Shader.GetGlobalColor("_LaneColor"),Shader.GetGlobalVector("_LaneColor"),Shader.GetGlobalColor("_LaneVector"),Shader.GetGlobalMatrix("_LaneMatrix").m03);
        var rt=new RenderTexture(32,32,16);
        Shader.SetGlobalTexture("_LaneTex",Texture2D.whiteTexture);
        o.Write("texture",Shader.GetGlobalTexture("_LaneTex")==Texture2D.whiteTexture);
        rt.Create();
        rt.SetGlobalShaderProperty("_LaneTex");
        o.Write("target",Shader.GetGlobalTexture("_LaneTex")==rt,Shader.GetGlobalTexture("_LaneTex")==null,Shader.GetGlobalTexture("_LaneTex")==Texture2D.whiteTexture);
        var c=new GameObject().AddComponent<Camera>();
        c.targetTexture=rt;
        c.aspect=2;
        c.ResetAspect();
        o.Write("lens",Camera.FieldOfViewToFocalLength(60,24),Camera.FocalLengthToFieldOfView(50,24),c.aspect,c.scaledPixelWidth,c.scaledPixelHeight);
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var r=cube.GetComponent<Renderer>();
        r.localBounds=new Bounds(Vector3.one,Vector3.one*2);
        r.bounds=new Bounds(Vector3.up,Vector3.one*5);
        cube.transform.position=Vector3.right;
        o.Write("custom",r.bounds.center,r.bounds.size);
        r.ResetBounds();
        o.Write("reset",r.bounds.center,r.bounds.size);
        r.ResetLocalBounds();
        o.Write("local",r.localBounds.center,r.localBounds.size);
        var group=new GameObject().AddComponent<LODGroup>();
        var lod=new LOD(.4f,new[]{r});
        lod.fadeTransitionWidth=.25f;
        group.SetLODs(new[]{lod});
        group.RecalculateBounds();
        var copy=group.GetLODs()[0];
        o.Write("lod",group.lodCount,copy.screenRelativeTransitionHeight,copy.fadeTransitionWidth,copy.renderers[0]==r,group.localReferencePoint,group.size,group.enabled,(int)group.fadeMode,group.animateCrossFading,group.lastLODBillboard,LODGroup.crossFadeAnimationDuration);
        c.targetTexture=null;
        rt.Release();
        yield break;
    }
}
