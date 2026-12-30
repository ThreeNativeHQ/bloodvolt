// The flags that ignore the listener, scheduled starts, bypassed effects, spatializer calls and AudioSettings.Reset.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Controls {
    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        Rig.Listener();
        var a = Rig.Source(Rig.Sine(440, 0.5f)); a.ignoreListenerPause = true; a.Play();
        var b = Rig.Source(Rig.Sine(440, 0.5f)); b.Play();
        yield return Rig.Frames(5);
        AudioListener.pause = true;
        int a0 = a.timeSamples, b0 = b.timeSamples;
        yield return Rig.Frames(5);
        o.Write("ignorePause", a.isPlaying, b.isPlaying, a.timeSamples > a0, b.timeSamples > b0);
        AudioListener.pause = false; a.Stop(); b.Stop();

        var dc = Rig.Dc(0.5f);
        var v = Rig.Source(dc); v.Play();
        AudioListener.volume = 0.25f;
        yield return Rig.Frames(8);
        var heard = Rig.Level(1024)[0];
        v.ignoreListenerVolume = true;
        yield return Rig.Frames(8);
        o.Write("ignoreVolume", heard, Rig.Level(1024)[0]);
        AudioListener.volume = 1; v.mute = true;
        yield return Rig.Frames(8);
        o.Write("mute", new[] { Rig.Level(1024)[0] });
        v.Stop();

        var e = Rig.Source(Rig.Sine(2000, 0.4f));
        var low = e.gameObject.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency = 1000; e.Play();
        yield return Rig.Frames(20);
        var filtered = Rig.Level(4096)[0];
        e.bypassEffects = true;
        yield return Rig.Frames(20);
        o.Write("bypassEffects", filtered, Rig.Level(4096)[0]);
        e.Stop();

        var s = Rig.Source(Rig.Sine(440, 0.5f), false);
        var rows = new List<object>();
        double start = AudioSettings.dspTime;
        s.PlayScheduled(start + 0.3); s.SetScheduledStartTime(start + 0.1);
        for (int f = 0; f < 24; f++) { yield return null; Rig.Pull(); rows.Add(new object[] { s.isPlaying ? 1 : 0, s.timeSamples, AudioSettings.dspTime - start }); }
        o.Write("scheduledStart", rows);
        s.Stop();
        // A later and an earlier time, set while the source already waits.
        foreach (var to in new[] { 0.5, 0.1 }) {
            rows = new List<object>();
            start = AudioSettings.dspTime;
            s.PlayScheduled(start + 0.3);
            for (int f = 0; f < 4; f++) { yield return null; Rig.Pull(); }
            s.SetScheduledStartTime(start + to);
            for (int f = 0; f < 32; f++) { yield return null; Rig.Pull(); rows.Add(new object[] { s.isPlaying ? 1 : 0, s.timeSamples, AudioSettings.dspTime - start }); }
            o.Write(to > 0.3 ? "scheduledLater" : "scheduledEarlier", rows);
            s.Stop();
        }

        start = AudioSettings.dspTime;
        rows = new List<object>();
        s.PlayScheduled(start + 0.1); s.SetScheduledStartTime(start + 0.3);
        for (int f = 0; f < 24; f++) { yield return null; Rig.Pull(); rows.Add(new object[] { s.isPlaying ? 1 : 0, s.timeSamples, AudioSettings.dspTime - start }); }
        o.Write("scheduledSameLater", rows);
        s.Stop();

        var other = Rig.Sine(880);
        s.resource = other;
        o.Write("resource", s.clip == other, s.resource == other);
        float got;
        o.Write("spatializer", s.SetSpatializerFloat(0, 1), s.GetSpatializerFloat(0, out got), got, s.SetAmbisonicDecoderFloat(0, 1), s.GetAmbisonicDecoderFloat(0, out got), got);
        var threw = false;
        try { AudioSettings.SetSpatializerPluginName("none"); } catch (System.ArgumentException) { threw = true; }
        AudioSettings.SetSpatializerPluginName("");
        o.Write("pluginName", threw, AudioSettings.GetSpatializerPluginName());
        AudioRenderer.Stop();

        var changes = new List<object>();
        AudioSettings.OnAudioConfigurationChanged += device => changes.Add(device);
        var cfg = AudioSettings.GetConfiguration(); cfg.numRealVoices = 16; cfg.numVirtualVoices = 64;
        var reset = AudioSettings.Reset(cfg);
        var after = AudioSettings.GetConfiguration();
        o.Write("reset", reset, changes, after.numRealVoices, after.numVirtualVoices, after.sampleRate, after.dspBufferSize, (int)after.speakerMode);
        // The editor keeps the configuration for the next case.
        cfg.numRealVoices = 32; cfg.numVirtualVoices = 512;
        AudioSettings.Reset(cfg);
    }
}
