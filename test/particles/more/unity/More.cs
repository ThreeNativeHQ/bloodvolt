using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Fields, velocity spaces, random force, emit parameters and collisions with bodies.
public static class More {
    static ParticleSystem Make(string name) {
        var p=new GameObject(name).AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.useAutoRandomSeed=false; p.randomSeed=42;
        var main=p.main; main.startLifetime=10; main.startSpeed=0; main.startSize=1; main.maxParticles=10000;
        var shape=p.shape; shape.enabled=false;
        var em=p.emission; em.enabled=false;
        return p;
    }
    public static IEnumerator Run(Oracle o) {
        var capabilities=new List<int>();
        for(int i=0;i<8;i++) {
            var check=Make("Procedural");
            var noise=check.noise; noise.enabled=i==1;
            var collision=check.collision; collision.enabled=i==2;
            var tracksModule=check.trails; tracksModule.enabled=i==3;
            var velocityModule=check.velocityOverLifetime; velocityModule.enabled=i==4;
            var forceModule=check.forceOverLifetime; forceModule.enabled=i==5;
            var trigger=check.trigger; trigger.enabled=i==6;
            var external=check.externalForces; external.enabled=i==7;
            check.Simulate(1f/64,false,false,false);
            capabilities.Add(check.proceduralSimulationSupported?1:0);
            Object.Destroy(check.gameObject);
        }
        o.Write("procedural",capabilities.ToArray());
        var p=Make("Fields");
        var a=new ParticleSystem.Particle[10000];
        var data=new List<float>();
        void V(Vector3 v){data.Add(v.x);data.Add(v.y);data.Add(v.z);}
        var ext=p.externalForces; ext.enabled=true;
        ParticleSystemForceField field=null;
        ParticleSystemForceField Field() {
            if(field!=null) Object.DestroyImmediate(field.gameObject);
            field=new GameObject("Field").AddComponent<ParticleSystemForceField>();
            field.endRange=5;
            return field;
        }
        void Path(Vector3 position,Vector3 velocity,float size) {
            p.Clear();
            var main=p.main; main.startSize=size;
            p.Emit(new ParticleSystem.EmitParams{position=position,velocity=velocity},1);
            for(int i=0;i<5;i++) {
                p.Simulate(1f/64,false,false,false);
                p.GetParticles(a); V(a[0].position); V(a[0].velocity);
            }
        }
        for(int k=0;k<4;k++) {
            Field(); field.drag=2; field.multiplyDragByParticleSize=(k&1)!=0; field.multiplyDragByParticleVelocity=(k&2)!=0;
            Path(new Vector3(.5f,.2f,.1f),new Vector3(1,2,0),2);
        }
        Field(); field.gravity=3; field.gravityFocus=.5f; Path(new Vector3(1,.5f,.25f),Vector3.zero,1);
        foreach(var z in new[]{.4f,.6f}) {
            Field(); field.shape=ParticleSystemForceFieldShape.Cylinder; field.length=1; field.directionX=4;
            Path(new Vector3(.2f,0,z),Vector3.zero,1);
        }
        foreach(var x in new[]{.2f,.5f}) {
            Field(); field.startRange=.3f; field.directionY=4; Path(new Vector3(x,0,0),Vector3.zero,1);
        }
        o.Write("fields",data.ToArray()); data.Clear();
        // Rotation around the field and a vector field.
        Field(); field.rotationSpeed=2; field.rotationAttraction=1; Path(new Vector3(1,0,0),new Vector3(0,0,0),1);
        Field(); field.rotationSpeed=2; field.rotationAttraction=.5f; Path(new Vector3(1,.5f,.25f),new Vector3(1,2,3),1);
        o.Write("fieldSpin",data.ToArray()); data.Clear();
        foreach(var randomness in new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one,new Vector2(.5f,.25f)}) {
            Field(); field.rotationSpeed=2; field.rotationAttraction=1; field.rotationRandomness=randomness;
            double sy=0,sz=0,yy=0,zz=0;
            for(uint seed=42;seed<82;seed++){
                p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.randomSeed=seed;
                p.Emit(new ParticleSystem.EmitParams{position=Vector3.right},10000);
                p.Simulate(1f/64,false,false,false);
                int n=p.GetParticles(a);
                for(int i=0;i<n;i++){
                    var v=a[i].velocity;sy+=v.y;sz+=v.z;yy+=(double)v.y*v.y;zz+=(double)v.z*v.z;
                }
            }
            data.Add((float)(sy/400000));data.Add((float)(sz/400000));
            data.Add((float)(yy/400000));data.Add((float)(zz/400000));
        }
        o.Write("vortex",data.ToArray()); data.Clear();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.randomSeed=42;
        var volume=new Texture3D(2,2,2,TextureFormat.RGBAFloat,false);
        volume.wrapMode=TextureWrapMode.Clamp;
        var voxels=new Color[8];
        for(int i=0;i<8;i++) voxels[i]=new Color((i&1)!=0?1:0,(i&2)!=0?2:0,(i&4)!=0?3:0,1);
        volume.SetPixels(voxels); volume.Apply();
        foreach(var s in new[]{new Vector2(1,1),new Vector2(2,.5f)}) {
            Field(); field.vectorField=volume; field.vectorFieldSpeed=s.x; field.vectorFieldAttraction=s.y; field.endRange=2;
            field.shape=ParticleSystemForceFieldShape.Box;
            Path(new Vector3(.5f,.25f,-.5f),new Vector3(1,0,0),1);
        }
        o.Write("vectorField",data.ToArray()); data.Clear();
        Object.DestroyImmediate(field.gameObject);
        ext.enabled=false;

