// Runs one case in a release player and writes its times as JSON.
//   Speed.x86_64 -case <name> -out <file.json> [-seconds 10] [-picture <file.png>]
// A case that sets `frames` runs exactly that many steps, so each run does the same work.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

public class Case {
    public Action<int> step;       // The case's own work of one frame, timed as `script`.
    public int frames;             // 0: measure for `-seconds` seconds.
    public Action<float> freeze;   // Poses the scene at a time, for a picture.
    public Func<string> built;     // Counts of what is in the scene, as JSON.
}

public class Bench : MonoBehaviour {
    public static string Arg(string name, string fallback = null) {
        var a = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(a, name);
        return i < 0 || i + 1 >= a.Length ? fallback : a[i + 1];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() { if (Arg("-case") != null) new GameObject("Bench").AddComponent<Bench>(); }

    Case run;
    readonly Stopwatch clock = new Stopwatch(), work = new Stopwatch();
    readonly FrameTiming[] timing = new FrameTiming[1];
    readonly List<double> frame = new List<double>(1 << 20), script = new List<double>(1 << 20),
        main = new List<double>(1 << 20), render = new List<double>(1 << 20), gpu = new List<double>(1 << 20);
    ulong seen;
    int stepped;
    bool measuring, done;
    double start, last, seconds;

    void Start() {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Application.runInBackground = true;
        seconds = double.Parse(Arg("-seconds", "10"), CultureInfo.InvariantCulture);
        var name = Arg("-case");
        try { run = name == "stress" ? Stress.Build() : name == "game" ? new Case() : Cases.Build(name); }
        catch (Exception e) { UnityEngine.Debug.LogException(e); Application.Quit(3); return; }
        clock.Start();
        if (Arg("-picture") != null) StartCoroutine(Picture(Arg("-picture")));
    }

    // Drawn into a texture, so it also works with -batchmode, which opens no window on the desktop.
    IEnumerator Picture(string path) {
        var at = float.Parse(Arg("-time", "10"), CultureInfo.InvariantCulture);
        done = true;
        yield return null;
        for (var i = 0; i < 5; i++) { run.freeze?.Invoke(at); yield return null; }
        run.freeze?.Invoke(at);
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var camera = Camera.allCameras[0];
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        File.WriteAllText(Arg("-out"), "{\"built\":" + (run.built?.Invoke() ?? "{}") + "}\n");
        Application.Quit(0);
    }

    void Update() {
        if (done || run == null) return;
        var now = clock.Elapsed.TotalMilliseconds;
        var delta = now - last;
        last = now;
        // Warm up: shaders, caches and the first frames of the scene are not measured.
        if (!measuring) {
            if (now < 3000 || Time.frameCount < 100) { if (run.frames == 0) run.step?.Invoke(stepped++); FrameTimingManager.CaptureFrameTimings(); return; }
            measuring = true;
            start = now;
        } else {
            frame.Add(delta);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) == 1 && timing[0].frameStartTimestamp != seen) {
                var t = timing[0];
                seen = t.frameStartTimestamp;
                // The main thread's own work. The wait for the GPU is a counter of its own and is not in it.
                main.Add(t.cpuMainThreadFrameTime);
                render.Add(t.cpuRenderThreadFrameTime);
                if (t.gpuFrameTime > 0) gpu.Add(t.gpuFrameTime);
            }
            if (run.frames > 0 ? script.Count >= run.frames : now - start >= seconds * 1000 && frame.Count >= 300) { Finish(now - start); return; }
        }
        if (run.step == null) return;
        work.Restart();
        run.step(stepped++);
        work.Stop();
        script.Add(work.Elapsed.TotalMilliseconds);
    }

    static string Stat(List<double> v) {
        if (v.Count == 0 || v.All(x => x == 0)) return "null";
        var s = v.OrderBy(x => x).ToList();
        string P(double p) => s[Math.Min(s.Count - 1, (int)(p * s.Count))].ToString("0.####", CultureInfo.InvariantCulture);
        return "{\"p50\":" + P(0.5) + ",\"p95\":" + P(0.95) + "}";
    }

    void Finish(double elapsed) {
        done = true;
        var text = "{\"case\":\"" + Arg("-case") + "\",\"frames\":" + frame.Count
            + ",\"fps\":" + (1000 * frame.Count / elapsed).ToString("0.##", CultureInfo.InvariantCulture)
            + ",\"frame\":" + Stat(frame) + ",\"script\":" + Stat(script) + ",\"main\":" + Stat(main)
            + ",\"render\":" + Stat(render) + ",\"gpu\":" + Stat(gpu)
            + ",\"unity\":\"" + Application.unityVersion + "\",\"backend\":\""
#if ENABLE_IL2CPP
            + "IL2CPP"
#else
            + "Mono"
#endif
            + "\",\"graphics\":\"" + SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsDeviceType + "\""
            + ",\"screen\":\"" + Screen.width + "x" + Screen.height + "\""
            + ",\"built\":" + (run.built?.Invoke() ?? "{}") + "}\n";
        File.WriteAllText(Arg("-out"), text);
        Application.Quit(0);
    }
}
