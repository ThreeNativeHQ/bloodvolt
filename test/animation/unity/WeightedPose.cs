using System.Collections;
using UnityEngine;

public static class WeightedPose {
    public static IEnumerator Run(Oracle o) {
        var go = new GameObject("Joint");
        var clip = new AnimationClip { legacy = true };
        var curve = new AnimationCurve(
            new Keyframe(0, 0, 0, 0, 0, 0) { weightedMode = WeightedMode.Out },
            new Keyframe(1, 1, 0, 0, 1, 0) { weightedMode = WeightedMode.In });
        clip.SetCurve("", typeof(Transform), "localPosition.x", curve);
        foreach (float t in new[] { .000125f, .001f, .008f, .027f, .125f }) {
            clip.SampleAnimation(go, t);
            o.Write("pose" + Mathf.RoundToInt(t * 1000000), curve.Evaluate(t), go.transform.localPosition.x);
        }
        var light = go.AddComponent<Light>();
        clip.SetCurve("", typeof(Light), "m_Intensity", new AnimationCurve(
            new Keyframe(0, 2, 0, float.PositiveInfinity),
            new Keyframe(.5f, 4, float.PositiveInfinity, 2),
            new Keyframe(1, 5, 2, 0)));
        foreach (float t in new[] { .25f, .49999f, .5f, .75f }) {
            clip.SampleAnimation(go, t);
            o.Write("light" + Mathf.RoundToInt(t * 1000000), light.intensity);
        }
        Object.Destroy(clip);
        Object.Destroy(go);
        yield break;
    }
}