        // Speed limits in another space than the simulation.
        p.transform.rotation=Quaternion.Euler(0,0,30);
        var limit=p.limitVelocityOverLifetime;
        limit.enabled=true; limit.separateAxes=true; limit.dampen=1;
        limit.limitX=1; limit.limitY=2; limit.limitZ=3;
        foreach(var space in new[]{ParticleSystemSimulationSpace.Local,ParticleSystemSimulationSpace.World}) {
            limit.space=space;
            Path(Vector3.zero,new Vector3(4,-5,6),1);
        }
        var m=p.main; m.simulationSpace=ParticleSystemSimulationSpace.World;
        foreach(var space in new[]{ParticleSystemSimulationSpace.Local,ParticleSystemSimulationSpace.World}) {
            limit.space=space;
            Path(Vector3.zero,new Vector3(4,-5,6),1);
        }
        o.Write("limitSpace",data.ToArray()); data.Clear();
        limit.enabled=false; m.simulationSpace=ParticleSystemSimulationSpace.Local; p.transform.rotation=Quaternion.identity;
        var over=p.velocityOverLifetime; over.enabled=true; over.radial=1; over.radialMultiplier=3;
        Path(new Vector3(1,2,0),Vector3.zero,1);
        o.Write("radial",data.ToArray()); data.Clear();
        over.enabled=false;

        // A random force per step spreads velocities much less than one per particle.
        var force=p.forceOverLifetime; force.enabled=true; force.space=ParticleSystemSimulationSpace.Local;
        force.x=new ParticleSystem.MinMaxCurve(-1,1);
        force.y=new ParticleSystem.MinMaxCurve(0,2);
        force.z=new ParticleSystem.MinMaxCurve(0,0);
        foreach(var randomized in new[]{false,true}) {
            force.randomized=randomized;
            // Ten seeds of 10,000, as one population.
            int n=0;
            double sx=0,sxx=0,sy=0,syy=0;
            for(uint seed=0;seed<10;seed++) {
                p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.randomSeed=42+seed; p.Emit(10000);
                for(int i=0;i<64;i++) p.Simulate(1f/64,false,false,false);
                int got=p.GetParticles(a); n+=got;
                for(int i=0;i<got;i++){var v=a[i].velocity; sx+=v.x;sxx+=(double)v.x*v.x;sy+=v.y;syy+=(double)v.y*v.y;}
            }
            data.Add(n); data.Add((float)System.Math.Sqrt(sxx/n-sx*sx/n/n)); data.Add((float)(sy/n)); data.Add((float)System.Math.Sqrt(syy/n-sy*sy/n/n));
        }
        o.Write("randomForce",data.ToArray()); data.Clear();
        force.enabled=false;

