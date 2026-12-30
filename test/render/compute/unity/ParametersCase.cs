using System.Collections;
using UnityEngine;
public static class ParametersCase {
    public static IEnumerator Run(Oracle o) {
        var shader=Resources.Load<ComputeShader>("Parameters");
        var k=shader.FindKernel("Parameters");
        using var b=new GraphicsBuffer(GraphicsBuffer.Target.Structured,4,4);
        shader.SetBuffer(k,Shader.PropertyToID("result"),b);
        shader.SetBool("enabledInput",true);
        shader.SetFloat(Shader.PropertyToID("amplitude"),3);
        shader.SetVector("tint",new Vector4(1,4,2,3));
        shader.SetMatrix("basis",Matrix4x4.Translate(Vector3.right*8));
        shader.SetFloats("weights",1,2,5,4);
        shader.SetInts("slots",1,5,7,3);
        shader.SetVectorArray("palette",new[]{Vector4.one,new Vector4(11,3,4,2)});
        shader.SetMatrixArray("transforms",new[]{Matrix4x4.identity,Matrix4x4.Translate(Vector3.forward*15)});
        shader.Dispatch(k,1,1,1);
        var data=new uint[4];
        b.GetData(data);
        o.Write("paramsData",data[0],data[1],data[2],data[3]);
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=data[0]==12 && data[1]==13 && data[2]==14 && data[3]==15 ? Color.green : Color.red;
        o.Picture("scene52",c);
        yield break;
    }
}
