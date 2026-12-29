using UnityEngine;
using System.Collections;
public static class Settings {
    public static IEnumerator Run(Oracle o) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var r=g.GetComponent<MeshRenderer>();
        r.SetShaderUserValue(45);
        o.Write("mesh",r.GetShaderUserValue(),r.subMeshStartIndex,(int)r.receiveGI,r.scaleInLightmap,r.stitchLightmapSeams,r.additionalVertexStreams==null,(int)r.globalIlluminationMeshLod);
        o.Write("renderer",r.forceRenderingOff,r.isLOD0,r.lodGroupMask,r.rendererPriority,r.renderingLayerMask,(int)r.forceMeshLod,r.meshLodSelectionBias,r.lightmapIndex,r.lightmapScaleOffset,r.receiveShadows,r.staticShadowCaster,(int)r.shadowCastingMode,(int)r.motionVectorGenerationMode,(int)r.lightProbeUsage,(int)r.reflectionProbeUsage);
        var c=new GameObject().AddComponent<Camera>();
        o.Write("camera",c.allowHDR,c.allowMSAA,c.allowDynamicResolution,c.forceIntoRenderTexture,c.nearClipPlane,c.eventMask,c.targetDisplay,(int)c.clearFlags,c.backgroundColor,c.usePhysicalProperties,c.sensorSize,c.lensShift,c.focalLength,c.iso,c.shutterSpeed,c.aperture,c.focusDistance,c.bladeCount,c.curvature,c.barrelClipping,c.anamorphism,(int)c.gateFit);
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Texture2D.whiteTexture;
        mat.mainTextureOffset=new Vector2(.2f,.4f);
        mat.mainTextureScale=new Vector2(3,4);
        mat.enableInstancing=true;
        mat.SetVector("_Color",new Vector4(1,2,3,4));
        o.Write("material",mat.mainTexture==Texture2D.whiteTexture,mat.GetTextureOffset("_MainTex"),mat.GetTextureScale("_MainTex"),mat.enableInstancing,mat.GetVector("_Color"),mat.HasProperty("_MainTex"),mat.HasProperty("_Unknown"),mat.HasColor("_Color"),mat.HasTexture("_MainTex"),mat.HasFloat("_Glossiness"),mat.shader==Shader.Find("Standard"),mat.shader.renderQueue,mat.shader.isSupported);
        var b=new MaterialPropertyBlock();
        b.SetVector("_Vec",Vector4.one);
        b.SetTexture("_Tex",Texture2D.whiteTexture);
        b.SetInteger("_Integer",12);
        b.SetInt("_Int",5);
        b.SetMatrix("_M",Matrix4x4.identity);
        o.Write("block",b.GetVector("_Vec"),b.GetTexture("_Tex")==Texture2D.whiteTexture,b.GetInteger("_Integer"),b.GetInt("_Int"),b.GetMatrix("_M").m11,b.HasProperty("_Vec"),b.HasColor("_Vec"),b.HasVector("_Vec"),b.HasFloat("_Int"),b.HasInteger("_Integer"),b.HasMatrix("_M"),b.HasTexture("_Tex"));
        yield break;
    }
}
