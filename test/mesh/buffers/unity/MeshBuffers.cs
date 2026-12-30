using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class MeshBuffers {
    static void Dump(Oracle o, string key, GraphicsBuffer b) {
        using (b) {
            if (b == null) { o.Write(key, false); return; }
            var data = new uint[b.count*b.stride/4];
            b.GetData(data);
            o.Write(key, (int)b.target, b.count, b.stride, data);
        }
    }
    public static IEnumerator Run(Oracle o) {
        var m = new Mesh { vertices = new[]{Vector3.zero,Vector3.right,Vector3.up}, triangles = new[]{0,1,2} };
        o.Write("defaults", (int)m.vertexBufferTarget, (int)m.indexBufferTarget);
        m.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
        m.indexBufferTarget |= GraphicsBuffer.Target.Raw;
        using (var v = m.GetVertexBuffer(0))
        using (var i = m.GetIndexBuffer())
            o.Write("targets", (int)m.vertexBufferTarget, (int)m.indexBufferTarget, (int)v.target, (int)i.target);
        m.bindposes = new[]{Matrix4x4.identity,Matrix4x4.identity};
        var w = new BoneWeight { weight0=.75f, weight1=.25f, boneIndex0=1 };
        m.boneWeights = new[]{w,new BoneWeight { weight0=1 },w};
        foreach (var layout in new[]{SkinWeights.OneBone,SkinWeights.TwoBones,SkinWeights.FourBones})
            Dump(o, layout.ToString(), m.GetBoneWeightBuffer(layout));
        m.AddBlendShapeFrame("a",100,new[]{Vector3.right,Vector3.zero,Vector3.up},null,null);
        m.AddBlendShapeFrame("b",100,new[]{Vector3.forward,Vector3.zero,Vector3.zero},null,null);
        for (int i=0;i<2;i++) {
            var r = m.GetBlendShapeBufferRange(i);
            o.Write("range"+i,r.startIndex,r.endIndex);
        }
        Dump(o,"default",m.GetBlendShapeBuffer());
        Dump(o,"shape",m.GetBlendShapeBuffer(BlendShapeBufferLayout.PerShape));
        Dump(o,"vertex",m.GetBlendShapeBuffer(BlendShapeBufferLayout.PerVertex));
        yield break;
    }
}
