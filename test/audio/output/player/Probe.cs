// What a Linux player sends to a stereo device under each speaker mode. Each case has a tone of its own, so that
// test/audio/output/player/analyze.mjs finds it in the recording of the device.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public class Probe : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]
    static void Begin() { new GameObject("probe").AddComponent<Probe>(); }

    static AudioClip Tone(float hz) {
        var data = new float[48000];
        for (int i = 0; i < data.Length; i++) data[i] = 0.02f * (float)Math.Sin(2 * Math.PI * hz * i / 48000);
        var clip = AudioClip.Create("tone", data.Length, 1, 48000, false);
        clip.SetData(data, 0);
        return clip;
    }

    IEnumerator Start() {
        var out_ = Environment.GetCommandLineArgs();
        var path = out_[Array.IndexOf(out_, "-probeOut") + 1];
        var rows = new List<string>();
        gameObject.AddComponent<AudioListener>();
        int tone = 0;
        yield return new WaitForSecondsRealtime(1);
        foreach (var mode in new[] { AudioSpeakerMode.Stereo, AudioSpeakerMode.Mono, AudioSpeakerMode.Quad, AudioSpeakerMode.Surround, AudioSpeakerMode.Mode5point1, AudioSpeakerMode.Mode7point1, AudioSpeakerMode.Prologic }) {
            AudioSettings.speakerMode = mode;
            rows.Add($"\"{mode}\":[{(int)AudioSettings.speakerMode},{AudioSettings.outputSampleRate},{(int)AudioSettings.driverCapabilities}]");
            yield return new WaitForSecondsRealtime(0.5f);
            // Pans of a 2D source, then places of a 3D source around the listener.
            foreach (var at in new[] { new Vector3(-1, 0, 0), new Vector3(0, 0, 0), new Vector3(1, 0, 0) }) yield return Play(400 + 100 * tone++, at.x, false, Vector3.zero);
            foreach (var at in new[] { new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(-1, 0, -1) }) yield return Play(400 + 100 * tone++, 0, true, at);
        }
        foreach (var rate in new[] { 22050, 44100, 48000 }) {
            AudioSettings.speakerMode = AudioSpeakerMode.Stereo;
            AudioSettings.outputSampleRate = rate;
            rows.Add($"\"rate{rate}\":[{(int)AudioSettings.speakerMode},{AudioSettings.outputSampleRate},{(int)AudioSettings.driverCapabilities}]");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Play(400 + 100 * tone++, -1, false, Vector3.zero);
        }
        AudioSettings.audioSpatialExperience = AudioSpatialExperience.HeadTracked;
        rows.Add($"\"experience\":[{(int)AudioSettings.audioSpatialExperience}]");
        File.WriteAllText(path, "{" + string.Join(",\n", rows) + "}\n");
        Application.Quit();
    }

    IEnumerator Play(float hz, float pan, bool spatial, Vector3 at) {
        var go = new GameObject("source");
        var s = go.AddComponent<AudioSource>();
        go.transform.position = at;
        s.clip = Tone(hz);
        s.loop = true;
        s.panStereo = pan;
        s.spatialBlend = spatial ? 1 : 0;
        s.dopplerLevel = 0;
        s.Play();
        yield return new WaitForSecondsRealtime(0.5f);
        DestroyImmediate(go);
        yield return new WaitForSecondsRealtime(0.2f);
    }
}
