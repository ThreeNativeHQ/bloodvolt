using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Every call here uses one Unity form that PRD-025 added. test/forms/app/ makes the same calls in the same order.
public static class Forms {
    public class Probe : MonoBehaviour {
        public int count; public int total;
        void Hit() { count++; }
        void Value(int v) { count++; total += v; }
    }
    public class Part : MonoBehaviour {}

    static GameObject Node(string name, Vector3 position, Vector3 euler, Transform parent = null) {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localEulerAngles = euler;
        return go;
    }

    public static IEnumerator Run(Oracle o) {
        var root = Node("Root", new Vector3(1, 2, 3), new Vector3(20, 35, 10));
        root.transform.localScale = new Vector3(2, 2, 2);
        var child = Node("Child", new Vector3(0.5f, -1, 2), new Vector3(5, 50, -15), root.transform);
        var other = Node("Other", new Vector3(-3, 1, 4), new Vector3(30, 60, 45));
        var t = child.transform;
        var u = other.transform;

        var rotations = new List<Quaternion>();
        System.Action keep = () => rotations.Add(t.rotation);
        t.Rotate(0, 90, 0); keep();
        t.Rotate(10, 20, 30, Space.World); keep();
        t.Rotate(new Vector3(0, 1, 1), 45); keep();
        t.Rotate(new Vector3(1, 1, 0), 30, Space.World); keep();
        t.Rotate(new Vector3(5, -15, 25), Space.World); keep();
        t.Rotate(1.5f, -90, 0); keep();
        t.Rotate(Vector3.up, -30, Space.Self); keep();
        o.Write("rotate", rotations);

        var positions = new List<Vector3>();
        System.Action at = () => positions.Add(t.position);
        t.Translate(1, 0, 0); at();
        t.Translate(0, 1, 0, Space.World); at();
        t.Translate(new Vector3(0, 0, 1), u); at();
        t.Translate(1, 2, 3, u); at();
        t.Translate(new Vector3(1, 1, 1), (Transform)null); at();
        o.Write("translate", positions);

        var looks = new List<Quaternion>();
        t.LookAt(u); looks.Add(t.rotation);
        t.LookAt(u, Vector3.right); looks.Add(t.rotation);
        t.LookAt(new Vector3(3, 4, 5), Vector3.forward); looks.Add(t.rotation);
        o.Write("look", looks);

        o.Write("points", t.TransformPoint(1, 2, 3), t.InverseTransformPoint(1, 2, 3), t.TransformVector(1, 2, 3),
            t.InverseTransformVector(1, 2, 3), t.TransformDirection(1, 2, 3), t.InverseTransformDirection(1, 2, 3));

        t.SetParent(u);
        o.Write("parent", t.parent == u, t.position, t.localPosition, t.localRotation);

        // Where a clone lands under a new parent.
        var source = Node("Source", new Vector3(1, 1, 1), new Vector3(0, 45, 0), u);
        source.transform.localScale = new Vector3(1, 2, 1);
        var places = new List<Vector3>();
        System.Action<GameObject> place = g => { places.Add(g.transform.localPosition); places.Add(g.transform.position); places.Add(g.transform.localScale); places.Add(g.transform.eulerAngles); };
        var a = Object.Instantiate(source, root.transform);
        place(a);
        var b = Object.Instantiate(source, root.transform, true);
        place(b);
        var c = Object.Instantiate(source, root.transform, false);
        place(c);
        var tree = SceneManager.CreateScene("Forms");
        var d = (GameObject)Object.Instantiate((Object)source, tree);
        place(d);
        o.Write("instantiate", places);
        o.Write("cloneNames", a.name, d.name, d.scene == tree);

        var ops = new List<AsyncInstantiateOperation<GameObject>> {
            Object.InstantiateAsync(source, root.transform),
            Object.InstantiateAsync(source, new Vector3(1, 0, 0), Quaternion.Euler(0, 10, 0)),
            Object.InstantiateAsync(source, root.transform, new Vector3(2, 0, 0), Quaternion.Euler(0, 20, 0)),
            Object.InstantiateAsync(source, 2, root.transform),
            Object.InstantiateAsync(source, 2, new Vector3(3, 0, 0), Quaternion.Euler(0, 30, 0)),
            Object.InstantiateAsync(source, 3, new Vector3[] { new Vector3(4, 0, 0), new Vector3(5, 0, 0) }, new Quaternion[] { Quaternion.identity, Quaternion.Euler(0, 40, 0) }),
            Object.InstantiateAsync(source, 2, root.transform, new Vector3(6, 0, 0), Quaternion.Euler(0, 50, 0)),
            Object.InstantiateAsync(source, 2, root.transform, new Vector3[] { new Vector3(7, 0, 0), new Vector3(8, 0, 0) }, new Quaternion[] { Quaternion.identity, Quaternion.Euler(0, 60, 0) }),
        };
        while (ops.Exists(op => !op.isDone)) yield return null;
        var made = new List<Vector3>();
        foreach (var op in ops) foreach (var g in op.Result) { made.Add(g.transform.position); made.Add(g.transform.eulerAngles); }
        o.Write("async", made);

        var holder = new GameObject("Holder");
        holder.tag = "Player";
        var inner = new GameObject("Inner");
        inner.transform.SetParent(holder.transform);
        var part = inner.AddComponent<Part>();
        var list = new List<Part> { null, null };
        var parts = new List<Component>();
        var found = new List<GameObject>();
        holder.GetComponentsInChildren<Part>(true, list);
        var counts = new List<float> { list.Count };
        holder.GetComponentsInChildren<Part>(list); counts.Add(list.Count);
        inner.GetComponentsInParent<Part>(true, list); counts.Add(list.Count);
        inner.GetComponents<Part>(list); counts.Add(list.Count);
        holder.GetComponents(typeof(Transform), parts); counts.Add(parts.Count);
        GameObject.FindGameObjectsWithTag("Player", found); counts.Add(found.Count);
        inner.SetActive(false);
        counts.Add(holder.GetComponentInChildren<Part>() == null ? 1 : 0);
        counts.Add(holder.GetComponentInChildren<Part>(true) == part ? 1 : 0);
        counts.Add(holder.GetComponentsInChildren<Part>().Length);
        counts.Add(holder.GetComponentsInChildren<Part>(true).Length);
        inner.SetActive(true);
        counts.Add(inner.GetComponentInParent<Transform>() == inner.transform ? 1 : 0);
        counts.Add(inner.GetComponentsInParent<Transform>().Length);
        Part got;
        counts.Add(inner.TryGetComponent<Part>(out got) && got == part ? 1 : 0);
        counts.Add(inner.transform.TryGetComponent(out got) ? 1 : 0);
        counts.Add(holder.TryGetComponent(out got) ? 1 : 0);
        counts.Add(inner.GetComponent<Part>() == part ? 1 : 0);
        o.Write("components", counts);

        var probe = holder.AddComponent<Probe>();
        holder.SendMessage("Hit");
        holder.SendMessage("Hit", SendMessageOptions.DontRequireReceiver);
        holder.SendMessage("Missing", SendMessageOptions.DontRequireReceiver);
        holder.SendMessage("Value", 3);
        probe.SendMessage("Hit", SendMessageOptions.RequireReceiver);
        holder.SendMessageUpwards("Hit", SendMessageOptions.DontRequireReceiver);
        holder.BroadcastMessage("Hit", SendMessageOptions.DontRequireReceiver);
        o.Write("messages", probe.count, probe.total);

        var main = SceneManager.GetActiveScene();
        var first = SceneManager.CreateScene("FormsFirst");
        var second = SceneManager.CreateScene("FormsSecond");
        var a1 = SceneManager.UnloadSceneAsync("FormsFirst");
        var a2 = SceneManager.UnloadSceneAsync("FormsSecond", UnloadSceneOptions.None);
        while (!a1.isDone || !a2.isDone) yield return null;
        o.Write("unload", first.IsValid(), second.IsValid());
        var roots = new List<GameObject> { null };
        tree.GetRootGameObjects(roots);
        o.Write("roots", roots.Count, roots[0] == d);

        o.Write("vector", Vector2.SqrMagnitude(a: new Vector2(3, 4)), Quaternion.Euler(1, 2, 3).normalized);

        // What the console gets for each kind of value.
        var lines = new List<string>();
        Application.LogCallback hear = (message, stack, type) => lines.Add(type + " " + message);
        Application.logMessageReceived += hear;
        Debug.Log(1.5f); Debug.Log(100f); Debug.Log(0.1f); Debug.Log(-0f); Debug.Log(1e10f); Debug.Log(1.0f / 3); Debug.Log(float.NaN);
        Debug.Log(5); Debug.Log(-7L); Debug.Log(true); Debug.Log(false); Debug.Log(2.5); Debug.Log("text");
        Debug.Log(new Vector3(1.25f, 2, -3)); Debug.Log(new Vector2(1, 2)); Debug.Log(Quaternion.identity); Debug.Log(new Color(1, 0.5f, 0, 1));
        Debug.Log(holder); Debug.Log(holder.transform); Debug.Log(part);
        Debug.Log("context", holder);
        Debug.LogWarning(3); Debug.LogWarning("warn", holder);
        Debug.LogError(4.5f); Debug.LogError("error", holder);
        Debug.LogAssertion(true); Debug.LogAssertion("assertion", holder);
        Debug.Assert(false, 12); Debug.Assert(false, "why", holder); Debug.Assert(false, holder);
        var log = Debug.unityLogger;
        log.Log(1); log.Log("tag", 2); log.Log("tag", 3, holder); log.Log(LogType.Warning, 4); log.Log(LogType.Log, "tag", 5); log.Log(LogType.Log, 6, holder);
        log.Log(LogType.Log, "tag", 7, holder);
        log.LogWarning("tag", 8); log.LogWarning("tag", 9, holder); log.LogError("tag", 10); log.LogError("tag", 11, holder);
        MonoBehaviour.print(19);
        Application.logMessageReceived -= hear;
        o.Write("log", lines);

        var points = new Vector3[] { new Vector3(1, 2, 3), new Vector3(-4, 0, 1) };
        var moved = new Vector3[2];
        var turns = new Quaternion[] { Quaternion.identity, Quaternion.Euler(0, 30, 0) };
        u.TransformPoints(points, moved);
        u.InverseTransformDirections(points);
        o.Write("lists", points[0], moved[0], points[1], moved[1]);
        var spread = Object.InstantiateAsync(source, 2, moved, turns);
        while (!spread.isDone) yield return null;
        var spreadMade = new List<Vector3>();
        foreach (var g in spread.Result) { spreadMade.Add(g.transform.position); spreadMade.Add(g.transform.eulerAngles); }
        o.Write("spread", spreadMade);
    }
}
