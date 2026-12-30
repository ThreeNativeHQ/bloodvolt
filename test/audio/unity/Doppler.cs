// Pitch of a 440 Hz tone while the source and the listener move at constant speed.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Doppler {
    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        var listener = Rig.Listener();
        var source = Rig.Source(Rig.Sine(440));
        source.Play();
        // source position, source velocity, listener velocity, doppler level, pitch, blend
        var cases = new[] {
            new[] { 0f, 0, 30, 0, 0, -10, 0, 0, 0, 1, 1, 1 },
            new[] { 0f, 0, 30, 0, 0, 10, 0, 0, 0, 1, 1, 1 },
            new[] { 0f, 0, 30, 0, 0, 0, 0, 0, 10, 1, 1, 1 },
            new[] { 0f, 0, 30, 0, 0, 0, 0, 0, -10, 1, 1, 1 },
            new[] { 20f, 0, 0, 0, 0, 15, 0, 0, 0, 1, 1, 1 },
            new[] { 20f, 0, 20, -12, 0, -12, 0, 0, 0, 1, 1, 1 },
            new[] { 0f, 0, 40, 0, 0, -17, 0, 0, 0, 0, 1, 1 },
            new[] { 0f, 0, 40, 0, 0, -17, 0, 0, 0, 0.5f, 1, 1 },
            new[] { 0f, 0, 40, 0, 0, -17, 0, 0, 0, 3, 1, 1 },
            new[] { 0f, 0, 40, 0, 0, -17, 0, 0, 0, 1, 1.5f, 1 },
            new[] { 0f, 0, 40, 0, 0, -17, 0, 0, 0, 1, 1, 0 },
            new[] { 0f, 0, 40, 0, 0, -17, 0, 0, 0, 1, 1, 0.5f },
            new[] { 5f, 3, 25, -5, 2, -20, 4, 0, 8, 2, 0.8f, 1 },
            new[] { 0f, 0, 100, 0, 0, -60, 0, 0, 0, 1, 1, 1 },
        };
        var rows = new List<object>();
        foreach (var c in cases) {
            listener.transform.position = Vector3.zero;
            var sp = new Vector3(c[0], c[1], c[2]); var sv = new Vector3(c[3], c[4], c[5]); var lv = new Vector3(c[6], c[7], c[8]);
            source.transform.position = sp;
            source.dopplerLevel = c[9]; source.pitch = c[10]; source.spatialBlend = c[11];
            yield return Rig.Frames(10);
            for (int f = 1; f <= 40; f++) {
                listener.transform.position = lv * (f / 60f);
                source.transform.position = sp + sv * (f / 60f);
                yield return null; Rig.Pull();
            }
            var row = new List<float>(c) { (float)Rig.Frequency(14336) };
            rows.Add(row);
        }
        o.Write("doppler", rows);
        AudioRenderer.Stop();
    }
}
