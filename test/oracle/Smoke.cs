using System.Collections;
using UnityEngine;

// The reference tool itself: values, frame steps, a script callback and a picture with the Standard shader.
public static class Smoke {
    public class Counter : MonoBehaviour { public int updates; void Update() { updates++; } }

    public static IEnumerator Run(Oracle o) {
        o.Write("cross", Vector3.Cross(Vector3.right, Vector3.up));
        o.Write("euler", Quaternion.Euler(10, 20, 30));
        var counter = new GameObject("counter").AddComponent<Counter>();
        var time = Time.time;
        for (var i = 0; i < 10; i++) yield return null;
        o.Write("updates", counter.updates);
        o.Write("elapsed", Time.time - time);
        var camera = new GameObject("camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0, 1, -5);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(0x31, 0x4d, 0x79, 0);
        var light = new GameObject("light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.rotation = Quaternion.Euler(0, 30, 0);
        o.Write("shader", cube.GetComponent<Renderer>().sharedMaterial.shader.name);
        o.Write("pipeline", QualitySettings.renderPipeline == null ? "built-in" : QualitySettings.renderPipeline.name);
        o.Write("colorSpace", QualitySettings.activeColorSpace);
        o.Picture("cube", camera);
        yield return null;
    }
}
