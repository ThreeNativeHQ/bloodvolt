using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// The geometry that the renderer builds, read with BakeMesh.
public static class Draw {
    public static IEnumerator Run(Oracle o) {
        var p=new GameObject("Draw").AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.useAutoRandomSeed=false; p.randomSeed=42;
        var main=p.main; main.startLifetime=10; main.startSpeed=0; main.startSize=1; main.maxParticles=100;
        var shape=p.shape; shape.enabled=false;
        var em=p.emission; em.enabled=false;
        var r=p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=new Material(Shader.Find("Unlit/Color"));
        var cam=new GameObject("Eye").AddComponent<Camera>();
        cam.transform.position=new Vector3(1,2,-6); cam.transform.rotation=Quaternion.Euler(10,-15,25);
        cam.aspect=16f/9f; cam.fieldOfView=60;
        var data=new List<float>();
        void V(Vector3 v){data.Add(v.x);data.Add(v.y);data.Add(v.z);}
        var mesh=new Mesh();
        void Bake() {
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            data.Add(mesh.vertexCount);
            foreach(var v in mesh.vertices) V(v);
            foreach(var u in mesh.uv) { data.Add(u.x); data.Add(u.y); }
        }
        void One(float size,Vector3 position) {
            p.Clear();
            main.startSize=size;
            p.Emit(new ParticleSystem.EmitParams{position=position,velocity=new Vector3(1,2,.5f),rotation=30},1);
        }
        // The size is limited by the height of the view.
        foreach(var ortho in new[]{false,true}) {
            cam.orthographic=ortho; cam.orthographicSize=4;
            r.maxParticleSize=.5f; One(10,new Vector3(.5f,.5f,0)); Bake();
            r.maxParticleSize=.1f; One(10,new Vector3(.5f,.5f,0)); Bake();
            r.maxParticleSize=.1f; One(10,new Vector3(.5f,.5f,6)); Bake();
            r.minParticleSize=.05f; r.maxParticleSize=.5f; One(.01f,new Vector3(.5f,.5f,0)); Bake();
            r.minParticleSize=0; r.maxParticleSize=10;
        }
        cam.orthographic=false; cam.aspect=.5f;
        r.maxParticleSize=.5f; One(10,new Vector3(.5f,.5f,0)); Bake();
        r.maxParticleSize=10; cam.aspect=16f/9f;
        o.Write("sizeLimits",data.ToArray()); data.Clear();
        p.transform.rotation=Quaternion.Euler(20,30,40);
        foreach(var align in new[]{ParticleSystemRenderSpace.View,ParticleSystemRenderSpace.World,ParticleSystemRenderSpace.Local,ParticleSystemRenderSpace.Facing,ParticleSystemRenderSpace.Velocity}) {
            r.alignment=align; One(1,new Vector3(.5f,.5f,0)); Bake();
        }
        r.alignment=ParticleSystemRenderSpace.View;
        p.transform.rotation=Quaternion.identity;
        o.Write("alignment",data.ToArray()); data.Clear();
        r.allowRoll=false; One(1,new Vector3(.5f,.5f,0)); Bake();
        r.alignment=ParticleSystemRenderSpace.Facing; Bake();
        r.alignment=ParticleSystemRenderSpace.View; r.allowRoll=true;
        o.Write("roll",data.ToArray()); data.Clear();
        foreach(var flip in new[]{new Vector3(1,0,0),new Vector3(0,1,0),new Vector3(0,0,1)}) {
            r.flip=flip; One(1,new Vector3(.5f,.5f,0)); Bake();
        }
        r.flip=new Vector3(.5f,0,0);
        // Ten seeds of 4,000: the share of all of them.
        main.startSize=1; main.maxParticles=4000;
        int flipped=0;
        for(uint seed=0;seed<10;seed++) {
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.randomSeed=42+seed;
            p.Emit(new ParticleSystem.EmitParams{position=Vector3.zero},4000);
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            var uvs=mesh.uv; var vs=mesh.vertices;
            for(int i=0;i<4000;i++) if(Vector3.Dot(vs[i*4+1]-vs[i*4],cam.transform.right)*(uvs[i*4+1].x-uvs[i*4].x)<0) flipped++;
        }
        data.Add(flipped);
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.randomSeed=42;
        r.flip=Vector3.zero;
        o.Write("flip",data.ToArray()); data.Clear();
        r.renderMode=ParticleSystemRenderMode.Stretch; r.lengthScale=2; r.velocityScale=.25f;
        One(1,new Vector3(.5f,.5f,0)); Bake();
        r.rotateWithStretchDirection=false; Bake();
        r.rotateWithStretchDirection=true; r.freeformStretching=true; Bake();
        r.rotateWithStretchDirection=false; Bake();
        r.freeformStretching=false; r.rotateWithStretchDirection=true;
        o.Write("stretch",data.ToArray()); data.Clear();
        r.lengthScale=1; r.velocityScale=0;
        foreach(bool angled in new[]{true,false}) {
            if(!angled) { cam.transform.position=Vector3.back*5; cam.transform.rotation=Quaternion.identity; }
            foreach(var velocity in new[]{new Vector3(1,2,.5f),Vector3.right,new Vector3(1,1,0),new Vector3(3,4,0),new Vector3(1,0,1),new Vector3(1,2,3)}) {
                p.Clear(); p.Emit(new ParticleSystem.EmitParams{position=Vector3.zero,velocity=velocity},1); Bake();
            }
        }
        o.Write("stretchBasis",data.ToArray()); data.Clear();
        cam.transform.position=new Vector3(1,2,-6); cam.transform.rotation=Quaternion.Euler(10,-15,25);
        r.renderMode=ParticleSystemRenderMode.Billboard;
        var streams=new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,ParticleSystemVertexStream.UV};
        r.SetActiveVertexStreams(streams);
        foreach(var n in new[]{1f,.5f,0f}) {
            r.normalDirection=n; One(1,new Vector3(.5f,.5f,0));
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            foreach(var v in mesh.normals) V(v);
        }
        r.normalDirection=1;
        o.Write("normals",data.ToArray()); data.Clear();
        r.renderMode=ParticleSystemRenderMode.Billboard;
        data.Add(r.applyActiveColorSpace?1:0); data.Add(r.enableGPUInstancing?1:0); data.Add(r.supportsMeshInstancing?1:0);
        data.Add(r.sortingFudge); data.Add(r.maxParticleSize); data.Add(r.minParticleSize); data.Add(r.normalDirection); data.Add(r.shadowBias); data.Add((int)r.alignment); data.Add(r.allowRoll?1:0);
        o.Write("rendererValues",data.ToArray()); data.Clear();
        cam.transform.position=Vector3.back*5; cam.transform.rotation=Quaternion.identity;
        cam.orthographic=true; cam.orthographicSize=2; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Color.black;
        r.sharedMaterial=new Material(Shader.Find("Sprites/Default"));
        r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
        p.Clear(); p.Emit(new ParticleSystem.EmitParams{startColor=new Color32(128,64,192,255)},1);
        foreach(bool active in new[]{true,false}) {
            r.applyActiveColorSpace=active; r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            foreach(var color in mesh.colors32){data.Add(color.r);data.Add(color.g);data.Add(color.b);data.Add(color.a);}
            o.Picture(active?"activeSpace":"rawSpace",cam,1280,720);
        }
        o.Write("activeColor",data.ToArray()); data.Clear();
        p.Clear(); p.Emit(new ParticleSystem.EmitParams{startColor=Color.red},1);
        foreach(var mask in new[]{SpriteMaskInteraction.VisibleInsideMask,SpriteMaskInteraction.VisibleOutsideMask}) {
            r.maskInteraction=mask;
            o.Picture(mask==SpriteMaskInteraction.VisibleInsideMask?"insideMask":"outsideMask",cam,1280,720);
        }
        Object.Destroy(p.gameObject);

