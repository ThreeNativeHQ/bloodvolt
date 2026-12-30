// Enum numbers, defaults, clamps, clips, settings and the listener controls.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Values {
    static void Enum<T>(Oracle o) {
        var rows = new List<object>();
        foreach (var name in System.Enum.GetNames(typeof(T))) rows.Add(new object[] { name, Convert.ToInt32(System.Enum.Parse(typeof(T), name)) });
        o.Write("enum." + typeof(T).Name, rows);
    }
    static float[] Ramp(int n) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }

    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        Enum<AudioClipLoadType>(o); Enum<AudioCompressionFormat>(o); Enum<AudioDataLoadState>(o); Enum<AudioReverbPreset>(o);
        Enum<AudioRolloffMode>(o); Enum<AudioSourceCurveType>(o); Enum<AudioSpatialExperience>(o); Enum<AudioSpeakerMode>(o);
        Enum<AudioType>(o); Enum<AudioVelocityUpdateMode>(o); Enum<FFTWindow>(o);
        var listener = Rig.Listener();
        o.Write("listener", AudioListener.volume, AudioListener.pause, (int)listener.velocityUpdateMode);
        AudioListener.volume = 2; o.Write("listenerVolumeHigh", AudioListener.volume); AudioListener.volume = -1; o.Write("listenerVolumeLow", AudioListener.volume); AudioListener.volume = 1;

        var go = new GameObject("g");
        var s = go.AddComponent<AudioSource>();
        o.Write("source", s.volume, s.pitch, s.loop, s.mute, s.playOnAwake, s.spatialBlend, s.panStereo, s.spread, s.dopplerLevel, s.minDistance, s.maxDistance,
            (int)s.rolloffMode, s.priority, s.reverbZoneMix, s.bypassEffects, s.bypassListenerEffects, s.bypassReverbZones, s.ignoreListenerPause,
            s.ignoreListenerVolume, s.spatialize, s.spatializePostEffects, (int)s.velocityUpdateMode, s.isPlaying, s.isVirtual, s.time, s.timeSamples, s.clip == null, s.resource == null);
        var clamps = new List<object>();
        foreach (var v in new[] { -1000f, -2f, 0.25f, 2f, 1000f }) {
            s.volume = v; s.pitch = v; s.spatialBlend = v; s.panStereo = v; s.spread = v; s.dopplerLevel = v; s.reverbZoneMix = v; s.priority = (int)v;
            s.minDistance = 1; s.maxDistance = 500;
            s.minDistance = v; var min = new[] { s.minDistance, s.maxDistance };
            s.minDistance = 1; s.maxDistance = v; var max = new[] { s.minDistance, s.maxDistance };
            clamps.Add(new object[] { v, s.volume, s.pitch, s.spatialBlend, s.panStereo, s.spread, s.dopplerLevel, s.reverbZoneMix, s.priority, min[0], min[1], max[0], max[1] });
        }
        o.Write("clamps", clamps);
        s.minDistance = 1; s.maxDistance = 500;
        foreach (var type in new[] { AudioSourceCurveType.CustomRolloff, AudioSourceCurveType.SpatialBlend, AudioSourceCurveType.ReverbZoneMix, AudioSourceCurveType.Spread }) {
            var fresh = new GameObject("c").AddComponent<AudioSource>();
            fresh.spatialBlend = 0.5f; fresh.spread = 90; fresh.reverbZoneMix = 0.75f;
            var curve = fresh.GetCustomCurve(type);
            var keys = new List<object>(); foreach (var k in curve.keys) keys.Add(new[] { k.time, k.value, k.inTangent, k.outTangent });
            o.Write("curve." + type, keys);
        }
        var custom = new GameObject("c2").AddComponent<AudioSource>();
        custom.SetCustomCurve(AudioSourceCurveType.SpatialBlend, AnimationCurve.Linear(0, 0.25f, 1, 1));
        custom.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Factors.Curve);
        o.Write("afterSetCurve", (int)custom.rolloffMode, custom.spatialBlend, custom.GetCustomCurve(AudioSourceCurveType.SpatialBlend).Evaluate(0.5f));

        var clip = AudioClip.Create("made", 10, 2, 22050, false);
        o.Write("clip", clip.name, clip.samples, clip.channels, clip.frequency, clip.length, clip.ambisonic, clip.loadInBackground, (int)clip.loadState, (int)clip.loadType, clip.preloadAudioData);
        var read = new float[20];
        o.Write("clip.zero", clip.GetData(read, 0), read);
        o.Write("clip.set", clip.SetData(Ramp(20), 0));
        clip.GetData(read, 0); o.Write("clip.get", read);
        var four = new float[6]; o.Write("clip.getAt", clip.GetData(four, 8), four);
        o.Write("clip.setAt", clip.SetData(new float[] { 100, 101, 102, 103, 104, 105 }, 8));
        clip.GetData(read, 0); o.Write("clip.after", read);
        var long30 = new float[30]; o.Write("clip.getLong", clip.GetData(long30, 0), long30);
        o.Write("clip.setLong", clip.SetData(Ramp(30), 0)); clip.GetData(read, 0); o.Write("clip.afterLong", read);
        o.Write("clip.load", clip.LoadAudioData(), (int)clip.loadState, clip.UnloadAudioData(), (int)clip.loadState);
        clip.GetData(read, 0); o.Write("clip.unloaded", read);
        var stream = AudioClip.Create("stream", 8, 1, 8000, true, data => { for (int i = 0; i < data.Length; i++) data[i] = 0.25f; }, at => { });
        var eight = new float[8]; o.Write("stream", (int)stream.loadType, (int)stream.loadState, stream.GetData(eight, 0), eight);
        int asked = 0, moved = -1;
        var reader = AudioClip.Create("reader", 6000, 1, 8000, false, data => { for (int i = 0; i < data.Length; i++) data[i] = asked + i; asked += data.Length; }, at => moved = at);
        var six = new float[6]; reader.GetData(six, 0); o.Write("reader", asked, moved, six, (int)reader.loadType);

        var cfg = AudioSettings.GetConfiguration();
        o.Write("config", (int)cfg.speakerMode, cfg.dspBufferSize, cfg.sampleRate, cfg.numRealVoices, cfg.numVirtualVoices);
        AudioSettings.GetDSPBufferSize(out var length, out var count);
        o.Write("settings", length, count, AudioSettings.outputSampleRate, (int)AudioSettings.speakerMode, (int)AudioSettings.driverCapabilities,
            AudioSettings.GetSpatializerPluginName(), AudioSettings.GetSpatializerPluginNames(), (int)AudioSettings.audioSpatialExperience);
        var channels = new List<object>();
        foreach (AudioSpeakerMode m in System.Enum.GetValues(typeof(AudioSpeakerMode))) {
            int count2 = -1; try { count2 = m.ChannelCount(); } catch (ArgumentException) { }
            channels.Add(new object[] { (int)m, count2 });
        }
        o.Write("channelCount", channels);

        // PlayOneShot, PlayClipAtPoint.
        var dc = Rig.Dc(0.5f);
        AudioSource.PlayClipAtPoint(dc, new Vector3(0, 0, 2), 0.5f);
        var shot = GameObject.Find("One shot audio");
        var a = shot.GetComponent<AudioSource>();
        o.Write("atPoint", shot.transform.position, a.volume, a.spatialBlend, a.isPlaying, a.clip == dc, a.loop, a.minDistance, a.maxDistance, (int)a.rolloffMode);
        yield return Rig.Frames(8);
        o.Write("atPointLevel", Rig.Level(1024));
        yield return Rig.Frames(62);
        o.Write("atPointGone", GameObject.Find("One shot audio") == null);

        // Voices beyond the real limit are virtual, the least important first.
        Rig.Listener();
        var many = new List<AudioSource>();
        var tone = Rig.Sine(440, 0.01f);
        for (int i = 0; i < 36; i++) { var m = Rig.Source(tone); m.priority = i == 35 ? 0 : i == 0 ? 200 : 128; m.volume = i == 1 ? 0.1f : 1; m.Play(); many.Add(m); }
        yield return Rig.Frames(5);
        var virtuals = new List<object>(); foreach (var m in many) virtuals.Add(m.isVirtual ? 1 : 0);
        o.Write("virtual", virtuals);

        // GetOutputData and GetSpectrumData of a tone at 375 Hz, bin 8 of 512.
        Rig.Listener();
        var t = Rig.Source(Rig.Sine(375, 0.5f)); t.volume = 0.5f; t.Play();
        yield return Rig.Frames(10);
        var block = new float[64]; t.GetOutputData(block, 0); o.Write("output", t.timeSamples, block);
        AudioListener.GetOutputData(block, 1); o.Write("listenerOutput", block);
        foreach (FFTWindow w in System.Enum.GetValues(typeof(FFTWindow))) {
            var spectrum = new float[64]; t.GetSpectrumData(spectrum, 0, w); o.Write("spectrum." + w, spectrum);
        }
        var heard = new float[64]; AudioListener.GetSpectrumData(heard, 0, FFTWindow.Rectangular); o.Write("listenerSpectrum", heard);
        AudioRenderer.Stop();
    }
}
