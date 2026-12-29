using UnityEngine;
using System.Collections;

// The pictures of the bridge test. The game draws some of these objects with ThreeBlood.
public static class BridgeCases {
    static GameObject Make(PrimitiveType type, Color color, Vector3 p, Vector3 e, float s) {
        var g = GameObject.CreatePrimitive(type);
        var m = new Material(Shader.Find("Unlit/Color"));
        m.color = color;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        g.transform.position = p;
        g.transform.eulerAngles = e;
        g.transform.localScale = Vector3.one * s;
        return g;
    }
    static void Textured(Color32 color, Vector3 p) {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, color);
        t.Apply();
        var g = Make(PrimitiveType.Quad, Color.white, p, Vector3.zero, .7f);
        var m = new Material(Shader.Find("Unlit/Texture"));
        m.mainTexture = t;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
    }
    public static IEnumerator Run(Oracle o) {
        var c = new GameObject().AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color32(49,77,121,255);
        c.aspect = 640f/360;
        c.transform.position = new Vector3(0,0,-1);
        var a = Make(PrimitiveType.Cube, Color.red, new Vector3(-1.2f,0,6), new Vector3(0,30,0), 1.5f);
        var b = Make(PrimitiveType.Cube, Color.green, new Vector3(-.2f,.3f,6.4f), new Vector3(20,0,0), 1.2f);
        var parent = new GameObject();
        parent.transform.position = new Vector3(1.2f,-.6f,6);
        parent.transform.eulerAngles = new Vector3(0,0,25);
        var child = Make(PrimitiveType.Cube, Color.blue, Vector3.zero, Vector3.zero, 1);
        child.transform.SetParent(parent.transform, false);
        child.transform.localPosition = new Vector3(.3f,.8f,-.5f);
        child.transform.localScale = Vector3.one * .7f;
        var q = Make(PrimitiveType.Cube, Color.white, new Vector3(0,-1.6f,6), Vector3.zero, .5f);
        var tail = Make(PrimitiveType.Cube, new Color(1,0,1), Vector3.zero, Vector3.zero, 1);
        tail.transform.SetParent(q.transform, false);
        tail.transform.localPosition = new Vector3(1.8f,0,0);
        tail.transform.localScale = Vector3.one * .6f;
        var ball = Make(PrimitiveType.Sphere, Color.cyan, new Vector3(2.4f,1.3f,7), Vector3.zero, 1);
        o.Picture("scene0", c);
        a.SetActive(false);
        parent.SetActive(false);
        q.SetActive(false);
        o.Picture("scene1", c);
        b.SetActive(false);
        ball.SetActive(false);
        Make(PrimitiveType.Cube, new Color32(128,64,255,255), new Vector3(-1.2f,0,5), new Vector3(30,30,0), 1);
        Make(PrimitiveType.Cube, Color.red, new Vector3(1.2f,0,5), new Vector3(0,45,10), 1);
        Textured(new Color32(255,200,0,255), new Vector3(-1.2f,1.5f,5));
        Textured(new Color32(0,200,255,255), new Vector3(1.2f,1.5f,5));
        o.Picture("scene2", c);
        yield break;
    }
}
