// Rolloff, pan and Doppler at 100 positions. Each row: the input, then what Unity mixed.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Factors {
    static uint state = 12345;
    static float R(float a, float b) { state = state * 1103515245u + 12345u; return a + (b - a) * ((state >> 8) % 10000) / 10000f; }
    static Vector3 V(float r) => new Vector3(R(-r, r), R(-r, r), R(-r, r));

    public static readonly AnimationCurve Curve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.2f, 0.6f), new Keyframe(0.5f, 0.2f), new Keyframe(1, 0));

    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        var listener = Rig.Listener();
        var dc = Rig.Dc(1);
        var source = Rig.Source(dc);
        source.Play();
        // [0 listener position] [3 listener euler] [6 source position] 9 mode, 10 min, 11 max, 12 volume, 13 blend, 14 pan, 15 spread
        var rows = new List<object>();
        for (int i = 0; i < 100; i++) {
            Vector3 lp = Vector3.zero, le = Vector3.zero, sp;
            int mode = 0; float min = 1, max = 500, volume = 1, blend = 1, pan = 0, spread = 0;
            if (i < 24) { float a = i * 15 * Mathf.Deg2Rad; sp = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 2; }
            else if (i < 32) { float a = (i - 24) * 20 * Mathf.Deg2Rad; sp = new Vector3(Mathf.Cos(a) * 0.8f, Mathf.Sin(a), Mathf.Cos(a) * 0.6f) * 3; }
            else if (i < 44) { mode = (i - 32) % 3; min = 2; max = 20; sp = new Vector3(0, 0, new[] { 0.5f, 3f, 11f, 30f }[(i - 32) / 3]); }
            else if (i < 52) { blend = (i - 44) / 7f; sp = new Vector3(3, 0, 1); pan = i % 2 == 0 ? 0 : -0.5f; }
            else if (i < 60) { blend = i < 56 ? 0 : 0.5f; pan = new[] { -1f, -0.3f, 0.6f, 1f }[i % 4]; sp = new Vector3(0, 0, 4); }
            else if (i < 70) { spread = new[] { 30f, 60f, 90f, 135f, 180f, 225f, 270f, 300f, 330f, 360f }[i - 60]; sp = new Vector3(2, 0, 1); }
            else {
                lp = V(3); le = new Vector3(R(-60, 60), R(-180, 180), R(-40, 40)); sp = lp + V(12);
                mode = i % 3; min = R(0.5f, 3); max = min + R(10, 60); volume = R(0.3f, 1);
                if (i >= 85) { blend = R(0, 1); pan = R(-1, 1); }
                if (i >= 92) spread = R(0, 360);
            }
            listener.transform.SetPositionAndRotation(lp, Quaternion.Euler(le));
            source.transform.position = sp;
            source.rolloffMode = mode == 0 ? AudioRolloffMode.Logarithmic : mode == 1 ? AudioRolloffMode.Linear : AudioRolloffMode.Custom;
            if (mode == 2) source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Curve);
            source.minDistance = min; source.maxDistance = max; source.volume = volume;
            source.spatialBlend = blend; source.panStereo = pan; source.spread = spread;
            yield return Rig.Frames(8);
            var level = Rig.Level(1024);
            rows.Add(new float[] { lp.x, lp.y, lp.z, le.x, le.y, le.z, sp.x, sp.y, sp.z, mode, min, max, volume, blend, pan, spread, level[0], level[1] });
        }
        o.Write("positions", rows);

        // A stereo clip, flat and in space.
        var stereo = Rig.Dc(0.8f, 0.2f);
        source.clip = stereo; source.Play();
        listener.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 1; source.maxDistance = 500; source.volume = 1; source.spread = 0;
        var two = new List<object>();
        foreach (var c in new[] { new[] { 0f, 0f, 0f }, new[] { 0f, -0.5f, 0f }, new[] { 0f, 0.5f, 0f }, new[] { 0f, 1f, 0f }, new[] { 1f, 0f, 0f }, new[] { 1f, 0f, 90f }, new[] { 1f, 0f, -90f }, new[] { 0.5f, 0f, 90f } }) {
            source.spatialBlend = c[0]; source.panStereo = c[1];
            source.transform.position = new Vector3(Mathf.Sin(c[2] * Mathf.Deg2Rad), 0, Mathf.Cos(c[2] * Mathf.Deg2Rad));
            yield return Rig.Frames(8);
            var level = Rig.Level(1024);
            two.Add(new[] { c[0], c[1], c[2], level[0], level[1] });
        }
        o.Write("stereo", two);

        // Curves of the spatial blend and the spread follow the distance, over maxDistance.
        source.clip = dc; source.Play(); source.volume = 1; source.panStereo = 0; source.minDistance = 1; source.maxDistance = 20;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Curve);
        source.SetCustomCurve(AudioSourceCurveType.SpatialBlend, AnimationCurve.Linear(0, 0, 1, 1));
        var curves = new List<object>();
        foreach (var spreadCurve in new[] { false, true }) {
            source.SetCustomCurve(AudioSourceCurveType.Spread, spreadCurve ? AnimationCurve.Linear(0, 0, 1, 1) : AnimationCurve.Constant(0, 1, 0));
            foreach (var mode in new[] { AudioRolloffMode.Custom, AudioRolloffMode.Logarithmic, AudioRolloffMode.Linear })
                foreach (var d in new[] { 0.5f, 2f, 5f, 10f, 15f, 30f }) {
                    source.rolloffMode = mode; source.transform.position = new Vector3(d, 0, 0);
                    yield return Rig.Frames(8);
                    var level = Rig.Level(1024);
                    curves.Add(new[] { spreadCurve ? 1f : 0f, (int)mode, d, level[0], level[1], source.spatialBlend, source.spread });
                }
        }
        o.Write("curves", curves);
        AudioRenderer.Stop();
    }
}
