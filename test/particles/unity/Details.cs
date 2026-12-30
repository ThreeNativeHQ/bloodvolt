using UnityEngine;
using System.Collections.Generic;

static class Details {
    public static void Sample(Oracle o,Camera cam) {
        var g=new GameObject("Detail");
        var p=g.AddComponent<ParticleSystem>();
        void Reset(){p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);}
        Reset();
        var m=p.main;m.startSpeed=0;m.startLifetime=2;m.startSize=.5f;m.startColor=new Color(1,1,0);
        var shape=p.shape;shape.enabled=false;
        var em=p.emission;em.enabled=false;
        var r=g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=r.trailMaterial=new Material(Shader.Find("Unlit/Color"));
        var tr=p.trails;
        tr.enabled=true;tr.minVertexDistance=.001f;tr.lifetime=.5f;tr.widthOverTrail=1;
        var mesh=new Mesh();
        var data=new List<float>();
        void Trail(){
            r.BakeTrailsMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            data.Add(mesh.vertexCount);data.Add(mesh.vertexCount==0?0:mesh.bounds.size.y);
            if(mesh.vertexCount==0)return;
            var c=mesh.colors32[0];
            data.AddRange(new[]{(float)c.r,c.g,c.b,c.a});
        }
        for(int i=0;i<6;i++){
            Reset();
            tr.ratio=i==0?0:1;
            tr.dieWithParticles=i!=5;
            tr.inheritParticleColor=i!=2;
            tr.sizeAffectsWidth=i!=2;
            tr.sizeAffectsLifetime=i==3;
            tr.widthOverTrailMultiplier=i==1?.5f:1;
            tr.lifetimeMultiplier=.125f;
            tr.colorOverLifetime=i==2?Color.cyan:Color.white;
            tr.colorOverTrail=i==2?Color.magenta:Color.white;
            p.Emit(new ParticleSystem.EmitParams{velocity=Vector3.right},1);
            for(int k=0;k<24;k++)p.Simulate(1f/64,false,false,false);
            Trail();
            if(i>=4){
                for(int k=0;k<105;k++)p.Simulate(1f/64,false,false,false);
                Trail();
            }
        }
        o.Write("trailDetails",data.ToArray());
        Reset();tr.enabled=false;
        data.Clear();m.startSize=1;m.startColor=Color.white;
        var a=new ParticleSystem.Particle[16];
        void Read(){
            int n=p.GetParticles(a);
            data.Add(n);
            for(int i=0;i<n;i++)data.AddRange(new[]{a[i].position.x,a[i].remainingLifetime});
        }
        m.maxParticles=3;m.startLifetime=.25f;
        foreach(var mode in new[]{ParticleSystemRingBufferMode.PauseUntilReplaced,ParticleSystemRingBufferMode.LoopUntilReplaced}){
            Reset();m.ringBufferMode=mode;m.ringBufferLoopRange=new Vector2(.25f,.75f);
            for(int i=1;i<=5;i++){
                p.Emit(new ParticleSystem.EmitParams {position=Vector3.right*i,velocity=Vector3.right},1);
                p.Simulate(.125f,false,false,false);Read();
            }
        }
        o.Write("ring",data.ToArray());
        Reset();m.ringBufferMode=ParticleSystemRingBufferMode.Disabled;
        m.maxParticles=100;m.startLifetime=2;
        data.Clear();
        em.enabled=true;em.rateOverTime=0;em.rateOverDistance=2;
        p.Simulate(.01f,false,true,false);
        for(int i=1;i<=4;i++){
            if(i==3)em.rateOverDistanceMultiplier=4;
            g.transform.position=Vector3.right*i;
            p.Simulate(.01f,false,false,false);Read();
        }
        o.Write("travel",data.ToArray());
        Reset();em.enabled=false;
        var tex=new Texture2D(2,1,TextureFormat.RGBA32,false,true);
        tex.SetPixels32(new[]{new Color32(255,0,0,64),new Color32(0,255,0,255)});
        tex.Apply();
        shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Mesh;
        var src=new Mesh();
        src.vertices=new[]{Vector3.left,Vector3.up,Vector3.right};
        src.normals=new[]{Vector3.forward,Vector3.forward,Vector3.forward};
        src.uv=new[]{new Vector2(.25f,.5f),new Vector2(.5f,.5f),new Vector2(.75f,.5f)};
        src.uv2=new[]{new Vector2(.75f,.5f),new Vector2(.25f,.5f),new Vector2(.75f,.5f)};
        src.triangles=new[]{0,1,2};
        shape.mesh=src;shape.meshShapeType=ParticleSystemMeshShapeType.Vertex;
        shape.meshSpawnMode=ParticleSystemShapeMultiModeValue.BurstSpread;
        shape.texture=tex;
        data.Clear();
        for(int i=0;i<5;i++){
            p.Clear();
            shape.textureColorAffectsParticles=i!=1;
            shape.textureAlphaAffectsParticles=i!=2;
            shape.textureBilinearFiltering=i==3;
            shape.textureUVChannel=i==2?1:0;
            shape.textureClipThreshold=i==4?.5f:0;
            shape.textureClipChannel=ParticleSystemShapeTextureChannel.Green;
            p.Emit(3);
            int n=p.GetParticles(a);data.Add(n);
            for(int j=0;j<n;j++){
                var c=a[j].startColor;
                data.AddRange(new[]{a[j].position.x,(float)c.r,c.g,c.b,c.a});
            }
        }
        o.Write("shapePixels",data.ToArray());
    }
}
