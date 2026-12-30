using System.Collections;
using UnityEngine;

public static class QualityDraw {
    public static IEnumerator Run(Oracle o) {
        var c = new GameObject().AddComponent<Camera>();
        c.enabled = false;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.orthographic = true;
        c.orthographicSize = 1;
        var sky = RenderSettings.skybox;
        var cube = new Cubemap(4,TextureFormat.RGBAHalf,false);
        for(int face=0;face<6;face++)
        for(int y=0;y<4;y++)
        for(int x=0;x<4;x++) cube.SetPixel((CubemapFace)face,x,y,Color.green);
        cube.Apply();
        var background = new Material(Shader.Find("Skybox/Cubemap"));
        background.SetTexture("_Tex",cube);
        RenderSettings.skybox = background;
        var source = new GameObject().AddComponent<Camera>();
        source.backgroundColor = new Color(.25f,.5f,.75f);
        source.enabled = false;
        var m = new Material(Shader.Find("Hidden/Internal-Colored"));
        Camera.CameraCallback post = cam => {
            if (cam != c) return;
            GL.ClearWithSkybox(true,source);
            GL.PushMatrix();
            GL.LoadOrtho();
            var old = GL.sRGBWrite;
            for(int i=0;i<2;i++) {
                GL.sRGBWrite = i==1;
                m.SetPass(0);
                GL.Begin(GL.QUADS);
                GL.Color(new Color(.5f,.25f,.125f));
                float x=.1f+.5f*i;
                GL.Vertex3(x,.1f,0); GL.Vertex3(x,.9f,0); GL.Vertex3(x+.3f,.9f,0); GL.Vertex3(x+.3f,.1f,0);
                GL.End();
            }
            GL.sRGBWrite = old;
            GL.PopMatrix();
        };
        Camera.onPostRender += post;
        try { o.Picture("scene77",c,1280,720); }
        finally { Camera.onPostRender -= post; RenderSettings.skybox = sky; }
        var r = new GameObject().AddComponent<SkinnedMeshRenderer>();
        var mesh = new Mesh { vertices=new[]{Vector3.zero,Vector3.up,Vector3.right}, triangles=new[]{0,1,2} };
        var w = new BoneWeight { weight0=.75f,weight1=.25f,boneIndex1=1 };
        mesh.bindposes = new[]{Matrix4x4.identity,Matrix4x4.identity};
        mesh.boneWeights = new[]{w,w,w};
        r.sharedMesh = mesh;
        r.bones = new[]{new GameObject().transform,new GameObject().transform};
        r.bones[1].position = Vector3.right*4;
        var baked = new Mesh();
        var saved = QualitySettings.skinWeights;
        foreach(var limit in new[]{SkinWeights.OneBone,SkinWeights.TwoBones}) {
            QualitySettings.skinWeights = limit;
            r.BakeMesh(baked);
            o.Write(limit.ToString(),baked.vertices[0]);
        }
        QualitySettings.skinWeights = saved;
        yield break;
    }
}
