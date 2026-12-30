using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class ResourcesCase {
    public static IEnumerator Run(Oracle o) {
        o.Write("target", (int)GraphicsBuffer.Target.Append, (int)GraphicsBuffer.Target.Constant,
            (int)GraphicsBuffer.Target.CopyDestination, (int)GraphicsBuffer.Target.CopySource,
            (int)GraphicsBuffer.Target.Counter, (int)GraphicsBuffer.Target.Index,
            (int)GraphicsBuffer.Target.IndirectArguments, (int)GraphicsBuffer.Target.Raw,
            (int)GraphicsBuffer.Target.Structured, (int)GraphicsBuffer.Target.Vertex);
        o.Write("usage", (int)GraphicsBuffer.UsageFlags.LockBufferForWrite, (int)GraphicsBuffer.UsageFlags.None);
        o.Write("type", (int)ComputeBufferType.Append,(int)ComputeBufferType.Constant,
            (int)ComputeBufferType.Counter,(int)ComputeBufferType.Default,(int)ComputeBufferType.IndirectArguments,
            (int)ComputeBufferType.Raw,(int)ComputeBufferType.Structured);
        o.Write("mode", (int)ComputeBufferMode.Dynamic,(int)ComputeBufferMode.Immutable,(int)ComputeBufferMode.SubUpdates);
        var m=new Material(Shader.Find("Standard"));
        using var a=new GraphicsBuffer(GraphicsBuffer.Target.Structured, 4, 4);
        using var b=new GraphicsBuffer(GraphicsBuffer.Target.Constant, 4, 4);
        m.SetBuffer("_Data", a);
        m.SetConstantBuffer(Shader.PropertyToID("_Constants"), b, 0, 16);
        o.Write("material", m.GetBuffer("_Data")==a.bufferHandle,
            m.GetConstantBuffer("_Constants")==b.bufferHandle, m.GetBuffer("_Missing").value==0);
        var mesh=new Mesh();
        mesh.vertices=new[]{Vector3.zero, Vector3.right, Vector3.up};
        mesh.triangles=new[]{0,1,2};
        using var v=mesh.GetVertexBuffer(0);
        using var t=mesh.GetIndexBuffer();
        var vertices=new Vector3[3];
        v.GetData(vertices);
        var indices=new ushort[3];
        t.GetData(indices);
        o.Write("vertex", v.count,v.stride,vertices[0],vertices[1],vertices[2]);
        o.Write("index", t.count,t.stride,indices[0],indices[1],indices[2]);
        yield break;
    }
}
