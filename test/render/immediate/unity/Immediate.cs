using System.Collections;
using UnityEngine;
public static class Immediate {
    public static IEnumerator Run(Oracle o) {
        o.Write("modes",GL.LINES,GL.LINE_STRIP,GL.TRIANGLES,GL.TRIANGLE_STRIP,GL.QUADS);
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        var m=new Material(Shader.Find("Unlit/Color")) { color=Color.red };
        Camera.CameraCallback draw=cam=>{
            if(cam!=c)return;
            GL.PushMatrix();
            GL.LoadOrtho();
            o.Write("pass",m.SetPass(0));
            GL.Begin(GL.QUADS);
            GL.Vertex3(.1f,.2f,0);
            GL.Vertex(new Vector3(.1f,.8f,0));
            GL.Vertex3(.4f,.8f,0);
            GL.Vertex3(.4f,.2f,0);
            GL.End();
            GL.MultMatrix(Matrix4x4.Translate(Vector3.right*.5f));
            GL.Begin(GL.TRIANGLES);
            GL.Vertex3(.1f,.2f,0);
            GL.Vertex3(.1f,.8f,0);
            GL.Vertex3(.4f,.2f,0);
            GL.End();
            GL.PopMatrix();
        };
        Camera.onPostRender+=draw;
        try { o.Picture("scene36",c); }
        finally { Camera.onPostRender-=draw; }
        yield break;
    }
}
