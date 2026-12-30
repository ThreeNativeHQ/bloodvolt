using UnityEngine;
using System.Collections.Generic;

public class ParticleHitProbe : MonoBehaviour {
    public int count;
    public GameObject last;
    void OnParticleCollision(GameObject other){count++;last=other;}
    public static void Check(Oracle o) {
        var floor=new GameObject("Floor");
        floor.layer=12;
        floor.transform.position=new Vector3(40,-.5f,0);
        var box=floor.AddComponent<BoxCollider>();
        box.size=new Vector3(20,1,20);
        var receiver=floor.AddComponent<ParticleHitProbe>();
        Physics.SyncTransforms();
        var g=new GameObject("Emitter");
        g.transform.position=new Vector3(40,0,0);
        var probe=g.AddComponent<ParticleHitProbe>();
        var p=g.AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=p.main;m.startLifetime=10;m.startSize=.5f;
        var s=p.shape;s.enabled=false;
        var e=p.emission;e.enabled=false;
        var col=p.collision;
        col.enabled=true;
        col.type=ParticleSystemCollisionType.World;
        col.quality=ParticleSystemCollisionQuality.High;
        col.radiusScale=1;
        col.dampen=.25f;
        col.bounce=.5f;
        col.lifetimeLoss=.1f;
        col.sendCollisionMessages=true;
        var a=new ParticleSystem.Particle[1];
        var path=new List<float>();
        var events=new List<ParticleCollisionEvent>();
        var info=new List<float>();
        foreach(int mask in new[]{1,1<<12}){
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            col.collidesWith=mask;
            p.Emit(new ParticleSystem.EmitParams{position=Vector3.up,velocity=new Vector3(1,-2,0)},1);
            for(int i=0;i<10;i++){
                p.Simulate(.0625f,false,false,false);
                path.Add(p.GetParticles(a));
                path.AddRange(new[]{a[0].position.x,a[0].position.y,a[0].velocity.x,a[0].velocity.y,a[0].remainingLifetime});
                int n=p.GetCollisionEvents(floor,events);
                path.Add(n);
                if(n>0){
                    var hit=events[0];
                    info.Add(hit.colliderComponent==box?1:0);
                    foreach(var v in new[]{hit.intersection,hit.normal,hit.velocity})for(int j=0;j<3;j++)info.Add(v[j]);
                    info.Add(ParticlePhysicsExtensions.GetSafeCollisionEventSize(p));
                }
            }
        }
        o.Write("wall",path.ToArray());
        o.Write("hit",info.ToArray());
        o.Write("messages",probe.count,receiver.count,probe.last==floor?1:0,receiver.last==g?1:0);
        var samples=new List<float>();
        foreach(float size in new[]{.5f,1f}) foreach(float x in new[]{0f,.5f,1f,2f,3f,4f}) {
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            m.startSize=size;
            p.Emit(new ParticleSystem.EmitParams{position=Vector3.up,velocity=new Vector3(x,-2,0)},1);
            for(int i=0;i<40;i++){
                p.Simulate(1f/60,false,false,false);
                if(p.GetCollisionEvents(floor,events)>0){
                    samples.AddRange(new[]{size,x,events[0].intersection.y});
                    break;
                }
            }
        }
        o.Write("contact",samples.ToArray());
        samples.Clear();
        m.startSize=.5f;
        col.bounceMultiplier=.75f;
        col.dampenMultiplier=.5f;
        col.lifetimeLossMultiplier=.25f;
        foreach(int j in new[]{0,1,2,3}) {
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            col.minKillSpeed=j==1?1:j==3?3:0;
            col.maxKillSpeed=j==2?.5f:100;
            p.Emit(new ParticleSystem.EmitParams{position=Vector3.up,velocity=new Vector3(1,-2,0)},1);
            p.Simulate(.5f,false,false,false);
            samples.Add(p.GetParticles(a));
            if(p.particleCount>0) samples.AddRange(new[]{a[0].velocity.x,a[0].velocity.y,a[0].remainingLifetime});
        }
        o.Write("kill",samples.ToArray());
    }
}
