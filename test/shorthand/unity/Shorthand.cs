using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The static members that a MonoBehaviour inherits, without "Object." in front. test/shorthand/app/ makes the same calls.
public static class Shorthand {
    public class Mark : MonoBehaviour { public int value = 7; }
    public class Probe : MonoBehaviour {
        public List<float> numbers = new();
        public GameObject prefab, doomed, later, parent;

        static float Flag(bool value) => value ? 1 : 0;
        // A static method of a MonoBehaviour has the same short names.
        static int Count() => FindObjectsOfType<Mark>().Length;

        static float Slope(Mesh.LodSelectionCurve curve) => curve.lodSlope;
        static Mesh.LodSelectionCurve Curve(float slope) => new Mesh.LodSelectionCurve(slope, 1);
        // A nested type with a dot, in each place a type can stand.
        public void Nested() {
            var made = new Mesh.LodSelectionCurve(2, 1);
            Mesh.LodSelectionCurve literal = new Mesh.LodSelectionCurve { lodBias = 3 };
            numbers.Add(made.lodSlope); numbers.Add(literal.lodBias); numbers.Add(Slope(Curve(4)));
            numbers.Add((int)Camera.GateFitMode.Fill); numbers.Add((int)ReflectionProbe.ReflectionProbeEvent.ReflectionProbeRemoved);
            var kept = new List<Mesh.LodSelectionCurve> { made, literal };
            numbers.Add(kept.Count); numbers.Add(kept[1].lodBias);
            Random.InitState(42);
            Random.State state = Random.state;
            var first = Random.value;
            Random.state = state;
            numbers.Add(Random.value - first);
            Mesh.MeshDataArray data = Mesh.AllocateWritableMeshData(2);
            numbers.Add(data.Length);
            data.Dispose();
            numbers.Add(new Mesh.LodSelectionCurve(5, 1).lodSlope);
        }

        public void Begin() {
            print("short");
            print(42);
            print(-1.5f);
            print(transform.position);

            prefab = new GameObject("Prefab");
            prefab.AddComponent<Mark>().value = 3;
            parent = new GameObject("Parent");
            parent.transform.position = new Vector3(-1.2f, 0, 6);

            var a = Instantiate(prefab);
            var b = Instantiate(prefab, new Vector3(-1.2f, 0, 6), Quaternion.Euler(-10.5f, 0, 90));
            var c = Instantiate(prefab, parent.transform);
            var d = Instantiate(prefab, parent.transform, true);
            var e = Instantiate(prefab, new Vector3(1, -2.5f, 3), Quaternion.identity, parent.transform);
            var m = Instantiate(prefab.GetComponent<Mark>());
            var n = Instantiate<GameObject>(prefab);
            foreach (var g in new[] { a, b, c, d, e, m.gameObject, n }) {
                numbers.Add(g.transform.position.x); numbers.Add(g.transform.position.y); numbers.Add(g.transform.position.z);
                numbers.Add(g.transform.localPosition.x); numbers.Add(g.transform.rotation.x); numbers.Add(g.transform.rotation.z);
                numbers.Add(g.GetComponent<Mark>().value);
                print(g.name);
            }
            numbers.Add(Count());
            numbers.Add(FindObjectsByType<Mark>().Length);
            numbers.Add(FindObjectOfType<Probe>() == this ? 1 : 0);
            numbers.Add(FindFirstObjectByType<Probe>() == this ? 1 : 0);
            numbers.Add(FindAnyObjectByType<Probe>() == this ? 1 : 0);
            m.gameObject.SetActive(false);
            numbers.Add(FindObjectsOfType<Mark>().Length);
            numbers.Add(FindObjectsOfType<Mark>(true).Length);
            numbers.Add(FindObjectsByType<Mark>(FindObjectsInactive.Include).Length);
            doomed = a; later = b;
            Destroy(doomed);
            Destroy(later, 0.1f);
            Destroy(c.GetComponent<Mark>());
            DestroyImmediate(d);
            numbers.Add(Flag(doomed)); numbers.Add(Flag(later)); numbers.Add(Flag(d)); numbers.Add(Count());
            DontDestroyOnLoad(e.transform.parent.gameObject);
            DontDestroyOnLoad(this);
            numbers.Add(CompareTag("Untagged") ? 1 : 0); numbers.Add(GetEntityId() != default ? 1 : 0);
            print(parent.scene.name);
            print(gameObject.scene.name);
        }
        public AsyncInstantiateOperation<GameObject> Launch() => InstantiateAsync(new GameObject("Async"));
        public void Check() {
            numbers.Add(Flag(doomed)); numbers.Add(Flag(later)); numbers.Add(Count());
        }
    }

    public static IEnumerator Run(Oracle o) {
        var log = new List<string>();
        // The Editor logs exceptions of its own windows too.
        void Hear(string message, string stack, LogType type) { if (type != LogType.Exception) log.Add(message); }
        Application.logMessageReceived += Hear;
        var probe = new GameObject("Probe").AddComponent<Probe>();
        probe.transform.position = new Vector3(1, 2, 3);
        probe.Begin();
        var op = probe.Launch();
        yield return null;
        probe.Check();
        for (int i = 0; i < 12; i++) yield return null;
        probe.Check();
        probe.numbers.Add(op.isDone ? 1 : 0);
        if (op.isDone) Debug.Log(op.Result[0].name);
        Application.logMessageReceived -= Hear;
        probe.Nested();
        o.Write("numbers", probe.numbers);
        o.Write("log", log);
        foreach (var root in probe.gameObject.scene.GetRootGameObjects()) if (root.name != "Oracle") Object.DestroyImmediate(root);
    }
}
