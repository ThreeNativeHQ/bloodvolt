// Runs the C# cases of one test in play mode and writes what Unity computes and draws.
// A case is a public static class with `public static IEnumerator Run(Oracle o)`. The frame time is fixed at 1/60 s.
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public class Oracle : MonoBehaviour {
    readonly StringBuilder text = new StringBuilder("{");
    string dir;
    bool failed;

    // Numbers, vectors, matrices, colors, strings, booleans, enums, and lists of them.
    public void Write(string name, params object[] values) {
        if (text.Length > 1) text.Append(",");
        text.Append("\n").Append(Json(name)).Append(":").Append(values.Length == 1 ? Json(values[0]) : Json(values));
    }

    // What a camera sees, as <name>.png.
    public void Picture(string name, Camera camera, int width = 640, int height = 360, int samples = 1) {
        var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = samples };
        var before = camera.targetTexture;
        camera.targetTexture = target;
        camera.Render();
        camera.targetTexture = before;
        var active = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = active;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
        target.Release();
        Destroy(image);
    }

    static string Num(double v) => double.IsNaN(v) ? "\"NaN\"" : double.IsPositiveInfinity(v) ? "\"Infinity\"" : double.IsNegativeInfinity(v) ? "\"-Infinity\""
        : v == 0 && 1 / v < 0 ? "-0.0" : v.ToString("R", CultureInfo.InvariantCulture);
    static string Json(object v) {
        switch (v) {
            case null: return "null";
            case bool b: return b ? "true" : "false";
            case string s: return "\"" + string.Concat(s.Select(c => c < 32 || c == '"' || c == '\\' ? "\\u" + ((int)c).ToString("x4") : c.ToString())) + "\"";
            case float f: return Num(f);
            case Enum e: return Json(e.ToString());
            case Vector2 a: return Json(new[] { a.x, a.y });
            case Vector3 a: return Json(new[] { a.x, a.y, a.z });
            case Vector4 a: return Json(new[] { a.x, a.y, a.z, a.w });
            case Quaternion a: return Json(new[] { a.x, a.y, a.z, a.w });
            case Color a: return Json(new[] { a.r, a.g, a.b, a.a });
            // By columns, as Matrix4x4[int].
            case Matrix4x4 m: return Json(Enumerable.Range(0, 16).Select(i => m[i]).ToArray());
            case Bounds b: return Json(new[] { b.center, b.size });
            case IEnumerable list: return "[" + string.Join(",", list.Cast<object>().Select(Json)) + "]";
            case IConvertible n: return Num(n.ToDouble(CultureInfo.InvariantCulture));
            default: return Json(v.ToString());
        }
    }

    static string Arg(string name) {
        var a = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(a, name);
        return i < 0 ? null : a[i + 1];
    }

    [RuntimeInitializeOnLoadMethod]
    static void Begin() { if (Arg("-oracleOut") != null) new GameObject("Oracle").AddComponent<Oracle>(); }

    IEnumerator Start() {
        dir = Arg("-oracleOut");
        Time.captureDeltaTime = 1f / 60;
        DontDestroyOnLoad(gameObject);
        // The Editor logs exceptions of its own windows too. Only those of the cases count.
        Application.logMessageReceived += (message, stack, type) => { if (type == LogType.Exception && stack.Contains("Assets/")) { failed = true; Debug.Log("Oracle failed: " + message); } };
        var cases = typeof(Oracle).Assembly.GetTypes().Where(t => t.IsAbstract && t.IsSealed && t.GetMethod("Run", new[] { typeof(Oracle) }) != null)
            .OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
        foreach (var t in cases) {
            Debug.Log("Oracle case " + t.Name);
            // An exception stops a coroutine without a word to its caller, so each step is taken here.
            var steps = (IEnumerator)t.GetMethod("Run").Invoke(null, new object[] { this });
            while (true) {
                object step;
                try { if (!steps.MoveNext()) break; step = steps.Current; }
                catch (Exception e) { failed = true; Debug.Log("Oracle failed: " + t.Name + " " + e); break; }
                yield return step;
            }
        }
        File.WriteAllText(Path.Combine(dir, "values.json"), text.Append("\n}\n").ToString());
        Debug.Log($"Oracle finished {cases.Count} cases, failed {failed}");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(failed || cases.Count == 0 ? 3 : 0);
#endif
    }

#if UNITY_EDITOR
    public static void Play() {
        // The color space of a new Unity project.
        UnityEditor.PlayerSettings.colorSpace = ColorSpace.Linear;
        if (typeof(Oracle).Assembly.GetType("NewEmptyScene") != null)
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        UnityEditor.EditorApplication.EnterPlaymode();
    }
#endif
}
