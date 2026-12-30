using System.Collections;
using UnityEngine;

public static class Primitives {
    public static IEnumerator Run(Oracle o) {
        var c = new GameObject().AddComponent<Camera>();
        c.enabled = false;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        var m = new Material(Shader.Find("Tests/Corners"));
        var p = new RenderParams(m) { camera = c, worldBounds = new Bounds(Vector3.forward * 4, Vector3.one) };
        const MeshTopology t = MeshTopology.Triangles;
        using var indices = new GraphicsBuffer(GraphicsBuffer.Target.Index, 6, 4);
        indices.SetData(new[]{0,2,1,1,2,3});
        using var args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 2, 16);
        args.SetData(new[]{0,0,0,0,3,1,0,0});
        using var indexed = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 2, 20);
        indexed.SetData(new[]{0,0,0,0,0,3,1,3,0,0});
        for (int i=82; i<=89; i++) {
            yield return null;
            void Now(Camera cam) {
                if(cam!=c) return;
                m.SetPass(0);
                if(i==82) Graphics.DrawProceduralNow(t,3);
                if(i==83) Graphics.DrawProceduralIndirectNow(t,indices,indexed,20);
            }
            if(i==84) Graphics.DrawProcedural(m,p.worldBounds,t,3,1,c);
            if(i==85) Graphics.DrawProceduralIndirect(m,p.worldBounds,t,indices,indexed,20,c);
            if(i==86) Graphics.RenderPrimitives(p,t,3);
            if(i==87) Graphics.RenderPrimitivesIndexed(p,t,indices,3,3);
            if(i==88) Graphics.RenderPrimitivesIndirect(p,t,args,1,1);
            if(i==89) Graphics.RenderPrimitivesIndexedIndirect(p,t,indices,indexed,1,1);
            Camera.onPostRender += Now;
            try { o.Picture("scene"+i,c,1280,720); }
            finally { Camera.onPostRender -= Now; }
        }
    }
}
