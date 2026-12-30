using System.Collections;
using UnityEngine;

public static class ComputeCase {
    public static IEnumerator Run(Oracle o) {
        var shader=Resources.Load<ComputeShader>("Accumulate");
        int k=shader.FindKernel("Accumulate");
        shader.GetKernelThreadGroupSizes(k,out uint x,out uint y,out uint z);
        using var b=new ComputeBuffer(4,4);
        b.SetData(new uint[]{1,2,3,4});
        shader.SetBuffer(k,"counters",b);
        shader.SetInt("stepSize",5);
        shader.Dispatch(k,2,1,1);
        using var args=new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments,4,4);
        args.SetData(new uint[]{0,1,1,1});
        shader.DispatchIndirect(k,args,4);
        var data=new uint[4];
        b.GetData(data);
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=shader.HasKernel("Accumulate") && !shader.HasKernel("Missing") &&
            shader.IsSupported(k) && x==2 && y==1 && z==1 &&
            data[0]==11 && data[1]==14 && data[2]==10 && data[3]==12 ? Color.green : Color.red;
        o.Picture("scene45",c);
        yield break;
    }
}
