using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Long outputs of one input, in the form of the other cases: [inputs, results], both flat numbers.
public static class Sequences {
    static readonly int[] Seeds = { 0, 1, 42, -1, int.MaxValue };

    static void Random_(Oracle o, string id, int count, System.Action<List<object>> draw) {
        var cases = new List<object>();
        foreach (var seed in Seeds) {
            Random.InitState(seed);
            var got = new List<object>();
            for (var i = 0; i < count; i++) draw(got);
            cases.Add(new object[] { new object[] { seed }, got });
        }
        o.Write(id, cases);
    }
    static void Add(List<object> to, params float[] values) { foreach (var v in values) to.Add(v); }

    public static IEnumerator Run(Oracle o) {
        Random_(o, "Random.value", 1000, got => got.Add(Random.value));
        Random_(o, "Random.Range", 1000, got => got.Add(Random.Range(-3f, 7f)));
        Random_(o, "Random.Range#int", 1000, got => got.Add(Random.Range(-10, 10)));
        Random_(o, "Random.Range#edges", 50, got => { got.Add(Random.Range(10, -10)); got.Add(Random.Range(5, 5)); got.Add(Random.Range(int.MinValue, int.MaxValue)); Add(got, Random.Range(7f, -3f)); });
        Random_(o, "Random.insideUnitSphere", 1000, got => { var v = Random.insideUnitSphere; Add(got, v.x, v.y, v.z); });
        Random_(o, "Random.rotation", 1000, got => { var v = Random.rotation; Add(got, v.x, v.y, v.z, v.w); });
        Random_(o, "Random.ColorHSV", 1000, got => { var c = Random.ColorHSV(); Add(got, c.r, c.g, c.b, c.a); });
        Random_(o, "Random.ColorHSV#ranges", 100, got => {
            foreach (var c in new[] { Random.ColorHSV(0.2f, 0.4f), Random.ColorHSV(0.2f, 0.4f, 0.5f, 0.6f), Random.ColorHSV(0.2f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f), Random.ColorHSV(0.2f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.1f, 0.3f) }) Add(got, c.r, c.g, c.b, c.a);
        });
        Random_(o, "Random.onUnitSphere", 200, got => { var v = Random.onUnitSphere; Add(got, v.x, v.y, v.z); });
        Random_(o, "Random.insideUnitCircle", 200, got => { var v = Random.insideUnitCircle; Add(got, v.x, v.y); });
        Random_(o, "Random.onUnitCircle", 200, got => { var v = Random.onUnitCircle; Add(got, v.x, v.y); });
        Random_(o, "Random.rotationUniform", 200, got => { var v = Random.rotationUniform; Add(got, v.x, v.y, v.z, v.w); });
        Random_(o, "Random.state", 20, got => { var saved = Random.state; Add(got, Random.value, Random.value); Random.state = saved; Add(got, Random.value, Random.value, Random.value); });
        PoseTransform(o);
        yield break;
    }

    // Pose.GetTransformedBy(Transform) with a scaled transform. The values are those of poseTransform in sequences.blood.
    static void PoseTransform(Oracle o) {
        var got = new List<object>();
        var go = new GameObject();
        go.transform.localScale = new Vector3(2, 3, 4);
        for (var i = 0; i < 20; i++) {
            go.transform.position = new Vector3(i, 1 - i, 0.5f * i);
            go.transform.rotation = Quaternion.Euler(11 * i, 23 * i, 37 * i);
            var p = new Pose(new Vector3(1 + i, 2, -3), Quaternion.Euler(5 * i, -7 * i, 13)).GetTransformedBy(go.transform);
            Add(got, p.position.x, p.position.y, p.position.z, p.rotation.x, p.rotation.y, p.rotation.z, p.rotation.w);
        }
        Object.DestroyImmediate(go);
        o.Write("Pose.GetTransformedBy", new List<object> { new object[] { new object[0], got } });
    }
}
