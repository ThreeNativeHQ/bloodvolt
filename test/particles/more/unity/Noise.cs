using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// The noise field: quality, octaves, scrolling and what it does to size.
public static class Noise {
    public static IEnumerator Run(Oracle o) {
        ParticleSystem p=null; ParticleSystem.NoiseModule noise=default;
        // A new system for each block, so that no scroll of an earlier block stays.
        void New() {
            if(p!=null) Object.DestroyImmediate(p.gameObject);
            p=new GameObject("Noise").AddComponent<ParticleSystem>();
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            p.useAutoRandomSeed=false; p.randomSeed=42;
            var main=p.main; main.startLifetime=100; main.startSpeed=0; main.startSize=1;
            var shape=p.shape; shape.enabled=false; var em=p.emission; em.enabled=false;
            noise=p.noise; noise.enabled=true; noise.strength=1; noise.frequency=.7f; noise.scrollSpeed=0;
        }
        New();
        var a=new ParticleSystem.Particle[8]; var data=new List<float>();
        void V(Vector3 v){data.Add(v.x);data.Add(v.y);data.Add(v.z);}
        void Path(int steps,float dt) {
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var at=new[]{new Vector3(.1f,.2f,.3f),new Vector3(1.7f,-.4f,2.2f),new Vector3(-3.1f,.9f,-1.3f),new Vector3(.55f,4.4f,.05f)};
            foreach(var x in at) p.Emit(new ParticleSystem.EmitParams{position=x},1);
            for(int k=0;k<steps;k++) {
                p.Simulate(dt,false,false,false);
                p.GetParticles(a);
                for(int i=0;i<4;i++) { V(a[i].position); V(a[i].totalVelocity); V(a[i].GetCurrentSize3D(p)); }
            }
        }
        foreach(var quality in new[]{ParticleSystemNoiseQuality.Low,ParticleSystemNoiseQuality.Medium,ParticleSystemNoiseQuality.High}) { noise.quality=quality; Path(3,1f/64); }
        o.Write("noiseQuality",data.ToArray()); data.Clear();
        New(); noise.quality=ParticleSystemNoiseQuality.High;
        noise.octaveCount=3; noise.octaveMultiplier=.5f; noise.octaveScale=2; Path(3,1f/64);
        noise.octaveCount=2; noise.octaveMultiplier=.25f; noise.octaveScale=3; Path(3,1f/64);
        o.Write("noiseOctaves",data.ToArray()); data.Clear();
        New(); noise.quality=ParticleSystemNoiseQuality.Low; noise.scrollSpeed=1.5f; Path(4,1f/64);
        noise.scrollSpeedMultiplier=3; Path(4,1f/64);
        o.Write("noiseScroll",data.ToArray()); data.Clear();
        New(); noise.quality=ParticleSystemNoiseQuality.High;
        noise.sizeAmount=1; Path(3,1f/64); noise.damping=false; Path(3,1f/64);
        o.Write("noiseSize",data.ToArray()); data.Clear();
        Object.Destroy(p.gameObject);

        // A looping system that no camera sees stops, except in AlwaysSimulate. Batch mode renders no camera, so this is all it shows.
        var cam=new GameObject("Eye").AddComponent<Camera>(); cam.transform.position=new Vector3(0,0,-10);
        var systems=new List<ParticleSystem>();
        foreach(var filled in new[]{true,false})
        foreach(var mode in new[]{ParticleSystemCullingMode.Automatic,ParticleSystemCullingMode.Pause,ParticleSystemCullingMode.PauseAndCatchup,ParticleSystemCullingMode.AlwaysSimulate}) {
            var g=new GameObject("Cull"); g.transform.position=new Vector3(0,0,-100);
            var q=g.AddComponent<ParticleSystem>(); q.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=q.main; m.cullingMode=mode; m.duration=10; m.loop=true; m.startSpeed=0;
            q.Play(); if(filled) q.Emit(5); systems.Add(q);
        }
        for(int i=0;i<6;i++) yield return null;
        foreach(var q in systems) data.Add(q.time);
        for(int i=0;i<6;i++) yield return null;
        foreach(var q in systems) data.Add(q.time);
        o.Write("culling",data.ToArray()); data.Clear();
        foreach(var q in systems) Object.Destroy(q.gameObject);
        Object.Destroy(cam.gameObject);
    }
}
