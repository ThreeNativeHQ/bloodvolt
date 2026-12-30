using System.Collections;
using UnityEngine;

public static class Buffers {
    public static IEnumerator Run(Oracle o) {
        var g = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 4, 4);
        var c = new ComputeBuffer(4, 4);
        var input = new int[]{7, 8, 9, 10};
        var output = new int[4];
        g.SetData(input);
        g.SetData(input, 1, 2, 2);
        g.GetData(output);
        o.Write("graphics",g.IsValid(),g.count,g.stride,(int)g.target,(int)g.usageFlags,output[0],output[1],output[2],output[3]);
        c.SetData(output);
        c.SetData(input, 2, 0, 2);
        c.GetData(output, 1, 0, 3);
        o.Write("compute",c.IsValid(),c.count,c.stride,output[0],output[1],output[2],output[3]);
        c.Release();
        g.Dispose();
        o.Write("released",c.IsValid(),g.IsValid());
        yield break;
    }
}
