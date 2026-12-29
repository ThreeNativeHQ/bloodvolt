using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Linq;
public static class Shaders {
    public static IEnumerator Run(Oracle o) {
        foreach(var name in new[]{"Unlit/Color","Standard","Legacy Shaders/Diffuse","Sprites/Default","Unlit/Texture","Unlit/Transparent"}) {
            var s=Shader.Find(name);
            var m=new Material(s);
            o.Write(name,s.GetPropertyCount(),s.passCount,s.subshaderCount,s.renderQueue,s.maximumLOD,m.passCount,m.rawRenderQueue,m.isVariant,m.doubleSidedGI,(int)m.globalIlluminationFlags,m.GetTag("RenderType",false,""),m.GetTexturePropertyNames());
            for(int j=0;j<s.subshaderCount;j++) o.Write(name+" sub "+j,s.GetPassCountInSubshader(j));
            for(int j=0;j<m.passCount;j++) o.Write(name+" pass "+j,m.GetPassName(j),m.FindPass(m.GetPassName(j)));
            for(int i=0;i<s.GetPropertyCount();i++) {
                var t=s.GetPropertyType(i);
                var id=s.GetPropertyNameId(i);
                var key=s.GetPropertyName(i);
                o.Write(name+" prop "+i,key,s.GetPropertyDescription(i),(int)t,(int)s.GetPropertyFlags(i),s.GetPropertyAttributes(i),
                    t==ShaderPropertyType.Texture?s.GetPropertyTextureDefaultName(i):"",
                    t==ShaderPropertyType.Texture?(int)s.GetPropertyTextureDimension(i):0,
                    t==ShaderPropertyType.Range?s.GetPropertyRangeLimits(i):Vector2.zero,
                    t==ShaderPropertyType.Range||t==ShaderPropertyType.Float?s.GetPropertyDefaultFloatValue(i):0,
                    t==ShaderPropertyType.Vector||t==ShaderPropertyType.Color?s.GetPropertyDefaultVectorValue(i):Vector4.zero,
                    s.FindPropertyIndex(key),Shader.PropertyIDToName(id)==key,Shader.TryConvertPropertyIDToName(id,out var read)&&read==key,
                    m.HasColor(id),m.HasVector(id),m.HasInt(id),m.HasFloat(id),m.HasInteger(id),m.HasMatrix(id),m.HasTexture(id));
            }
        }
        yield break;
    }
}
