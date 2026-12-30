// Offline capture of what Unity mixes. AudioRenderer stops the real output and hands over each block of 1024 frames.
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

public static class Rig {
    public static readonly List<float> Left = new List<float>(), Right = new List<float>();
    public static void Pull() {
        int n = AudioRenderer.GetSampleCountForCaptureFrame();
        var a = new NativeArray<float>(n * 2, Allocator.Temp);
        AudioRenderer.Render(a);
        for (int i = 0; i < n; i++) { Left.Add(a[i * 2]); Right.Add(a[i * 2 + 1]); }
        a.Dispose();
    }
    public static IEnumerator Frames(int n) { for (int f = 0; f < n; f++) { yield return null; Pull(); } }
    public static float Rms(List<float> c, int count = 2048) {
        double s = 0;
        for (int i = c.Count - count; i < c.Count; i++) s += (double)c[i] * c[i];
        return (float)System.Math.Sqrt(s / count);
    }
    public static float[] Level(int count = 2048) => new[] { Rms(Left, count), Rms(Right, count) };
    // Frequency from the upward zero crossings of the last `count` frames of the louder channel.
    public static double Frequency(int count) {
        var c = Rms(Left, count) > Rms(Right, count) ? Left : Right;
        double first = 0, last = 0; int n = 0;
        for (int i = c.Count - count + 1; i < c.Count; i++) if (c[i - 1] < 0 && c[i] >= 0) {
            double at = i - 1 + c[i - 1] / (double)(c[i - 1] - c[i]);
            if (n == 0) first = at;
            last = at; n++;
        }
        return n < 2 ? 0 : (n - 1) / (last - first) * 48000;
    }
    public static AudioClip Dc(params float[] channels) {
        var data = new float[48000 * channels.Length];
        for (int i = 0; i < data.Length; i++) data[i] = channels[i % channels.Length];
        var clip = AudioClip.Create("dc", 48000, channels.Length, 48000, false);
        clip.SetData(data, 0);
        return clip;
    }
    public static AudioClip Sine(float hz, float amplitude = 0.5f, int length = 48000, int rate = 48000) {
        var data = new float[length];
        for (int i = 0; i < length; i++) data[i] = amplitude * (float)System.Math.Sin(2 * System.Math.PI * hz * i / rate);
        var clip = AudioClip.Create("sine", length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
    public static AudioListener Listener() {
        foreach (var old in Object.FindObjectsByType<AudioListener>()) Object.DestroyImmediate(old.gameObject);
        foreach (var old in Object.FindObjectsByType<AudioSource>()) Object.DestroyImmediate(old.gameObject);
        foreach (var old in Object.FindObjectsByType<AudioReverbZone>()) Object.DestroyImmediate(old.gameObject);
        AudioListener.volume = 1; AudioListener.pause = false;
        return new GameObject("listener").AddComponent<AudioListener>();
    }
    public static AudioSource Source(AudioClip clip, bool loop = true) {
        var s = new GameObject("source").AddComponent<AudioSource>();
        s.playOnAwake = false; s.clip = clip; s.loop = loop; s.dopplerLevel = 0;
        return s;
    }
}