        // Trails: how the texture lies on them, and ribbons between particles.
        p=new GameObject("Tails").AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.useAutoRandomSeed=false; p.randomSeed=42;
        main=p.main; main.startLifetime=10; main.startSpeed=0; main.startSize=.5f;
        shape=p.shape; shape.enabled=false; em=p.emission; em.enabled=false;
        r=p.GetComponent<ParticleSystemRenderer>();
        cam.transform.position=new Vector3(0,0,-8); cam.transform.rotation=Quaternion.identity;
        var trail=p.trails; trail.enabled=true; trail.lifetime=1; trail.minVertexDistance=0; trail.dieWithParticles=true;
        var force=p.forceOverLifetime;
        void Strip() {
            r.BakeTrailsMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            data.Add(mesh.vertexCount);
            foreach(var v in mesh.vertices) V(v);
            foreach(var u in mesh.uv) { data.Add(u.x); data.Add(u.y); }
        }
        void Fly() {
            p.Clear();
            p.Emit(new ParticleSystem.EmitParams{position=new Vector3(-1,0,0),velocity=new Vector3(8,4,0)},1);
            force.enabled=true; force.space=ParticleSystemSimulationSpace.Local; force.x=-32; force.y=-16; force.z=0;
            for(int i=0;i<6;i++) p.Simulate(i<3?1f/32:1f/64,false,false,false);
            force.enabled=false;
        }
        foreach(var mode in new[]{ParticleSystemTrailTextureMode.Stretch,ParticleSystemTrailTextureMode.Tile,ParticleSystemTrailTextureMode.DistributePerSegment,ParticleSystemTrailTextureMode.RepeatPerSegment,ParticleSystemTrailTextureMode.Static}) {
            trail.textureMode=mode; Fly(); Strip();
        }
        trail.textureMode=ParticleSystemTrailTextureMode.Tile; trail.textureScale=new Vector2(2,.5f); Fly(); Strip();
        trail.textureMode=ParticleSystemTrailTextureMode.Stretch; trail.textureScale=Vector2.one;
        o.Write("trailTexture",data.ToArray()); data.Clear();
        foreach(var world in new[]{false,true}) {
            trail.worldSpace=world; p.transform.position=Vector3.zero;
            p.Clear(); p.Emit(new ParticleSystem.EmitParams{velocity=new Vector3(0,4,0)},1);
            // One substep for each call, so the world points stay on one line.
            for(int i=0;i<4;i++) { p.transform.position=new Vector3((i+1)*.5f,0,0); p.Simulate(1f/64,false,false,false); }
            Strip();
        }
        trail.worldSpace=false; p.transform.position=Vector3.zero;
        o.Write("trailSpace",data.ToArray()); data.Clear();
        trail.mode=ParticleSystemTrailMode.Ribbon;
        // Uneven places on one line through the emitter.
        var line=new[]{-3f,-2.7f,-2.2f,-1.7f,-1.3f,-1f};
        foreach(var n in new[]{1,2,3}) {
            trail.ribbonCount=n; p.Clear();
            foreach(var x in line) { p.Emit(new ParticleSystem.EmitParams{position=new Vector3(x,x*.5f,0),velocity=Vector3.zero},1); p.Simulate(1f/32,false,false,false); }
            Strip();
        }
        trail.ribbonCount=1; trail.attachRibbonsToTransform=true; p.transform.position=new Vector3(0,-1,0); p.Simulate(1f/32,false,false,false); Strip();
        o.Write("ribbons",data.ToArray()); data.Clear();
        // A zigzag with alternating segment lengths.
        trail.attachRibbonsToTransform=false; p.transform.position=Vector3.zero; p.Clear();
        for(int i=0;i<6;i++) { p.Emit(new ParticleSystem.EmitParams{position=new Vector3(i*.5f-1,(i%2)*.5f+i*.1f,0),velocity=Vector3.zero},1); p.Simulate(1f/32,false,false,false); }
        Strip();
        o.Write("ribbonBend",data.ToArray()); data.Clear();
        foreach(float size in new[]{.25f,.5f,1f}) {
            main.startSize=size; p.Clear();
            foreach(var point in new[]{Vector3.zero,Vector3.right,new Vector3(1.5f,.5f,0)}) {
                p.Emit(new ParticleSystem.EmitParams{position=point},1);
                p.Simulate(1f/32,false,false,false);
            }
            Strip();
        }
        o.Write("turns",data.ToArray()); data.Clear();
        p.Clear(); trail.mode=ParticleSystemTrailMode.PerParticle;
        main.startSize=.5f;
        p.Emit(new ParticleSystem.EmitParams{velocity=new Vector3(8,4,0)},1);
        force.enabled=true; force.y=-64; force.x=0;
        for(int i=0;i<6;i++) p.Simulate(1f/64,false,false,false);
        Strip(); force.enabled=false;
        o.Write("trailBend",data.ToArray()); data.Clear();
        trail.enabled=false;
        var vmod=p.velocityOverLifetime; vmod.enabled=true;
        var particles=new ParticleSystem.Particle[2];
        foreach(float speed in new[]{.25f,.5f,1f,1.5f,2f,.125f,.375f,.625f,.75f,.875f,1.25f,3f}) {
            p.Clear(); vmod.orbitalY=speed;
            p.Emit(new ParticleSystem.EmitParams{position=Vector3.right},1);
            p.Emit(new ParticleSystem.EmitParams{position=Vector3.up},1);
            p.Simulate(1f/64,false,false,false); p.GetParticles(particles);
            V(particles[0].position);V(particles[1].position);
        }
        o.Write("turnRates",data.ToArray()); data.Clear();
        for(int i=0;i<=256;i++){
            p.Clear(); vmod.orbitalY=i*0.3926990817f;
            p.Emit(new ParticleSystem.EmitParams{position=Vector3.right},1);
            p.Simulate(1f/64,false,false,false); p.GetParticles(particles);
            data.Add(particles[0].position.x);data.Add(-particles[0].position.z);
        }
        o.Write("wave",data.ToArray()); data.Clear();
        Object.Destroy(p.gameObject); Object.Destroy(cam.gameObject);
        yield return null;
    }
}
