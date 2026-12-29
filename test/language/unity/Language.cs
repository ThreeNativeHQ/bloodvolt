using System.Collections;
using UnityEngine;

public static class Language {
    public class Mover : MonoBehaviour {
        public float speed = 5;
        void Awake() { speed += 1; }
        void Start() { speed += 2; }
        public float dt;
        void Update() { if (dt != 0) return; dt = Time.deltaTime; transform.position += Vector3.up * speed * Time.deltaTime; }
        public Rigidbody Body() => GetComponent<Rigidbody>();
    }
    static void Inc(ref float x, out float y) { y = ++x; }
    static float Apply(float x, System.Func<float,float> f) => f(x);
    public static IEnumerator Run(Oracle o) {
        var go = new GameObject("Player");
        var rb = go.AddComponent<Rigidbody>();
        rb.useGravity = false;
        var camera = go.AddComponent<Camera>();
        camera.enabled = false;
        var box = go.AddComponent<BoxCollider>();
        var v = new Vector3(1,2,3);
        rb.transform.position += Quaternion.identity * (v + -Vector3.up) * 2;
        o.Write("x", rb.transform.position.x);
        o.Write("equal", rb.transform.position == new Vector3(2,2,6));
        o.Write("name", camera.gameObject.name == "Player");
        o.Write("enabled", box.enabled);
        box.enabled = false;
        rb.isKinematic = true;
        Component c = rb;
        o.Write("cast", c is Rigidbody && (c as Rigidbody) == go.GetComponent<Rigidbody>());
        o.Write("clone", Object.Instantiate(go).name == "Player(Clone)");
        var flags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
        o.Write("flags", (int)flags);
        ParticleSystem.MainModule main = new GameObject().AddComponent<ParticleSystem>().main;
        o.Write("duration", main.duration);
        float x = 2;
        Inc(ref x, out float y);
        o.Write("lambda", Apply(y, a => a + x));
        o.Write("overload", Mathf.Max(Mathf.Max(1,2), Mathf.Max(3f,4f)));
        var mover = new GameObject().AddComponent<Mover>();
        o.Write("body", mover.Body() == null);
        yield return null;
        o.Write("speed", mover.speed);
        o.Write("dt", mover.dt);
        o.Write("step", mover.transform.position.y);
        Object.DestroyImmediate(go);
        o.Write("destroyed", rb == null);
    }
}
