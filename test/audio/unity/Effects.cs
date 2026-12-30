// What each effect does to the mixed samples. Clicks show delays, a slow ramp shows a wave shaper, a noise burst shows
// a reverb tail. panStereo -1 gives the left channel a gain of 1, so it has the values of the effect.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Effects {
    static AudioClip Clip(float[] data) {
        var clip = AudioClip.Create("made", data.Length, 1, 48000, false);
        clip.SetData(data, 0);
        return clip;
    }
    // Single samples of 0.8, one each `every` samples.
    static AudioClip Clicks(int length, int every) {
        var data = new float[length];
        for (int i = 480; i < length; i += every) data[i] = 0.8f;
        return Clip(data);
    }
    static AudioClip Ramp() {
        var data = new float[48000];
        for (int i = 0; i < data.Length; i++) data[i] = -1 + 2f * i / (data.Length - 1);
        return Clip(data);
    }
    // 10 ms of noise from a fixed generator, so that the engine test can make the same burst.
    static AudioClip Burst() {
        var data = new float[48000];
        uint x = 1;
        for (int i = 480; i < 960; i++) { x = x * 1664525u + 1013904223u; data[i] = ((x >> 8) / 16777216f - 0.5f); }
        return Clip(data);
    }
    static AudioSource Source(AudioClip clip, bool loop = false, float pan = -1) {
        Rig.Listener();
        var s = Rig.Source(clip, loop);
        s.panStereo = pan;
        return s;
    }
    // The left samples from the frame of Play to `frames` frames later.
    static IEnumerator Capture(AudioSource s, int frames, List<float> into) {
        yield return Rig.Frames(4);
        int from = Rig.Left.Count;
        s.Play();
        yield return Rig.Frames(frames);
        into.Clear();
        into.AddRange(Rig.Left.GetRange(from, Rig.Left.Count - from));
    }
    // [index from the first sound, value] of every sample that is not silent.
    static List<object> Sparse(List<float> c) {
        var rows = new List<object>();
        int first = c.FindIndex(v => Mathf.Abs(v) > 1e-4f);
        for (int i = first; i >= 0 && i < c.Count; i++) if (Mathf.Abs(c[i]) > 1e-4f) rows.Add(new[] { i - first, c[i] });
        return rows;
    }
    static float[] Windows(List<float> c, int size, int count) {
        int first = Mathf.Max(0, c.FindIndex(v => Mathf.Abs(v) > 1e-6f));
        var rows = new float[count];
        for (int w = 0; w < count; w++) {
            double sum = 0;
            for (int i = 0; i < size; i++) { int at = first + w * size + i; if (at < c.Count) sum += (double)c[at] * c[at]; }
            rows[w] = (float)System.Math.Sqrt(sum / size);
        }
        return rows;
    }

    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        var got = new List<float>();

        // Echo: delay in ms, decayRatio, dryMix, wetMix.
        foreach (var set in new[] { new[] { 100f, 0.5f, 1f, 1f }, new[] { 150f, 0.8f, 0.5f, 0.25f }, new[] { 20f, 0f, 1f, 0.5f } }) {
            var s = Source(Clicks(48000, 48000));
            var echo = s.gameObject.AddComponent<AudioEchoFilter>();
            echo.delay = set[0]; echo.decayRatio = set[1]; echo.dryMix = set[2]; echo.wetMix = set[3];
            yield return Capture(s, 60, got);
            o.Write("echo." + set[0], Sparse(got));
        }

        // What happens to the echoes after a 100 ms clip ends, and after Stop.
        foreach (var stop in new[] { false, true }) {
            var clicks = new float[4800]; clicks[480] = 0.8f;
            var s = Source(Clip(clicks));
            var echo = s.gameObject.AddComponent<AudioEchoFilter>(); echo.delay = 200; echo.decayRatio = 0.8f;
            yield return Rig.Frames(4);
            int from = Rig.Left.Count;
            s.Play();
            yield return Rig.Frames(15);
            if (stop) s.Stop();
            yield return Rig.Frames(60);
            o.Write(stop ? "tail.stop" : "tail.end", Sparse(Rig.Left.GetRange(from, Rig.Left.Count - from)));
        }

        // Distortion: the output for 65 values of the ramp from -1 to 1.
        foreach (var level in new[] { 0f, 0.25f, 0.5f, 0.75f, 0.9f, 1f }) {
            var s = Source(Ramp());
            s.gameObject.AddComponent<AudioDistortionFilter>().distortionLevel = level;
            yield return Capture(s, 64, got);
            int first = got.FindIndex(v => Mathf.Abs(v) > 1e-4f);
            var rows = new float[65];
            for (int i = 0; i < 65; i++) { int at = first + Mathf.Min(47999, i * 750); rows[i] = at < got.Count && first >= 0 ? got[at] : 0; }
            o.Write("distortion." + level.ToString(System.Globalization.CultureInfo.InvariantCulture), rows);
        }
        // Before or after the pan: in the middle each channel has sqrt(1/2) of the clip.
        {
            var s = Source(Ramp(), false, 0);
            s.gameObject.AddComponent<AudioDistortionFilter>().distortionLevel = 0.75f;
            yield return Capture(s, 64, got);
            int first = got.FindIndex(v => Mathf.Abs(v) > 1e-4f);
            var rows = new float[65];
            for (int i = 0; i < 65; i++) { int at = first + Mathf.Min(47999, i * 750); rows[i] = at < got.Count && first >= 0 ? got[at] : 0; }
            o.Write("distortion.center", rows);
        }

        // Whether the volume comes before the effect.
        {
            var s = Source(Ramp());
            s.volume = 0.5f;
            s.gameObject.AddComponent<AudioDistortionFilter>().distortionLevel = 0.75f;
            yield return Capture(s, 64, got);
            int first = got.FindIndex(v => Mathf.Abs(v) > 1e-4f);
            var rows = new float[65];
            for (int i = 0; i < 65; i++) { int at = first + Mathf.Min(47999, i * 750); rows[i] = at < got.Count && first >= 0 ? got[at] : 0; }
            o.Write("distortion.quiet", rows);
        }

        // The chorus after its start, ten seconds: tap 1, tap 2, and no depth. Sets as above.
        {
            int longCase = 0;
            foreach (var c in new[] { new[] { 1f, 0.5f, 0f, 0f, 20f, 2f, 0.5f }, new[] { 1f, 0f, 0.5f, 0f, 20f, 2f, 0.5f },
                new[] { 1f, 0.5f, 0f, 0f, 40f, 0.5f, 0f } }) {
                var s = Source(Clicks(480000, 4800));
                var fx = s.gameObject.AddComponent<AudioChorusFilter>();
                fx.dryMix = c[0]; fx.wetMix1 = c[1]; fx.wetMix2 = c[2]; fx.wetMix3 = c[3]; fx.delay = c[4]; fx.rate = c[5]; fx.depth = c[6];
                yield return Capture(s, 600, got);
                o.Write("chorus.long" + longCase++, Sparse(got));
            }
        }

        // Each value of a reverb filter alone, from the values of Generic.
        foreach (var name in new[] { "base", "dryLevel", "room", "reverbLevel", "roomHF", "decayHFRatio", "reverbDelay",
            "reflectionsDelay", "reflectionsLevel", "roomLF", "diffusion", "density", "hfReference", "lfReference", "lowShelf" }) {
            var s = Source(Burst());
            var fx = s.gameObject.AddComponent<AudioReverbFilter>();
            fx.reverbPreset = AudioReverbPreset.Generic; fx.reverbPreset = AudioReverbPreset.User;
            if (name == "dryLevel") fx.dryLevel = -600;
            if (name == "room") fx.room = -1600;
            if (name == "reverbLevel") fx.reverbLevel = -400;
            if (name == "roomHF") fx.roomHF = -6000;
            if (name == "decayHFRatio") fx.decayHFRatio = 0.1f;
            if (name == "reverbDelay") fx.reverbDelay = 0.1f;
            if (name == "reflectionsDelay") fx.reflectionsDelay = 0.1f;
            if (name == "reflectionsLevel") fx.reflectionsLevel = 0;
            if (name == "roomLF" || name == "lowShelf") fx.roomLF = -6000;
            if (name == "diffusion") fx.diffusion = 0;
            if (name == "density") fx.density = 0;
            if (name == "hfReference") fx.hfReference = 1000;
            if (name == "lfReference" || name == "lowShelf") fx.lfReference = 1000;
            yield return Capture(s, 180, got);
            o.Write("filter." + name, Windows(got, 960, 150));
        }
        // The same for a reverb zone, from the values of Cave.
        foreach (var name in new[] { "room", "reverb", "decayTime", "roomHF", "decayHFRatio", "reverbDelay",
            "reflectionsDelay", "reflections", "roomLF", "diffusion", "density", "HFReference", "LFReference", "lowShelf", "highShelf" }) {
            var s = Source(Burst());
            var zone = new GameObject("zone").AddComponent<AudioReverbZone>();
            zone.reverbPreset = AudioReverbPreset.Cave; zone.reverbPreset = AudioReverbPreset.User;
            if (name == "room") zone.room = -1600;
            if (name == "reverb") zone.reverb = -900;
            if (name == "decayTime") zone.decayTime = 0.5f;
            if (name == "roomHF" || name == "highShelf") zone.roomHF = -6000;
            if (name == "decayHFRatio") zone.decayHFRatio = 0.1f;
            if (name == "reverbDelay") zone.reverbDelay = 0.1f;
            if (name == "reflectionsDelay") zone.reflectionsDelay = 0.1f;
            if (name == "reflections") zone.reflections = 0;
            if (name == "roomLF" || name == "lowShelf") zone.roomLF = -6000;
            if (name == "diffusion") zone.diffusion = 0;
            if (name == "density") zone.density = 0;
            if (name == "HFReference" || name == "highShelf") zone.HFReference = 1000;
            if (name == "LFReference" || name == "lowShelf") zone.LFReference = 1000;
            yield return Capture(s, 180, got);
            o.Write("zoneValue." + name, Windows(got, 960, 150));
            Object.DestroyImmediate(zone.gameObject);
        }

        // Chorus: dryMix, wetMix1, wetMix2, wetMix3, delay, rate, depth. One click each 100 ms.
        int n = 0;
        foreach (var set in new[] { new[] { 0.5f, 0.5f, 0.5f, 0.5f, 40f, 0.8f, 0.03f }, new[] { 1f, 0.5f, 0f, 0f, 20f, 2f, 0.5f },
            new[] { 0.5f, 0f, 0.5f, 0f, 20f, 2f, 0.5f }, new[] { 0.5f, 0f, 0f, 0.5f, 20f, 2f, 0.5f }, new[] { 1f, 1f, 0f, 0f, 10f, 1f, 1f }, new[] { 1f, 0.5f, 0f, 0f, 40f, 0.1f, 0f },
            new[] { 1f, 0.5f, 0f, 0f, 40f, 2f, 0.5f },
            new[] { 1f, 0.5f, 0f, 0f, 10f, 2f, 0.5f }, new[] { 1f, 0.5f, 0f, 0f, 30f, 2f, 0.5f }, new[] { 1f, 0.5f, 0f, 0f, 40f, 2f, 1f } }) {
            var s = Source(Clicks(96000, 4800));
            var c = s.gameObject.AddComponent<AudioChorusFilter>();
            c.dryMix = set[0]; c.wetMix1 = set[1]; c.wetMix2 = set[2]; c.wetMix3 = set[3]; c.delay = set[4]; c.rate = set[5]; c.depth = set[6];
            yield return Capture(s, 110, got);
            o.Write("chorus." + n++, Sparse(got));
        }

        // Two effects: the order of the components.
        for (int order = 0; order < 2; order++) {
            var s = Source(Rig.Sine(440, 0.8f), true);
            if (order == 0) { s.gameObject.AddComponent<AudioDistortionFilter>().distortionLevel = 0.9f; s.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1000; }
            else { s.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1000; s.gameObject.AddComponent<AudioDistortionFilter>().distortionLevel = 0.9f; }
            yield return Capture(s, 30, got);
            o.Write("order." + order, Rig.Rms(Rig.Left, 4096));
        }

        // Reverb filter: RMS of each 20 ms after a noise burst.
        foreach (var preset in new[] { AudioReverbPreset.Off, AudioReverbPreset.Generic, AudioReverbPreset.Room, AudioReverbPreset.Cave,
            AudioReverbPreset.Hangar, AudioReverbPreset.PaddedCell }) {
            var s = Source(Burst());
            s.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = preset;
            yield return Capture(s, 180, got);
            o.Write("reverb." + preset, Windows(got, 960, 150));
        }
        foreach (var decay in new[] { 0.5f, 3f }) {
            var s = Source(Burst());
            var r = s.gameObject.AddComponent<AudioReverbFilter>();
            r.reverbPreset = AudioReverbPreset.Generic; r.reverbPreset = AudioReverbPreset.User; r.decayTime = decay;
            yield return Capture(s, 180, got);
            o.Write("reverb.decay" + (int)(decay * 10), Windows(got, 960, 150));
        }

        // Reverb zone: the listener inside, between the distances and outside; then the two source controls.
        foreach (var c in new[] { ("inside", 0f, 1f, false), ("between", 12.5f, 1f, false), ("outside", 20f, 1f, false),
            ("at11", 11f, 1f, false), ("at12", 12f, 1f, false), ("at14", 14f, 1f, false), ("halfMix", 0f, 0.5f, false), ("noMix", 0f, 0f, false), ("bypass", 0f, 1f, true) }) {
            var s = Source(Burst());
            s.reverbZoneMix = c.Item3; s.bypassReverbZones = c.Item4;
            var zone = new GameObject("zone").AddComponent<AudioReverbZone>();
            zone.reverbPreset = AudioReverbPreset.Cave; zone.transform.position = new Vector3(c.Item2, 0, 0);
            yield return Capture(s, 180, got);
            o.Write("zone." + c.Item1, Windows(got, 960, 150));
            Object.DestroyImmediate(zone.gameObject);
        }

        // Levels of both channels for the rendered test: pan, a stereo clip, and a source in space with spread.
        foreach (var k in new[] { 0, 1, 2 }) {
            Rig.Listener();
            var stereo = AudioClip.Create("two", 48000, 2, 48000, false);
            var data = new float[96000];
            for (int i = 0; i < 48000; i++) {
                data[i * 2] = 0.4f * (float)System.Math.Sin(2 * System.Math.PI * 440 * i / 48000);
                data[i * 2 + 1] = 0.1f * (float)System.Math.Sin(2 * System.Math.PI * 440 * i / 48000);
            }
            stereo.SetData(data, 0);
            var s = Rig.Source(k == 1 ? stereo : Rig.Sine(440, 0.4f));
            if (k == 0) s.panStereo = -0.5f;
            if (k == 1) s.panStereo = 0.5f;
            if (k == 2) { s.spatialBlend = 0.75f; s.spread = 60; s.transform.position = new Vector3(1, 0, 0); }
            s.Play();
            yield return Rig.Frames(20);
            o.Write("pan." + k, Rig.Level(4096));
        }

        // The samples that a game reads: a 1000 Hz tone, left channel.
        {
            var s = Source(Rig.Sine(1000, 0.5f), true);
            yield return Capture(s, 30, got);
            var listener = new float[256]; AudioListener.GetOutputData(listener, 0);
            var voice = new float[256]; s.GetOutputData(voice, 0);
            AudioListener.GetSpectrumData(new float[256], 0, FFTWindow.Rectangular); s.GetSpectrumData(new float[256], 0, FFTWindow.Rectangular);
            o.Write("outputData.first", listener, voice);
            yield return Rig.Frames(10);
            AudioListener.GetOutputData(listener, 0); s.GetOutputData(voice, 0);
            o.Write("outputData.listener", listener);
            o.Write("outputData.source", voice);
            var mixed = new float[256]; System.Array.Copy(Rig.Left.ToArray(), Rig.Left.Count - 256, mixed, 0, 256);
            o.Write("outputData.rendered", mixed);
            foreach (FFTWindow window in System.Enum.GetValues(typeof(FFTWindow))) {
                var bins = new float[256]; AudioListener.GetSpectrumData(bins, 0, window);
                o.Write("bins." + window, bins);
            }
            var own = new float[256]; s.GetSpectrumData(own, 0, FFTWindow.BlackmanHarris);
            o.Write("bins.source", own);
            s.volume = 0.5f;
            yield return Rig.Frames(10);
            s.GetOutputData(voice, 0); AudioListener.GetOutputData(listener, 0);
            o.Write("outputData.halfVolume", voice, listener);
        }
        Rig.Listener();
        AudioRenderer.Stop();
    }
}
