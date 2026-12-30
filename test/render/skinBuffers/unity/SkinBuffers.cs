using System.Collections;
using UnityEngine;

public static class SkinBuffers {
    public static IEnumerator Run(Oracle o) {
        var rig=new GameObject();
        rig.transform.position=Vector3.forward*5;
        var bone=new GameObject().transform;
        bone.SetParent(rig.transform,false);
        var r=rig.AddComponent<SkinnedMeshRenderer>();
        var mesh=new Mesh { vertices=new[]{Vector3.zero,Vector3.up,Vector3.right},triangles=new[]{0,1,2} };
        var w=new BoneWeight {weight0=1};
        mesh.bindposes=new[]{Matrix4x4.identity};
        mesh.boneWeights=new[]{w,w,w};
        r.sharedMesh=mesh;
        r.bones=new[]{bone};
        r.rootBone=rig.transform;
        r.updateWhenOffscreen=true;
        r.sharedMaterial=new Material(Shader.Find("Unlit/Color"));
        r.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
        var camera=new GameObject().AddComponent<Camera>();
        camera.enabled=false;
        camera.depthTextureMode=DepthTextureMode.MotionVectors;
        yield return null;
        camera.Render();
        bone.localPosition=Vector3.right;
        yield return null;
        camera.Render();
        using var current=r.GetVertexBuffer();
        using var previous=r.GetPreviousVertexBuffer();
        o.Write("skinAvailable",current!=null,previous!=null);
        if(current!=null) {
            var data=new float[current.count*current.stride/4];
            current.GetData(data);
            o.Write("skinCurrent",current.count,current.stride,data[0],data[1],data[2]);
        }
        if(previous!=null) {
            var data=new float[previous.count*previous.stride/4];
            previous.GetData(data);
            o.Write("skinPrevious",previous.count,previous.stride,data[0],data[1],data[2]);
        }
    }
}
