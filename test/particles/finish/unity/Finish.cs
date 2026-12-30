using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public static class Finish {
    public static IEnumerator Run(Oracle o) {
        var a=new List<float>();
        var mesh=new Mesh();
        mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.up+Vector3.right,Vector3.up,Vector3.right};
        mesh.triangles=new[]{0,1,2,3,4,5};
        foreach(float scale in new[]{.25f,1f,2f,0f}) {
            mesh.uv=new[]{Vector2.zero,Vector2.right*scale,Vector2.up*scale,Vector2.one*scale,Vector2.up*scale,Vector2.right*scale};
            mesh.RecalculateUVDistributionMetric(0);
            a.Add(mesh.GetUVDistributionMetric(0));
        }
        mesh.uv2=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one,Vector2.up,Vector2.right};
        mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.zero,Vector3.right*3,Vector3.up*2};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.zero,Vector2.right*2,Vector2.up*2};
        foreach(float threshold in new[]{0f,.5f,.6f,1.1f,2.1f,5f}) {
            mesh.RecalculateUVDistributionMetrics(threshold);
            for(int i=0;i<3;i++) a.Add(mesh.GetUVDistributionMetric(i));
        }
        o.Write("distribution",a.ToArray());a.Clear();
        foreach(float length in new[]{.08f,.09f,.1f,.11f,.125f,.13f,1f,11f,11.4f,11.5f,12f}) {
            foreach(float scale in new[]{.001f,1f,100f,1000f}) {
                mesh.vertices=new[]{Vector3.zero,Vector3.right*length,Vector3.up,Vector3.zero,Vector3.right*length,Vector3.up};
                mesh.uv=new[]{Vector2.zero,Vector2.right*scale,Vector2.up,Vector2.zero,Vector2.right*scale,Vector2.up};
                mesh.RecalculateUVDistributionMetric(0);a.Add(mesh.GetUVDistributionMetric(0));
            }
        }
        o.Write("weights",a.ToArray());a.Clear();
        mesh=new Mesh();
        var cam=new GameObject("Camera").AddComponent<Camera>();
        cam.transform.position=new Vector3(0,0,-6);
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
        var p=new GameObject("Probe").AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=p.main;main.startSpeed=0;main.startLifetime=10;main.startSize=1;
        var shape=p.shape;shape.enabled=false;
        var em=p.emission;em.enabled=false;
        var r=p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=r.trailMaterial=new Material(Shader.Find("Sprites/Default"));
        var particles=new ParticleSystem.Particle[4];
        var gravity=Physics.gravity;Physics.gravity=new Vector3(4,-2,1);
        main.gravityModifier=1;
        foreach(var source in new[]{ParticleSystemGravitySource.Physics3D,ParticleSystemGravitySource.Physics2D}) {
            main.gravitySource=source;p.Clear();p.Emit(1);p.Simulate(.25f,false,false,false);
            p.GetParticles(particles);var v=particles[0].velocity;
            a.AddRange(new[]{v.x,v.y,v.z});
        }
        o.Write("sources",a.ToArray());a.Clear();Physics.gravity=gravity;main.gravityModifier=0;
        var box=new GameObject("Floor").AddComponent<BoxCollider>();
        box.transform.position=Vector3.down*.5f;box.size=new Vector3(1,1,1);
        Physics.SyncTransforms();
        var c=p.collision;c.enabled=true;c.type=ParticleSystemCollisionType.World;c.bounce=1;c.radiusScale=.1f;
        foreach(var mode in new[]{ParticleSystemCollisionMode.Collision3D,ParticleSystemCollisionMode.Collision2D})
        foreach(var quality in new[]{ParticleSystemCollisionQuality.High,ParticleSystemCollisionQuality.Low,ParticleSystemCollisionQuality.Medium})
        foreach(float size in new[]{.1f,5f})
        foreach(int cap in new[]{0,1,256}) {
            c.enabled=false;c.enabled=true;c.mode=mode;c.quality=quality;c.voxelSize=size;c.maxCollisionShapes=cap;
            p.Clear();
            foreach(float x in new[]{0f,.75f}) {
                p.Emit(new ParticleSystem.EmitParams{position=new Vector3(x,.3f,0),velocity=Vector3.down*4},1);
                p.Simulate(.1f,false,false,false);
                p.GetParticles(particles);a.Add(particles[p.particleCount-1].velocity.y);
            }
        }
        o.Write("contacts",a.ToArray());a.Clear();c.enabled=false;
        c.enabled=true;c.mode=ParticleSystemCollisionMode.Collision3D;c.maxCollisionShapes=256;
        foreach(var quality in new[]{ParticleSystemCollisionQuality.High,ParticleSystemCollisionQuality.Low,ParticleSystemCollisionQuality.Medium})
        foreach(float size in new[]{.1f,5f}) {
            c.quality=quality;c.voxelSize=size;p.Clear();
            foreach(float x in new[]{0f,.75f}) {
                p.Emit(new ParticleSystem.EmitParams{position=new Vector3(x,.3f,0),velocity=Vector3.down*4},1);
                for(int j=0;j<10;j++)p.Simulate(.01f,false,false,false);
                p.GetParticles(particles);a.Add(particles[p.particleCount-1].velocity.y);
            }
        }
        o.Write("cache",a.ToArray());a.Clear();c.enabled=false;
        box.gameObject.isStatic=true;Physics.SyncTransforms();c.enabled=true;
        foreach(var quality in new[]{ParticleSystemCollisionQuality.High,ParticleSystemCollisionQuality.Low,ParticleSystemCollisionQuality.Medium})
        foreach(float size in new[]{.1f,1f,5f}) {
            c.quality=quality;c.voxelSize=size;c.enableDynamicColliders=false;
            var fresh=Object.Instantiate(p);
            fresh.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var fc=fresh.collision;fc.enabled=true;fc.mode=ParticleSystemCollisionMode.Collision3D;fc.maxCollisionShapes=256;fc.quality=quality;fc.voxelSize=size;
            fresh.Play(false);
            foreach(float x in new[]{.2f,.75f})fresh.Emit(new ParticleSystem.EmitParams{position=new Vector3(x,1.3f,.1f),velocity=Vector3.down*4},50);
            var many=new ParticleSystem.Particle[100];
            for(int i=0;i<24;i++) {
                yield return null;
                fresh.GetParticles(many);int up=0;foreach(var q in many)if(q.velocity.y>0)up++;a.Add(up);
            }
            Object.DestroyImmediate(fresh.gameObject);
        }
        o.Write("dense",a.ToArray());a.Clear();c.enabled=false;
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.Clear();p.Emit(1);
        for(int i=0;i<6;i++) {
            if(i==1)p.AllocateAxisOfRotationAttribute();
            if(i==2)p.AllocateMeshIndexAttribute();
            if(i==3)p.AllocateCustomDataAttribute(ParticleSystemCustomData.Custom1);
            if(i==4)ParticleSystem.SetMaximumPreMappedBufferCounts(2,2);
            if(i==5)ParticleSystem.ResetPreMappedBufferMemory();
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            a.Add(mesh.vertexCount);foreach(var v in mesh.vertices)a.AddRange(new[]{v.x,v.y,v.z});
            o.Picture("buffer"+i,cam,128,128);
        }
        o.Write("attributes",a.ToArray());a.Clear();
        foreach(var mode in new[]{ParticleSystemRenderMode.Billboard,ParticleSystemRenderMode.Mesh}) {
            r.renderMode=mode;
            if(mode==ParticleSystemRenderMode.Mesh)r.mesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            foreach(bool on in new[]{false,true}) {
                r.enableGPUInstancing=on;a.Add(r.supportsMeshInstancing?1:0);
                o.Picture(mode.ToString()+on,cam,128,128);
            }
        }
        foreach(string shader in new[]{"Particles/Standard Unlit","Particles/Standard Surface","Standard"}) {
            r.sharedMaterial=new Material(Shader.Find(shader)){enableInstancing=true};
            foreach(bool on in new[]{false,true}) {
                r.enableGPUInstancing=on;
                yield return null;
                a.Add(r.supportsMeshInstancing?1:0);
            }
        }
        r.sharedMaterial=new Material(Shader.Find("Particles/Standard Unlit"));
        foreach(var mode in new[]{ParticleSystemRenderMode.Billboard,ParticleSystemRenderMode.Mesh}) {
            r.renderMode=mode;
            foreach(bool on in new[]{false,true}) {
                r.enableGPUInstancing=on;
                a.Add(r.supportsMeshInstancing?1:0);
            }
        }
        r.sharedMaterial=r.trailMaterial=new Material(Shader.Find("Sprites/Default"));
        o.Write("instancing",a.ToArray());a.Clear();
        r.renderMode=ParticleSystemRenderMode.Stretch;
        p.Clear();p.Emit(new ParticleSystem.EmitParams{velocity=Vector3.right},1);
        r.velocityScale=1;r.lengthScale=1;
        r.renderMode=ParticleSystemRenderMode.Billboard;
        cam.orthographic=true;cam.orthographicSize=2;cam.transform.position=Vector3.back*5;
        p.Clear();p.Emit(new ParticleSystem.EmitParams{startColor=Color.red},1);
        var other=Object.Instantiate(p);other.transform.position=Vector3.forward*.2f;
        other.Clear();other.Emit(new ParticleSystem.EmitParams{startColor=Color.green},1);
        foreach(float bias in new[]{-1f,1f}) {
            r.sortingFudge=bias;o.Picture(bias<0?"near":"far",cam,1280,720);
        }
        Object.DestroyImmediate(other.gameObject);
        var tr=p.trails;tr.enabled=true;tr.mode=ParticleSystemTrailMode.Ribbon;
        p.Clear();
        for(int i=0;i<4;i++){p.Emit(new ParticleSystem.EmitParams{position=Vector3.right*i},1);p.Simulate(.1f,false,false,false);}
        foreach(bool split in new[]{false,true})
        foreach(bool on in new[]{false,true}) {
            tr.splitSubEmitterRibbons=split;tr.generateLightingData=on;
            p.Simulate(.01f,false,false,false);
            mesh=new Mesh();
            tr.shadowBias=on?.8f:0;r.shadowBias=on?.8f:0;r.sortingFudge=on?10:0;
            r.BakeTrailsMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            a.AddRange(new float[]{mesh.vertexCount,mesh.normals.Length,mesh.tangents.Length});
            if(mesh.normals.Length>0){var n=mesh.normals[0];var t=mesh.tangents[0];a.AddRange(new[]{n.x,n.y,n.z,t.x,t.y,t.z,t.w});}
            if(!split)o.Picture("trail"+on,cam,128,128);
        }
        o.Write("lighting",a.ToArray());a.Clear();
        tr.enabled=false;p.Clear();
        var child=Object.Instantiate(p,p.transform);
        var ce=child.emission;ce.enabled=true;ce.rateOverTime=20; var cm=child.main;cm.startSpeed=1;cm.simulationSpace=ParticleSystemSimulationSpace.World;
        var sub=p.subEmitters;sub.enabled=true;
        sub.AddSubEmitter(child,ParticleSystemSubEmitterType.Birth,ParticleSystemSubEmitterProperties.InheritNothing);
        var cr=child.GetComponent<ParticleSystemRenderer>();
        var trail=child.trails;trail.enabled=true;trail.mode=ParticleSystemTrailMode.Ribbon;
        foreach(bool split in new[]{false,true}) {
            trail.splitSubEmitterRibbons=split;trail.generateLightingData=false;
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);p.Play(false);
            foreach(float y in new[]{-1f,1f})p.Emit(new ParticleSystem.EmitParams{position=new Vector3(-1,y,0),velocity=Vector3.right*5},1);
            for(int step=0;step<20;step++)p.Simulate(.01f,true,false,false);
            int n=child.particleCount;
            child.Simulate(.01f,false,false,false);
            mesh=new Mesh();cr.BakeTrailsMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            a.Add(n);a.Add(mesh.vertexCount);a.Add(mesh.triangles.Length);
            o.Picture("groups"+split,cam,1280,720);
            var kids=new ParticleSystem.Particle[16];child.GetParticles(kids);
            var xs=new List<float>();for(int i=0;i<n;i++)xs.Add(kids[i].position.x);
            a.AddRange(xs);
        }
        o.Write("groups",a.ToArray());a.Clear();
        Object.DestroyImmediate(child.gameObject);
        r.sortingFudge=0;r.renderMode=ParticleSystemRenderMode.Stretch;p.Clear();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);p.Emit(new ParticleSystem.EmitParams{velocity=Vector3.right},1);
        foreach(float scale in new[]{0f,1f}) {
            r.cameraVelocityScale=scale;
            cam.transform.position=Vector3.back*5-Vector3.up/60;
            cam.Render();
            cam.transform.position=Vector3.back*5;
            yield return null;
            a.Add(cam.velocity.y);
            o.Picture(scale==0?"still":"moving",cam,1280,720);
        }
        o.Write("velocity",a.ToArray());
        r.renderMode=ParticleSystemRenderMode.Mesh;
        r.mesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        r.sharedMaterial=new Material(Shader.Find("Particles/Standard Unlit")){enableInstancing=true};
        p.Clear();
        foreach(float x in new[]{-1f,1f})p.Emit(new ParticleSystem.EmitParams{position=Vector3.right*x},1);
        foreach(bool on in new[]{false,true}) {
            r.enableGPUInstancing=on;
            o.Picture(on?"instanced":"ordinary",cam,1280,720);
        }
        var light=new GameObject("Sun").AddComponent<Light>();
        light.type=LightType.Directional;light.shadows=LightShadows.Hard;
        light.transform.rotation=Quaternion.Euler(0,35,0);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=Vector3.forward*2;wall.transform.localScale=new Vector3(10,6,.1f);
        wall.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Standard"));
        r.renderMode=ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        r.sharedMaterial=r.trailMaterial=new Material(Shader.Find("Particles/Standard Surface"));
        QualitySettings.shadows=ShadowQuality.All;
        p.Clear();p.Emit(1);
        foreach(bool ribbon in new[]{false,true}) {
            if(ribbon) {
                tr.enabled=true;tr.splitSubEmitterRibbons=false;tr.generateLightingData=true;tr.sizeAffectsWidth=false;main.startSize=.03f;
                r.trailMaterial=new Material(Shader.Find("Particles/Standard Surface"));
                p.Clear();
                for(int i=0;i<4;i++){p.Emit(new ParticleSystem.EmitParams{position=Vector3.up*(i-1.5f)},1);p.Simulate(.01f,false,false,false);}
            }
            foreach(float bias in new[]{0f,.25f,.5f,1f}) {
                r.shadowBias=ribbon?0:bias;tr.shadowBias=ribbon?bias:0;
                o.Picture((ribbon?"shadowTrail":"shadow")+bias,cam,320,180);
            }
        }
    }
}
