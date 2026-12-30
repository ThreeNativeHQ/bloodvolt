using System.Collections;
using UnityEngine;

public static class BufferViews {
    public static IEnumerator Run(Oracle o) {
        using var a = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 4, 4);
        using var b = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 4, 4);
        var first = a.bufferHandle;
        var second = b.bufferHandle;
        o.Write("handles", first.value != 0, first == a.bufferHandle, first != second,
            first.Equals(second), first.CompareTo(a.bufferHandle),
            System.Math.Sign(first.CompareTo(second)) == -System.Math.Sign(second.CompareTo(first)));

        using var counter = new ComputeBuffer(8, 4, ComputeBufferType.Append);
        using var args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 5, 4);
        var indexed = new GraphicsBuffer.IndirectDrawIndexedArgs {
            indexCountPerInstance=6, instanceCount=1, startIndex=3, baseVertexIndex=2, startInstance=4
        };
        args.SetData(new[]{indexed});
        counter.SetCounterValue(7);
        GraphicsBuffer.CopyCount(counter, args, 4);
        var result = new uint[5];
        args.GetData(result);
        o.Write("indexed", GraphicsBuffer.IndirectDrawIndexedArgs.size, result[0], result[1],
            result[2], result[3], result[4]);

        var draw = new GraphicsBuffer.IndirectDrawArgs {
            vertexCountPerInstance=12, instanceCount=2, startVertex=4, startInstance=5
        };
        using var direct = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 4, 4);
        direct.SetData(new[]{draw});
        var words = new uint[4];
        direct.GetData(words);
        o.Write("draw", GraphicsBuffer.IndirectDrawArgs.size, words[0], words[1], words[2], words[3]);

        using var writable = new GraphicsBuffer(GraphicsBuffer.Target.Structured,
            GraphicsBuffer.UsageFlags.LockBufferForWrite, 4, 4);
        var mapped = writable.LockBufferForWrite<uint>(1, 2);
        mapped[0]=71;
        mapped[1]=81;
        writable.UnlockBufferAfterWrite<uint>(2);
        writable.GetData(words, 0, 1, 2);
        o.Write("write", (int)writable.usageFlags, words[0], words[1]);

        using var dynamicBuffer = new ComputeBuffer(4, 4, ComputeBufferType.Default, ComputeBufferMode.SubUpdates);
        var region = dynamicBuffer.BeginWrite<uint>(1, 2);
        region[0]=37;
        region[1]=38;
        dynamicBuffer.EndWrite<uint>(2);
        dynamicBuffer.GetData(words, 0, 1, 2);
        o.Write("subUpdates", words[0], words[1]);
        using var counts=new GraphicsBuffer(GraphicsBuffer.Target.Counter,8,4);
        using var work=new ComputeBuffer(4,4,ComputeBufferType.IndirectArguments);
        counts.SetCounterValue(5);
        ComputeBuffer.CopyCount(counter,work,0);
        GraphicsBuffer.CopyCount(counts,work,4);
        GraphicsBuffer.CopyCount(counter,work,8);
        GraphicsBuffer.CopyCount(counts,direct,12);
        work.GetData(words,0,0,3);
        direct.GetData(words,3,3,1);
        o.Write("counts",words[0],words[1],words[2],words[3]);
        using var source=new GraphicsBuffer(GraphicsBuffer.Target.Structured|GraphicsBuffer.Target.CopySource,4,4);
        using var dest=new GraphicsBuffer(GraphicsBuffer.Target.Structured|GraphicsBuffer.Target.CopyDestination,4,4);
        source.SetData(words);
        Graphics.CopyBuffer(source,dest);
        source.Release();
        work.Dispose();
        var copied=new uint[4];
        dest.GetData(copied);
        o.Write("copied",copied[0],copied[1],copied[2],copied[3],source.IsValid(),work.IsValid());
        yield break;
    }
}
