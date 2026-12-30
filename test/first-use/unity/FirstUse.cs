using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Linq;

public class NewEmptyScene {}

// What a first scene uses without any setting: the parts of a primitive, its material, and gravity on it.
public static class FirstUse {
    static string N(float v) => (Mathf.Round(v * 1000) / 1000).ToString(System.Globalization.CultureInfo.InvariantCulture);
    static string V(Vector3 v) => N(v.x) + " " + N(v.y) + " " + N(v.z);
    public static IEnumerator Run(Oracle o) {
        for (int i = 0; i < 6; i++) {
            var g = GameObject.CreatePrimitive((PrimitiveType)i);
            var parts = g.GetComponents<Component>().Select(c => c.GetType().Name).OrderBy(n => n, System.StringComparer.Ordinal);
            var c = g.GetComponent<Collider>();
            var size = c is SphereCollider s ? N(s.radius) + " " + V(s.center)
                : c is CapsuleCollider p ? N(p.radius) + " " + N(p.height) + " " + p.direction + " " + V(p.center)
                : c is BoxCollider b ? V(b.size) + " " + V(b.center)
                : c is MeshCollider m ? m.convex + " " + (m.sharedMesh == g.GetComponent<MeshFilter>().sharedMesh) : "none";
            var material = g.GetComponent<Renderer>().sharedMaterial;
            o.Write(((PrimitiveType)i).ToString(), string.Join(" ", parts), size, material.shader.name, c.isTrigger.ToString(),
                V(c.bounds.size));
            g.SetActive(false);
        }
        // The names of a material: the default one, a new one, a copy, the instance of a renderer, and a given name.
        var made = new Material(Shader.Find("Unlit/Color"));
        var made2 = new Material(made);
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var first = part.GetComponent<Renderer>().sharedMaterial.name;
        var own = part.GetComponent<Renderer>().material.name;
        made.name = "mine";
        var copy = new Material(made);
        part.GetComponent<Renderer>().sharedMaterial = made;
        var own2 = part.GetComponent<Renderer>().material.name;
        o.Write("names", first, own, new Material(Shader.Find("Standard")).name, made2.name, made.name, copy.name, own2, made.shader.name, made.ToString());
        part.transform.position = new Vector3(5, 0, 0);
        part.transform.localScale = new Vector3(1, 2, 3);
        // Without SyncTransforms the bounds stay at the place of the last sync.
        var before = part.GetComponent<Collider>().bounds;
        Physics.SyncTransforms();
        var after = part.GetComponent<Collider>().bounds;
        o.Write("bounds", V(before.center), V(before.size), V(after.center), V(after.size));
        part.SetActive(false);
        // A base type finds each derived component, in the order of the object.
        var kit = new GameObject();
        kit.AddComponent<SphereCollider>();
        kit.AddComponent<Light>();
        kit.AddComponent<BoxCollider>();
        kit.AddComponent<LineRenderer>();
        kit.AddComponent<HingeJoint>();
        var child = new GameObject();
        child.transform.parent = kit.transform;
        child.AddComponent<CapsuleCollider>();
        child.AddComponent<TrailRenderer>();
        o.Write("bases", kit.GetComponent<Collider>().GetType().Name, kit.GetComponent<Behaviour>().GetType().Name,
            kit.GetComponent<Renderer>().GetType().Name, kit.GetComponent<Joint>().GetType().Name,
            kit.GetComponents<Collider>().Length.ToString(), kit.GetComponentsInChildren<Collider>().Length.ToString(),
            kit.GetComponentsInChildren<Renderer>().Length.ToString(), child.GetComponentInParent<Joint>().GetType().Name,
            Object.FindObjectsByType<Joint>(FindObjectsSortMode.None).Length.ToString(), (child.GetComponent<Joint>() == null).ToString());
        kit.SetActive(false);
        Physics.simulationMode = SimulationMode.Script;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.position = new Vector3(0, -1, 6);
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.position = new Vector3(-1.5f, 1, 6);
        cube.AddComponent<Rigidbody>();
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.position = new Vector3(0, 2, 6);
        ball.AddComponent<Rigidbody>();
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pillar.transform.position = new Vector3(1.5f, 0, 6);
        for (int i = 0; i < 200; i++) Physics.Simulate(.02f);
        o.Write("rest", V(cube.transform.position), V(ball.transform.position));
        var camera = new GameObject().AddComponent<Camera>();
        camera.enabled = false;
        camera.allowHDR = false;
        camera.transform.position = new Vector3(0, 1, 0);
        var sun = new GameObject().AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);
        cube.transform.rotation = Quaternion.Euler(0, 25, 0);
        pillar.SetActive(false);
        ball.SetActive(false);
        var red = GameObject.CreatePrimitive(PrimitiveType.Cube);
        red.transform.position = new Vector3(0, -.5f, 6);
        red.transform.rotation = cube.transform.rotation;
        red.GetComponent<Renderer>().material.color = new Color(.8f,.25f,.12f);
        for (int i=0; i<2; i++) {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.position = new Vector3(1.4f+i*1.2f, -.5f, 6);
            var m = sphere.GetComponent<Renderer>().material;
            m.SetFloat("_Metallic", 1);
            m.SetFloat("_Glossiness", i);
        }
        DynamicGI.UpdateEnvironment();
        for (int i=0; i<30; i++) yield return null;
        o.Write("sky", RenderSettings.skybox.name, RenderSettings.skybox.shader.name, RenderSettings.ambientMode.ToString());
        o.Picture("scene", camera, 1280, 720);
    }
}
