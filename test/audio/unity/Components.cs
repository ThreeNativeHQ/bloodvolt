// Defaults and reverb presets of the filter components and reverb zones, and clip lengths.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Components {
    static object[] Reverb(AudioReverbFilter f) => new object[] { (int)f.reverbPreset, f.dryLevel, f.room, f.roomHF, f.roomLF, f.decayTime, f.decayHFRatio,
        f.reflectionsLevel, f.reflectionsDelay, f.reverbLevel, f.reverbDelay, f.diffusion, f.density, f.hfReference, f.lfReference };
    static object[] Zone(AudioReverbZone z) => new object[] { (int)z.reverbPreset, z.minDistance, z.maxDistance, z.room, z.roomHF, z.roomLF, z.decayTime,
        z.decayHFRatio, z.reflections, z.reflectionsDelay, z.reverb, z.reverbDelay, z.HFReference, z.LFReference, z.diffusion, z.density };

    public static IEnumerator Run(Oracle o) {
        Rig.Listener();
        var go = new GameObject("effects");
        go.AddComponent<AudioSource>();
        var low = go.AddComponent<AudioLowPassFilter>();
        var keys = new List<object>(); foreach (var k in low.customCutoffCurve.keys) keys.Add(new[] { k.time, k.value, k.inTangent, k.outTangent });
        o.Write("lowPass", low.cutoffFrequency, low.lowpassResonanceQ, keys);
        var high = go.AddComponent<AudioHighPassFilter>();
        o.Write("highPass", high.cutoffFrequency, high.highpassResonanceQ);
        var echo = go.AddComponent<AudioEchoFilter>();
        o.Write("echo", echo.delay, echo.decayRatio, echo.dryMix, echo.wetMix);
        var distortion = go.AddComponent<AudioDistortionFilter>();
        o.Write("distortion", distortion.distortionLevel);
        var chorus = go.AddComponent<AudioChorusFilter>();
        o.Write("chorus", chorus.dryMix, chorus.wetMix1, chorus.wetMix2, chorus.wetMix3, chorus.delay, chorus.rate, chorus.depth);
        var reverb = go.AddComponent<AudioReverbFilter>();
        var zone = new GameObject("zone").AddComponent<AudioReverbZone>();
        o.Write("reverbDefault", Reverb(reverb));
        o.Write("zoneDefault", Zone(zone));
        var reverbs = new List<object>();
        var zones = new List<object>();
        foreach (AudioReverbPreset preset in System.Enum.GetValues(typeof(AudioReverbPreset))) {
            reverb.reverbPreset = preset; reverbs.Add(Reverb(reverb));
            zone.reverbPreset = preset; zones.Add(Zone(zone));
        }
        o.Write("reverbPresets", reverbs);
        o.Write("zonePresets", zones);

        var lengths = new List<object>();
        foreach (var c in new[] { new[] { 12345, 44100 }, new[] { 100, 48000 }, new[] { 10, 22050 }, new[] { 44101, 44100 } })
            lengths.Add(new object[] { c[0], c[1], AudioClip.Create("l", c[0], 1, c[1], false).length });
        o.Write("lengths", lengths);

        // A reverb zone would change the sound of every later case.
        Object.DestroyImmediate(zone.gameObject);
        Object.DestroyImmediate(go);
        yield return null;
    }
}
