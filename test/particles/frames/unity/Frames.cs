using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public static class Frames {
    static ParticleSystem Quiet() {
        var p=new GameObject("Frames").AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.useAutoRandomSeed=false;p.randomSeed=42;
        var m=p.main;m.startLifetime=10;m.startSpeed=0;m.startSize=1;
        var sh=p.shape;sh.enabled=false;
        var em=p.emission;em.enabled=false;
        return p;
    }
    public static IEnumerator Run(Oracle o) {
        var camera=new GameObject("Eye").AddComponent<Camera>();
        camera.transform.position=Vector3.back*6;
        var mesh=new Mesh();
        var particles=new ParticleSystem.Particle[8];
        var data=new List<Vector4>();
        foreach(string name in new[]{"bySpeed","wind","noise","emission","shape","inherit","lifetime","collision","trigger","sub","sheet","lights","trails","custom"}) {
            var p=Quiet();
            var r=p.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=r.trailMaterial=new Material(Shader.Find("Unlit/Color"));
            var m=p.main;m.startSpeed=1;m.startSize=.5f;m.startColor=Color.cyan;
            var target=p;
            if(name=="bySpeed") {
                var limit=p.limitVelocityOverLifetime;limit.enabled=true;limit.limit=.5f;limit.dampen=1;
                var size=p.sizeBySpeed;size.enabled=true;size.size=2;
                var tint=p.colorBySpeed;tint.enabled=true;tint.color=Color.green;
                var spin=p.rotationBySpeed;spin.enabled=true;spin.z=.25f;
            }
            if(name=="wind") {
                var field=new GameObject("Wind").AddComponent<ParticleSystemForceField>();
                field.endRange=50;field.gravity=0;field.directionX=1;
                var ext=p.externalForces;ext.enabled=true;ext.influenceFilter=ParticleSystemGameObjectFilter.List;
                ext.AddInfluence(field);
            }
            if(name=="noise") {
                var noise=p.noise;noise.enabled=true;noise.damping=false;noise.strength=1;
                noise.remapEnabled=true;noise.remap=.25f;
            }
            if(name=="shape") {
                var sh=p.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.SingleSidedEdge;
                sh.radiusMode=ParticleSystemShapeMultiModeValue.Loop;sh.radius=2;
            }
            if(name=="inherit" || name=="lifetime") {
                m.simulationSpace=ParticleSystemSimulationSpace.World;
                m.emitterVelocityMode=ParticleSystemEmitterVelocityMode.Custom;m.emitterVelocity=Vector3.right*4;
                if(name=="inherit") {
                    var iv=p.inheritVelocity;iv.enabled=true;iv.mode=ParticleSystemInheritVelocityMode.Initial;iv.curve=.5f;
                } else {
                    var life=p.lifetimeByEmitterSpeed;life.enabled=true;life.range=new Vector2(0,8);life.curve=.5f;
                }
            }
            if(name=="sheet") {
                var s=p.textureSheetAnimation;s.enabled=true;s.numTilesX=4;s.frameOverTime=.5f;
            }
            if(name=="lights") {
                var l=p.lights;l.enabled=true;l.light=new GameObject("Lamp").AddComponent<Light>();l.ratio=1;l.maxLights=1;
            }
            if(name=="trails") {
                var t=p.trails;t.enabled=true;t.ratio=1;t.minVertexDistance=.125f;t.lifetime=1;
            }
            if(name=="custom") {
                var c=p.customData;c.enabled=true;c.SetMode(ParticleSystemCustomData.Custom1,ParticleSystemCustomDataMode.Vector);
                c.SetVectorComponentCount(ParticleSystemCustomData.Custom1,1);c.SetVector(ParticleSystemCustomData.Custom1,0,3);
            }
            if(name=="emission") {
                var em=p.emission;em.enabled=true;em.rateOverTime=0;
                em.SetBursts(new[]{new ParticleSystem.Burst(.25f,1)});
                p.Play(false);
            } else if(name=="collision") {
                var c=p.collision;c.enabled=true;c.type=ParticleSystemCollisionType.Planes;
                c.AddPlane(new GameObject("Floor").transform);c.bounce=1;c.dampen=0;c.lifetimeLoss=0;
                p.Emit(new ParticleSystem.EmitParams{position=Vector3.up,velocity=Vector3.down*2},1);
            } else if(name=="trigger") {
                var box=new GameObject("Box").AddComponent<BoxCollider>();Physics.SyncTransforms();
                var t=p.trigger;t.enabled=true;t.inside=ParticleSystemOverlapAction.Kill;t.AddCollider(box);
                p.Emit(new ParticleSystem.EmitParams{position=Vector3.back*2},1);
                p.Emit(new ParticleSystem.EmitParams{position=Vector3.right*2},1);
            } else if(name=="sub") {
                target=Quiet();target.transform.SetParent(p.transform);
                var ce=target.emission;ce.enabled=true;ce.rateOverTime=0;ce.SetBursts(new[]{new ParticleSystem.Burst(0,1)});
                var sub=p.subEmitters;sub.enabled=true;sub.AddSubEmitter(target,ParticleSystemSubEmitterType.Birth,ParticleSystemSubEmitterProperties.InheritSize);
                p.Play(false);p.Emit(1);
            } else p.Emit(1);
            var values=new List<float>();
            for(int i=0;i<300;i++) {
                p.Simulate(1f/64,name=="sub",false,false);
                int count=target.GetParticles(particles);values.Add(count);
                for(int j=0;j<count;j++) {
                    var q=particles[j];var c=q.GetCurrentColor(target);
                    values.AddRange(new float[]{q.position.x,q.position.y,q.position.z,q.GetCurrentSize(target),c.r,c.g,c.b,c.a,q.remainingLifetime});
                }
                if(name=="bySpeed") values.Add(particles[0].rotation);
                if(name=="sheet") {r.BakeMesh(mesh,camera,ParticleSystemBakeMeshOptions.Default);values.Add(mesh.uv[0].x);}
                if(name=="trails") {r.BakeTrailsMesh(mesh,camera,ParticleSystemBakeMeshOptions.Default);values.Add(mesh.vertexCount);}
                if(name=="custom") {p.GetCustomParticleData(data,ParticleSystemCustomData.Custom1);values.Add(data[0].x);}
            }
            o.Write(name+"300",values.ToArray());
            Object.DestroyImmediate(p.gameObject);
        }
        yield break;
    }
}
