using System.Collections;
using UnityEngine;
using UnityEditor;
using Q = UnityEngine.QualitySettings;

public static class Residency {
    public static IEnumerator Run(Oracle o) {
        var cam = new GameObject().AddComponent<Camera>();
        cam.targetTexture = new RenderTexture(1280,720,24);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.transform.position = Vector3.forward;
        var mat = new Material(Shader.Find("Standard"));
        quad.GetComponent<Renderer>().sharedMaterial = mat;
        var light = new GameObject().AddComponent<Light>();
        light.type = LightType.Directional;
        foreach (int usage in new[]{25,100}) {
            Q.realtimeGICPUUsage = usage;
            DynamicGI.UpdateEnvironment();
            for (int i=0;i<20;i++) yield return null;
            o.Write("gi"+usage,Q.realtimeGICPUUsage,LightmapSettings.lightmaps.Length,DynamicGI.isConverged);
            o.Picture("gi"+usage,cam);
        }
        Q.streamingMipmapsActive = true;
        Texture.streamingTextureDiscardUnusedMips = true;
        Q.streamingMipmapsMaxLevelReduction = 4;
        const string path = "Assets/Cases/mips.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.mipmapEnabled = importer.streamingMipmaps = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        mat.mainTexture = t;
        mat.shader = Shader.Find("Unlit/Texture");
        t.filterMode = FilterMode.Point;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        foreach (int distance in new[]{1,2,3,4,8,16,64,0,-3,-4,-5,-1,-6,-2}) {
            if (distance>0) quad.transform.position = Vector3.forward*distance;
            if (distance==0) { quad.transform.position=Vector3.forward; Q.streamingMipmapsAddAllCameras=false; }
            if (distance==-3) { Q.streamingMipmapsRenderersPerFrame=0; Q.streamingMipmapsAddAllCameras=true; }
            if (distance==-4) { Q.streamingMipmapsMaxFileIORequests=0; Q.streamingMipmapsRenderersPerFrame=1; }
            if (distance==-5) Q.streamingMipmapsMaxFileIORequests=1;
            if (distance==-1) { Q.streamingMipmapsAddAllCameras=true; quad.transform.position=Vector3.forward; Q.streamingMipmapsMemoryBudget=1; }
            if (distance==-6) Q.streamingMipmapsMaxLevelReduction=2;
            if (distance==-2) Q.streamingMipmapsActive=false;
            for (int i=0;i<35;i++) yield return null;
            o.Write("mip"+distance,t.streamingMipmaps,t.calculatedMipmapLevel,t.desiredMipmapLevel,t.loadedMipmapLevel,(long)Texture.desiredTextureMemory-(long)Texture.nonStreamingTextureMemory,Q.streamingMipmapsRenderersPerFrame,Q.streamingMipmapsMaxFileIORequests);
            if (distance==1 || distance==-1) o.Picture(distance==1 ? "scene116" : "scene117",cam,1280,720);
        }
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.localScale=new Vector3(40,1,1);
        floor.transform.position=new Vector3(0,-.5f,5);
        Physics.SyncTransforms();
        foreach (int budget in new[]{0,1,4,5,8,64}) {
            Q.particleRaycastBudget=budget;
            var ps=new GameObject().AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var emission=ps.emission; emission.enabled=false;
            var main=ps.main; main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var collision=ps.collision; collision.enabled=true; collision.type=ParticleSystemCollisionType.World;
            collision.quality=ParticleSystemCollisionQuality.Medium; collision.bounce=1;
            ps.Play();
            for(int i=0;i<8;i++) ps.Emit(new ParticleSystem.EmitParams{position=new Vector3(i*2,.2f,5),velocity=Vector3.down*18,startSize=.1f,startLifetime=1},1);
            yield return null;
            yield return null;
            var particles=new ParticleSystem.Particle[8];
            int n=ps.GetParticles(particles), hits=0;
            for(int i=0;i<n;i++) if(particles[i].velocity.y>0) hits++;
            o.Write("hits"+budget,n,hits);
            Object.Destroy(ps.gameObject);
            yield return null;
        }
    }
}
