using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
public static class Advanced {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.aspect=1.5f;
        c.farClipPlane=50;
        var plane=new Vector4(.1f,.2f,-1,-1);
        o.Write("oblique",c.CalculateObliqueMatrix(plane));
        c.orthographic=true;
        o.Write("ortho",c.CalculateObliqueMatrix(plane));
        c.overrideSceneCullingMask=77;
        Camera.SetupCurrent(c);
        o.Write("camera",Camera.current==c,c.overrideSceneCullingMask==77,c.isProcessingRenderRequest,c.scene.IsValid());
        Camera.SetupCurrent(null);
        var eye=Camera.StereoscopicEye.Left;
        c.SetStereoViewMatrix(eye,Matrix4x4.Translate(Vector3.right));
        c.SetStereoProjectionMatrix(eye,Matrix4x4.Scale(Vector3.one*4));
        o.Write("stereo",c.GetStereoViewMatrix(eye).m03,c.GetStereoProjectionMatrix(eye).m00,c.GetStereoNonJitteredProjectionMatrix(eye).m00);
        c.ResetStereoProjectionMatrices();
        c.ResetStereoViewMatrices();
        o.Write("reset",c.GetStereoViewMatrix(eye).m03,c.GetStereoProjectionMatrix(eye).m00);
        var b=new MaterialPropertyBlock();
        b.CopyProbeOcclusionArrayFrom(new[]{new Vector4(1,2,3,4)});
        var sh=new SphericalHarmonicsL2();
        for(int i=0;i<27;i++) sh[i/9,i%9]=i;
        b.CopySHCoefficientArraysFrom(new[]{sh});
        foreach(var key in new[]{"unity_ProbesOcclusion","unity_SHAr","unity_SHAg","unity_SHAb","unity_SHBr","unity_SHBg","unity_SHBb","unity_SHC"}) {
            var values=b.GetVectorArray(key);
            o.Write(key,values==null?Vector4.zero:values[0]);
        }
        var m=new Material(Shader.Find("Standard"));
        o.Write("shader",m.shader.GetDependency("Absent")==null,m.shader.FindTextureStack(1,out var stack,out var layer),m.HasBuffer("_MainTex"),m.HasConstantBuffer("_MainTex"),b.HasBuffer("_MainTex"),b.HasConstantBuffer("_MainTex"));
        o.Write("variant",m.parent==null,m.IsPropertyLocked("_Color"),m.IsPropertyLockedByAncestor("_Color"),m.IsPropertyOverriden("_Color"),m.IsChildOf(m));
        m.SetFloat("_Glossiness",.2f);
        m.SetColor("_Color",Color.red);
        o.Write("names",m.GetPropertyNames(MaterialPropertyType.Float),m.GetPropertyNames(MaterialPropertyType.Vector));
        yield break;
    }
}
