// Immediate drawing as a game writes it: GL between Camera callbacks and into a render texture.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class Immediate {
    static Camera NewCamera(bool orthographic) {
        foreach (var old in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (old.name != "Oracle") Object.DestroyImmediate(old);
        var c = new GameObject("cam").AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.orthographic = orthographic;
        c.orthographicSize = 1;
        c.farClipPlane = 32;
        return c;
    }
    static void Shot(Oracle o, string name, Camera c, Camera.CameraCallback post, Camera.CameraCallback pre = null) {
        Camera.CameraCallback a = cam => { if (cam == c) post(cam); }, b = cam => { if (cam == c && pre != null) pre(cam); };
        Camera.onPostRender += a; Camera.onPreRender += b;
        try { o.Picture(name, c, 1280, 720); }
        finally { Camera.onPostRender -= a; Camera.onPreRender -= b; }
    }
    static Material Colored() {
        var m = new Material(Shader.Find("Hidden/Internal-Colored"));
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_Cull", (int)CullMode.Off);
        m.SetInt("_ZWrite", 0);
        return m;
    }
    static void Quad(float x, float y, float w, float h, float z = 0) {
        GL.Vertex3(x, y, z); GL.Vertex3(x, y + h, z); GL.Vertex3(x + w, y + h, z); GL.Vertex3(x + w, y, z);
    }
    static void UvQuad(float x, float y, float w, float h, int form) {
        var uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
        var p = new[] { new Vector3(x, y), new Vector3(x, y + h), new Vector3(x + w, y + h), new Vector3(x + w, y) };
        for (var i = 0; i < 4; i++) {
            if (form == 0) GL.TexCoord2(uv[i].x, uv[i].y);
            else if (form == 1) GL.TexCoord(uv[i]);
            else if (form == 2) GL.TexCoord3(uv[i].x, uv[i].y, 0);
            else if (form == 3) GL.MultiTexCoord(0, uv[i]);
            else if (form == 4) GL.MultiTexCoord2(0, uv[i].x, uv[i].y);
            else GL.MultiTexCoord3(0, uv[i].x, uv[i].y, 0);
            GL.Vertex(p[i]);
        }
    }
    static Texture2D Four() {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        t.SetPixels(new[] { Color.red, Color.green, Color.blue, Color.white });
        t.Apply();
        return t;
    }
    public static IEnumerator Run(Oracle o) {
        // Vertex colors, lines, blend and the state calls that show nothing.
        var c = NewCamera(true);
        var colored = new Material(Shader.Find("Hidden/Internal-Colored"));
        var blended = Colored();
        Shot(o, "scene59", c, cam => {
            GL.PushMatrix();
            colored.SetPass(0);
            GL.LoadOrtho();
            GL.Begin(GL.QUADS);
            GL.Color(Color.red); GL.Vertex3(.05f, .05f, 0);
            GL.Color(Color.green); GL.Vertex3(.05f, .45f, 0);
            GL.Color(Color.blue); GL.Vertex3(.45f, .45f, 0);
            GL.Color(Color.white); GL.Vertex3(.45f, .05f, 0);
            GL.End();
            GL.Begin(GL.TRIANGLES);
            GL.Color(new Color(.5f, .25f, .75f)); GL.Vertex3(.55f, .05f, 0); GL.Vertex3(.55f, .45f, 0); GL.Vertex3(.95f, .05f, 0);
            GL.End();
            GL.Flush(); GL.InvalidateState(); GL.RenderTargetBarrier();
            blended.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(new Color(1, 1, 0, .5f)); Quad(.2f, .2f, .6f, .15f);
            GL.End();
            GL.Begin(GL.LINES);
            GL.Color(Color.white);
            for (var i = 0; i < 8; i++) { GL.Vertex3(.05f, .55f + i * .05f, 0); GL.Vertex3(.45f, .55f + i * .04f, 0); }
            GL.End();
            GL.Begin(GL.LINE_STRIP);
            GL.Color(Color.cyan);
            GL.Vertex3(.55f, .55f, 0); GL.Vertex3(.6f, .9f, 0); GL.Vertex3(.75f, .6f, 0); GL.Vertex3(.9f, .95f, 0); GL.Vertex3(.95f, .55f, 0);
            GL.End();
            GL.Begin(GL.TRIANGLE_STRIP);
            GL.Color(Color.magenta);
            GL.Vertex3(.6f, .5f, 0); GL.Vertex3(.65f, .58f, 0); GL.Vertex3(.75f, .5f, 0); GL.Vertex3(.8f, .58f, 0);
            GL.End();
            GL.PopMatrix();
        });
        // Texture coordinates, in pixels of the target.
        c = NewCamera(true);
        var textured = new Material(Shader.Find("Unlit/Texture")) { mainTexture = Four() };
        var sprite = new Material(Shader.Find("Sprites/Default")) { mainTexture = Four() };
        Shot(o, "scene60", c, cam => {
            float w = cam.pixelWidth, h = cam.pixelHeight;
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            textured.SetPass(0);
            for (var form = 0; form < 6; form++) {
                GL.Begin(GL.QUADS);
                UvQuad(w * (.03f + .16f * form), h * .55f, w * .13f, h * .3f, form);
                GL.End();
            }
            sprite.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(new Color(.5f, 1, 1, 1)); UvQuad(w * .1f, h * .1f, w * .3f, h * .35f, 0);
            GL.End();
            GL.LoadPixelMatrix(0, 640, 360, 0);
            sprite.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white); UvQuad(320, 200, 200, 120, 0);
            GL.End();
            GL.PopMatrix();
        });
        // The camera matrices: world space, view space after LoadIdentity, and a projection of the game.
        c = NewCamera(false);
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.gray };
        cube.transform.position = new Vector3(0, 0, 5);
        cube.transform.rotation = Quaternion.Euler(20, 30, 0);
        var view = Colored();
        Shot(o, "scene61", c, cam => {
            o.Write("modelview", GL.modelview);
            view.SetPass(0);
            GL.PushMatrix();
            GL.MultMatrix(Matrix4x4.TRS(new Vector3(-2, .5f, 6), Quaternion.Euler(0, 0, 30), Vector3.one));
            GL.Begin(GL.QUADS); GL.Color(Color.red); Quad(-.5f, -.5f, 1, 1); GL.End();
            GL.PopMatrix();
            GL.PushMatrix();
            GL.LoadIdentity();
            o.Write("identity", GL.modelview);
            GL.Begin(GL.QUADS); GL.Color(Color.green); Quad(1, -1, 1, 1, -5); GL.End();
            GL.modelview = Matrix4x4.Translate(new Vector3(0, 1.5f, 0));
            GL.Begin(GL.QUADS); GL.Color(Color.blue); Quad(-.5f, -.5f, 1, 1, -6); GL.End();
            GL.LoadProjectionMatrix(Matrix4x4.Perspective(90, 16f / 9, .1f, 50));
            GL.Begin(GL.TRIANGLES); GL.Color(Color.yellow); GL.Vertex3(-4, -4, -5); GL.Vertex3(-4, -2, -5); GL.Vertex3(-2, -4, -8); GL.End();
            GL.PopMatrix();
        });
        // A viewport of the game, and a clear inside it.
        c = NewCamera(true);
        var flat = new Material(Shader.Find("Unlit/Color")) { color = Color.red };
        Shot(o, "scene62", c, cam => {
            float w = cam.pixelWidth, h = cam.pixelHeight;
            GL.Viewport(new Rect(w * .5f, 0, w * .25f, h * .5f));
            GL.Clear(true, true, new Color(.2f, .4f, .6f));
            GL.PushMatrix();
            flat.SetPass(0);
            GL.LoadOrtho();
            GL.Begin(GL.QUADS); Quad(.25f, .25f, .5f, .5f); GL.End();
            GL.PopMatrix();
        });
        // Drawing into a render texture outside a camera.
        c = NewCamera(true);
        var rt = new RenderTexture(64, 64, 16) { filterMode = FilterMode.Point };
        Graphics.SetRenderTarget(rt);
        GL.Clear(true, true, new Color(.5f, .5f, .5f), 1f);
        GL.PushMatrix();
        flat.color = Color.green;
        flat.SetPass(0);
        GL.LoadOrtho();
        GL.Begin(GL.TRIANGLES); GL.Vertex3(.1f, .1f, 0); GL.Vertex3(.1f, .9f, 0); GL.Vertex3(.6f, .1f, 0); GL.End();
        GL.PopMatrix();
        o.Write("activeInside", RenderTexture.active == rt, Graphics.activeColorBuffer.GetNativeRenderBufferPtr() != System.IntPtr.Zero);
        Graphics.SetRenderTarget(null);
        var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
        screen.transform.position = new Vector3(0, 0, 3);
        screen.transform.localScale = new Vector3(2, 2, 1);
        screen.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = rt };
        o.Picture("scene63", c, 1280, 720);
        // Mirrored culling for a camera and for immediate drawing.
        c = NewCamera(false);
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = Four() };
        box.transform.position = new Vector3(0, 0, 4);
        box.transform.rotation = Quaternion.Euler(20, 30, 0);
        var oneSided = new Material(Shader.Find("Unlit/Color")) { color = Color.green };
        o.Write("flags", GL.invertCulling, GL.wireframe, GL.sRGBWrite);
        Shot(o, "scene64", c, cam => {
            GL.invertCulling = true;
            GL.PushMatrix();
            oneSided.SetPass(0);
            GL.LoadOrtho();
            // Clockwise is culled now, counterclockwise is drawn.
            GL.Begin(GL.QUADS); Quad(.05f, .05f, .2f, .2f); GL.End();
            GL.Begin(GL.QUADS); GL.Vertex3(.7f, .05f, 0); GL.Vertex3(.9f, .05f, 0); GL.Vertex3(.9f, .25f, 0); GL.Vertex3(.7f, .25f, 0); GL.End();
            GL.PopMatrix();
            GL.invertCulling = false;
        }, cam => GL.invertCulling = true);
        o.Write("inverted", GL.invertCulling);
        // Wireframe for a camera.
        c = NewCamera(false);
        var ball = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ball.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.white };
        ball.transform.position = new Vector3(0, 0, 3);
        ball.transform.rotation = Quaternion.Euler(20, 30, 0);
        Shot(o, "scene65", c, cam => {
            GL.wireframe = false;
            GL.PushMatrix();
            flat.color = Color.red;
            flat.SetPass(0);
            GL.LoadOrtho();
            GL.Begin(GL.QUADS); Quad(.05f, .05f, .2f, .2f); GL.End();
            GL.PopMatrix();
        }, cam => GL.wireframe = true);
        // A mesh drawn at once with the pass of a material.
        c = NewCamera(false);
        var carrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var mesh = carrier.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(carrier);
        Shot(o, "scene66", c, cam => {
            flat.color = Color.red;
            flat.SetPass(0);
            Graphics.DrawMeshNow(mesh, new Vector3(-2, 0, 6), Quaternion.Euler(20, 30, 0));
            Graphics.DrawMeshNow(mesh, new Vector3(0, 0, 6), Quaternion.Euler(0, 45, 20), 0);
            oneSided.SetPass(0);
            Graphics.DrawMeshNow(mesh, Matrix4x4.TRS(new Vector3(2, 0, 6), Quaternion.identity, new Vector3(1, 2, 1)));
            Graphics.DrawMeshNow(mesh, Matrix4x4.TRS(new Vector3(2, 2, 6), Quaternion.Euler(45, 0, 0), Vector3.one), 0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, 640, 0, 360);
            Graphics.DrawMeshNow(mesh, Matrix4x4.TRS(new Vector3(60, 60, 0), Quaternion.identity, new Vector3(40, 40, .5f)));
            GL.PopMatrix();
        });
        // One material with two colors in one frame, and both line forms over a clear of the depth only.
        c = NewCamera(false);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.gray };
        wall.transform.position = new Vector3(0, 0, 3);
        Shot(o, "scene67", c, cam => {
            GL.PushMatrix();
            GL.LoadOrtho();
            flat.color = Color.red; flat.SetPass(0);
            GL.Begin(GL.QUADS); Quad(.05f, .05f, .3f, .3f); GL.End();
            flat.color = Color.blue; flat.SetPass(0);
            GL.Begin(GL.QUADS); Quad(.65f, .05f, .3f, .3f); GL.End();
            GL.PopMatrix();
            GL.Clear(true, false, Color.white);
            flat.color = Color.green; flat.SetPass(0);
            GL.Begin(GL.QUADS); Quad(-.3f, -.3f, .6f, .6f, 8); GL.End();
        });
        yield break;
    }
}
