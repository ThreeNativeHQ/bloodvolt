// Gain of the low and high pass filter at test tones, on a source and on the listener.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Filters {
    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        var rows = new List<object>();
        foreach (var high in new[] { 0, 1 })
            foreach (var q in new[] { 1f, 3f, 10f })
                foreach (var cutoff in new[] { 500f, 5000f })
                    foreach (var hz in new[] { 0.25f, 0.5f, 1f, 2f, 3f }) {
                        Rig.Listener();
                        var a = Rig.Source(Rig.Sine(hz * cutoff, 0.1f));
                        if (high == 0) { var f = a.gameObject.AddComponent<AudioLowPassFilter>(); f.cutoffFrequency = cutoff; f.lowpassResonanceQ = q; }
                        else { var f = a.gameObject.AddComponent<AudioHighPassFilter>(); f.cutoffFrequency = cutoff; f.highpassResonanceQ = q; }
                        a.Play();
                        yield return Rig.Frames(14);
                        rows.Add(new[] { high, q, cutoff, hz * cutoff, Rig.Rms(Rig.Left, 4096) / (0.1f * 0.5f) });
                    }
        o.Write("filters", rows);
        var listener = Rig.Listener();
        var low = listener.gameObject.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency = 1000;
        var s = Rig.Source(Rig.Sine(2000, 0.4f)); s.Play();
        yield return Rig.Frames(20);
        o.Write("listenerLowPass", Rig.Level(4096));
        low.enabled = false;
        yield return Rig.Frames(20);
        o.Write("listenerLowPassOff", Rig.Level(4096));
        s.bypassListenerEffects = true; low.enabled = true;
        yield return Rig.Frames(20);
        o.Write("listenerBypass", Rig.Level(4096));

        // customCutoffCurve: what a constant and a distance curve do to the cutoff.
        var custom = new List<object>();
        foreach (var value in new[] { 0.02f, 0.1f, 0.5f })
            foreach (var d in new[] { 2f, 10f }) {
                Rig.Listener();
                var a = Rig.Source(Rig.Sine(2000, 0.1f)); a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 50; a.maxDistance = 100;
                a.transform.position = new Vector3(0, 0, d);
                var f = a.gameObject.AddComponent<AudioLowPassFilter>();
                f.customCutoffCurve = AnimationCurve.Linear(0, value, 1, value);
                a.Play();
                yield return Rig.Frames(14);
                custom.Add(new[] { value, d, f.cutoffFrequency, Rig.Rms(Rig.Left, 4096) / (0.1f * 0.5f) });
            }
        // A curve over the distance: the cutoff that the property reads, and the gain.
        foreach (var d in new[] { 2f, 10f, 50f }) {
            Rig.Listener();
            var a = Rig.Source(Rig.Sine(2000, 0.1f)); a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 60; a.maxDistance = 100;
            a.transform.position = new Vector3(0, 0, d);
            var f = a.gameObject.AddComponent<AudioLowPassFilter>();
            f.customCutoffCurve = AnimationCurve.Linear(0, 0.5f, 1, 0.02f);
            a.Play();
            yield return Rig.Frames(14);
            custom.Add(new[] { -1f, d, f.cutoffFrequency, Rig.Rms(Rig.Left, 4096) / (0.1f * 0.5f) });
            f.cutoffFrequency = 3000;
            yield return Rig.Frames(14);
            custom.Add(new[] { -2f, d, f.cutoffFrequency, Rig.Rms(Rig.Left, 4096) / (0.1f * 0.5f) });
        }
        foreach (var d in new[] { 2f, 50f, 90f }) {
            Rig.Listener();
            var a = Rig.Source(Rig.Sine(8000, 0.1f)); a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 95; a.maxDistance = 100;
            a.transform.position = new Vector3(0, 0, d);
            var f = a.gameObject.AddComponent<AudioLowPassFilter>();
            f.customCutoffCurve = AnimationCurve.Linear(0, 0.5f, 1, 0.02f);
            a.Play();
            yield return Rig.Frames(14);
            custom.Add(new[] { -3f, d, f.cutoffFrequency, Rig.Rms(Rig.Left, 4096) / (0.1f * 0.5f) });
        }
        o.Write("customCutoff", custom);
        AudioRenderer.Stop();
    }
}
