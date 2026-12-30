// The output rate, the speaker mode and the spatial experience (PRD-013).
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

public static class Output {
    static int changed;
    static bool lastDevice;
    static void State(Oracle o, string key) {
        var c = AudioSettings.GetConfiguration();
        o.Write(key, AudioSettings.outputSampleRate, c.sampleRate, (int)AudioSettings.speakerMode, (int)c.speakerMode, (int)AudioSettings.driverCapabilities,
            (int)AudioSettings.audioSpatialExperience, c.dspBufferSize, changed, lastDevice);
    }
    // A second of capture: the channels of the mix, and the level of each.
    static IEnumerator Capture(Oracle o, string key, AudioSource s, int channels) {
        var all = new List<float>();
        int frames = 0;
        double dsp = AudioSettings.dspTime;
        for (int f = 0; f < 30; f++) {
            yield return null;
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            var a = new NativeArray<float>(n * channels, Allocator.Temp);
            bool ok = AudioRenderer.Render(a);
            for (int i = 0; i < a.Length; i++) all.Add(a[i]);
            frames += n;
            a.Dispose();
        }
        int count = all.Count / channels, from = count / 2;
        var rms = new List<float>();
        for (int c = 0; c < channels; c++) {
            double sum = 0;
            for (int i = from; i < count; i++) sum += (double)all[i * channels + c] * all[i * channels + c];
            rms.Add((float)Math.Sqrt(sum / (count - from)));
        }
        // Upward zero crossings of channel 0, in samples of the output.
        double first = 0, last = 0; int crossings = 0;
        for (int i = from + 1; i < count; i++) {
            float p = all[(i - 1) * channels], v = all[i * channels];
            if (p < 0 && v >= 0) { double at = i - 1 + p / (double)(p - v); if (crossings == 0) first = at; last = at; crossings++; }
        }
        var tap = new float[1024];
        var taps = new List<float>();
        for (int c = 0; c < Math.Min(2, channels); c++) { AudioListener.GetOutputData(tap, c); double sum = 0; foreach (var v in tap) sum += v * v; taps.Add((float)Math.Sqrt(sum / tap.Length)); }
        o.Write(key, frames, crossings < 2 ? 0 : (last - first) / (crossings - 1), rms, taps, AudioSettings.dspTime - dsp, s != null && s.isPlaying, s != null ? s.timeSamples : -1);
    }
    static AudioSource Play(float pan) {
        var s = Rig.Source(Rig.Sine(1000, 0.5f, 48000 * 4));
        s.panStereo = pan;
        s.Play();
        return s;
    }
    public static IEnumerator Run(Oracle o) {
        Rig.Listener();
        AudioSettings.OnAudioConfigurationChanged += device => { changed++; lastDevice = device; };
        State(o, "defaults");
        AudioSettings.audioSpatialExperience = AudioSpatialExperience.HeadTracked;
        State(o, "experienceHeadTracked");
        AudioSettings.audioSpatialExperience = AudioSpatialExperience.Bypassed;
        State(o, "experienceBypassed");
        AudioRenderer.Start();
        var s = Play(-1);
        yield return Capture(o, "stereo", s, 2);
        foreach (var rate in new[] { 22050, 44100, 96000, 48000 }) {
            AudioRenderer.Stop();
            AudioSettings.outputSampleRate = rate;
            State(o, "rate" + rate);
            o.Write("rate" + rate + "playing", s.isPlaying, s.timeSamples);
            AudioRenderer.Start();
            s = Play(-1);
            yield return Capture(o, "rate" + rate + "sound", s, 2);
        }
        foreach (var mode in new[] { AudioSpeakerMode.Mono, AudioSpeakerMode.Quad, AudioSpeakerMode.Surround, AudioSpeakerMode.Mode5point1, AudioSpeakerMode.Mode7point1, AudioSpeakerMode.Mode7point1point4, AudioSpeakerMode.Prologic, AudioSpeakerMode.Stereo }) {
            AudioRenderer.Stop();
            string refused = "";
            try { AudioSettings.speakerMode = mode; } catch (ArgumentException e) { refused = e.Message; }
            o.Write("mode" + mode + "refused", refused);
            State(o, "mode" + mode);
            o.Write("mode" + mode + "playing", s.isPlaying);
            AudioRenderer.Start();
            if (refused != "") continue;
            int channels = Math.Max(1, AudioExtensions.ChannelCount(AudioSettings.speakerMode));
            foreach (var pan in new[] { -1f, 0f, 1f }) {
                if (s != null) UnityEngine.Object.DestroyImmediate(s.gameObject);
                s = Play(pan);
                yield return Capture(o, "mode" + mode + "pan" + pan, s, channels);
            }
        }
        AudioRenderer.Stop();
        // A stereo clip and a pan in mono: which channels does the one channel take.
        AudioSettings.speakerMode = AudioSpeakerMode.Mono;
        AudioRenderer.Start();
        var k = 0;
        foreach (var clip in new[] { new[] { 0.5f, 0f }, new[] { 0f, 0.5f }, new[] { 0.5f, 0.5f }, new[] { 0.5f, -0.5f } })
            foreach (var pan in new[] { -1f, 0f }) {
                if (s != null) UnityEngine.Object.DestroyImmediate(s.gameObject);
                s = Rig.Source(Rig.Dc(clip));
                s.panStereo = pan;
                s.Play();
                yield return Capture(o, "monoStereo" + k++, s, 1);
            }
        // A source partly in space, and with a spread: the level of the one channel.
        foreach (var at in new[] { new[] { 0.5f, 0f }, new[] { 0.5f, 90f }, new[] { 1f, 90f }, new[] { 0.25f, 0f } }) {
            if (s != null) UnityEngine.Object.DestroyImmediate(s.gameObject);
            s = Play(0);
            s.spatialBlend = at[0];
            s.spread = at[1];
            s.transform.position = new Vector3(1, 0, 0);
            yield return Capture(o, "monoSpace" + k++, s, 1);
        }
        AudioRenderer.Stop();
        AudioSettings.speakerMode = AudioSpeakerMode.Stereo;
        // The same value again, rates at and past the ends, and Reset.
        s = Play(0);
        AudioSettings.outputSampleRate = 48000;
        AudioSettings.speakerMode = AudioSpeakerMode.Stereo;
        State(o, "same");
        o.Write("samePlaying", s.isPlaying);
        foreach (var rate in new[] { 0, -1, 1000, 7999, 8000, 11025, 192000, 1000000 }) {
            AudioSettings.outputSampleRate = 22050;
            string refused = "";
            try { AudioSettings.outputSampleRate = rate; } catch (Exception e) { refused = e.GetType().Name; }
            var c = AudioSettings.GetConfiguration();
            o.Write("odd" + rate, AudioSettings.outputSampleRate, c.sampleRate, refused, changed);
        }
        AudioSettings.outputSampleRate = 48000;
        s = Play(0);
        var config = AudioSettings.GetConfiguration();
        o.Write("resetSame", AudioSettings.Reset(config), changed, s.isPlaying);
        s = Play(0);
        config.sampleRate = 22050;
        config.speakerMode = AudioSpeakerMode.Mono;
        o.Write("resetBoth", AudioSettings.Reset(config), changed, s.isPlaying);
        State(o, "reset");
        AudioRenderer.Stop();
    }
}
