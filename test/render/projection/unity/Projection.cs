using System.Collections;
using UnityEngine;

public static class Projection {
    static Material Particle(int source, int target) {
        var m = new Material(Shader.Find("Particles/Standard Unlit"));
        m.SetInt("_SrcBlend", source);
        m.SetInt("_DstBlend", target);
        m.SetInt("_ZWrite", target == 0 ? 1 : 0);
        m.SetInt("_Cull", 0);
        m.renderQueue = target == 0 ? 2000 : 3000;
        return m;
    }
    static void Triangle(int layer, Vector3 at, Material m) {
        var g = new GameObject();
        g.layer = layer;
        g.transform.position = at;
        var mesh = new Mesh();
        mesh.vertices = new[]{new Vector3(-1,-1,0),new Vector3(0,1,0),new Vector3(1,-1,0)};
        mesh.colors = new[]{Color.red,new Color(0.2f,0.8f,0.4f),new Color(0.1f,0.3f,0.9f)};
        mesh.triangles = new[]{0,1,2};
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
    }
    public static IEnumerator Run(Oracle o) {
        var c = new GameObject().AddComponent<Camera>();
        c.farClipPlane = 32;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.1f,0.1f,0.2f);
        c.cullingMask = 1;
        c.aspect = 16f/9;
        // The view is one unit to the right, and the near plane is the plane y = 0.
        c.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1,1,-1)) * Matrix4x4.Translate(new Vector3(-1,-0.5f,0));
        var view = c.worldToCameraMatrix;
        var normal = view.MultiplyVector(Vector3.up);
        var point = view.MultiplyPoint(Vector3.zero);
        c.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(point,normal)));
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.position = new Vector3(-2,0,6);
        cube.transform.localScale = Vector3.one*2;
        cube.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")){color=new Color(1,0.6f,0.2f)};
        Triangle(0,new Vector3(1,1.2f,6),Particle(1,0));
        Triangle(0,new Vector3(2,1.2f,5.5f),Particle(1,1));
        Triangle(4,new Vector3(4,1.2f,6),Particle(1,0));
        yield return null;
        o.Picture("scene118",c,1280,720);
    }
}
