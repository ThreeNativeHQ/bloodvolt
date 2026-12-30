// The public reflection of the material that immediate drawing uses.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public static class Colored {
    public static IEnumerator Run(Oracle o) {
        var s = Shader.Find("Hidden/Internal-Colored");
        var m = new Material(s);
        var rows = new List<object>();
        for (var i = 0; i < s.GetPropertyCount(); i++) {
            var t = s.GetPropertyType(i);
            var name = s.GetPropertyName(i);
            rows.Add(new object[] { name, s.GetPropertyDescription(i), (int)t, (int)s.GetPropertyFlags(i), string.Join(";", s.GetPropertyAttributes(i)),
                (int)t == 0 ? s.GetPropertyDefaultVectorValue(i) : new Vector4(), (int)t == 2 || (int)t == 3 ? s.GetPropertyDefaultFloatValue(i) : 0 });
        }
        o.Write("properties", rows);
        o.Write("counts", s.passCount, s.subshaderCount, s.renderQueue, m.passCount, m.renderQueue);
        o.Write("pass", m.GetPassName(0), m.GetTag("RenderType", false, ""));
        yield break;
    }
}