        // A whole particle as emit parameters, and the reset of the rotation axis.
        var whole=new ParticleSystem.Particle();
        whole.position=new Vector3(1,2,3); whole.velocity=new Vector3(4,5,6); whole.startSize=2.5f; whole.startLifetime=7;
        whole.remainingLifetime=3; whole.rotation=30; whole.angularVelocity=45; whole.startColor=new Color32(10,20,30,40); whole.randomSeed=99;
        var ep=new ParticleSystem.EmitParams();
        ep.particle=whole;
        V(ep.particle.position); data.Add(ep.particle.remainingLifetime);
        p.Clear(); p.Emit(ep,2);
        int count=p.GetParticles(a);
        data.Add(count);
        foreach(var q in new[]{a[0],a[1]}) {
            V(q.position); V(q.velocity); data.Add(q.startSize); data.Add(q.startLifetime); data.Add(q.remainingLifetime);
            data.Add(q.rotation); data.Add(q.angularVelocity); data.Add(q.startColor.r); data.Add(q.startColor.a); data.Add(q.randomSeed);
        }
        ep=new ParticleSystem.EmitParams(); ep.axisOfRotation=Vector3.right; ep.ResetAxisOfRotation();
        p.Clear(); p.Emit(ep,1); p.GetParticles(a); V(a[0].axisOfRotation);
        o.Write("emitParticle",data.ToArray()); data.Clear();

        // Trail storage.
        var trail=p.trails; trail.enabled=true; trail.lifetime=1; trail.minVertexDistance=0;
        p.Clear(); p.Emit(new ParticleSystem.EmitParams{velocity=Vector3.right},3);
        for(int i=0;i<4;i++) p.Simulate(1f/64,false,false,false);
        var trails=p.GetTrails();
        data.Add(trails.capacity);
        foreach(int capacity in new[]{1,63,64,65,100,128,129,1000}) {
            var probe=Make("Reserve"); var settings=probe.main; settings.maxParticles=capacity;
            var tracks=probe.trails; tracks.enabled=true; tracks.minVertexDistance=0;
            probe.Emit(capacity);
            for(int i=0;i<3;i++) {
                probe.Simulate(1f/64,false,false,false);
                data.Add(probe.GetTrails().capacity);
            }
            Object.Destroy(probe.gameObject);
        }
        var reserve=new ParticleSystem.Trails();
        foreach(int size in new[]{10,100,32}) { reserve.capacity=size; data.Add(reserve.capacity); }
        o.Write("trailCapacity",data.ToArray()); data.Clear();
        trail.enabled=false;

        // A particle against a body that can move, over real frames: the push goes into the next fixed step.
        p.Clear();
        var box=new GameObject("Crate").AddComponent<BoxCollider>();
        var body=box.gameObject.AddComponent<Rigidbody>();
        body.useGravity=false; body.mass=2; body.angularDamping=0;
        var hit=p.collision; hit.enabled=true; hit.type=ParticleSystemCollisionType.World; hit.mode=ParticleSystemCollisionMode.Collision3D;
        hit.bounce=1; hit.dampen=0; hit.radiusScale=1; hit.colliderForce=4;
        m.loop=true; m.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        for(int k=0;k<6;k++) {
            hit.enableDynamicColliders=k!=5;
            hit.multiplyColliderForceByParticleSize=k==1;
            hit.multiplyColliderForceByParticleSpeed=k==2;
            hit.multiplyColliderForceByCollisionAngle=k==3||k==4;
            box.transform.position=new Vector3(3,0,0); box.transform.rotation=Quaternion.identity;
            body.position=new Vector3(3,0,0); body.rotation=Quaternion.identity;
            body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero;
            Physics.SyncTransforms();
            yield return null;
            p.Clear(); m.startSize=k==1?2:1;
            p.Emit(new ParticleSystem.EmitParams{position=new Vector3(0,k==4?.4f:0,0),velocity=new Vector3(10,0,0)},1);
            p.Play();
            for(int i=0;i<30;i++) yield return null;
            V(body.linearVelocity); V(body.angularVelocity); p.GetParticles(a); V(a[0].velocity);
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        o.Write("bodies",data.ToArray()); data.Clear();
        Object.Destroy(box.gameObject); Object.Destroy(p.gameObject);
    }
}
