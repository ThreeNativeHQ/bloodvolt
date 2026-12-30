using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// What happens to a system over real frames of 1/60 s.
public static class Life {
    static ParticleSystem Make(string name,bool active=true) {
        var g=new GameObject(name);
        g.SetActive(false);
        var p=g.AddComponent<ParticleSystem>();
        p.useAutoRandomSeed=false; p.randomSeed=42;
        var main=p.main; main.startLifetime=.1f; main.startSpeed=0; main.duration=.2f; main.loop=false;
        // No camera looks: a looping system on Automatic culling would pause.
        main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        var shape=p.shape; shape.enabled=false;
        var em=p.emission; em.rateOverTime=0; em.SetBursts(new[]{new ParticleSystem.Burst(0,3)});
        if(active) g.SetActive(true);
        return p;
    }
    public static IEnumerator Run(Oracle o) {
        var data=new List<float>();
        void State(ParticleSystem p) { data.Add(p==null?1:0); if(p==null){data.Add(0);data.Add(0);data.Add(0);return;} data.Add(p.gameObject.activeSelf?1:0); data.Add(p.isPlaying?1:0); data.Add(p.particleCount); }
        foreach(var awake in new[]{true,false}) {
            var p=Make("Awake",false);
            var main=p.main; main.playOnAwake=awake; main.loop=true; main.duration=1; main.startLifetime=10;
            p.gameObject.SetActive(true);
            State(p); yield return null; yield return null; State(p);
            p.gameObject.SetActive(false); p.gameObject.SetActive(true);
            State(p); yield return null; State(p);
            Object.Destroy(p.gameObject);
        }
        o.Write("awake",data.ToArray()); data.Clear();
        foreach(var prewarm in new[]{false,true}) {
            var p=Make("Prewarm");
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main; main.duration=1; main.loop=true; main.startLifetime=1; main.prewarm=prewarm;
            var em=p.emission; em.rateOverTime=16; em.SetBursts(new ParticleSystem.Burst[0]);
            p.Play();
            data.Add(p.particleCount); data.Add(p.time);
            yield return null;
            data.Add(p.particleCount); data.Add(p.time);
            yield return null;
            data.Add(p.particleCount); data.Add(p.time);
            var a=new ParticleSystem.Particle[64];
            int n=p.GetParticles(a);
            float least=10,most=0;
            for(int i=0;i<n;i++){least=Mathf.Min(least,a[i].remainingLifetime); most=Mathf.Max(most,a[i].remainingLifetime);}
            data.Add(least); data.Add(most);
            Object.Destroy(p.gameObject);
        }
        o.Write("prewarm",data.ToArray()); data.Clear();
        foreach(var action in new[]{ParticleSystemStopAction.None,ParticleSystemStopAction.Disable,ParticleSystemStopAction.Destroy,ParticleSystemStopAction.Callback}) {
            var p=Make("Stop",false);
            var main=p.main; main.stopAction=action;
            var probe=p.gameObject.AddComponent<ParticleStopProbe>();
            p.gameObject.SetActive(true);
            for(int i=0;i<24;i++) { yield return null; State(p); data.Add(probe==null?-1:probe.stops); }
            if(p!=null) Object.Destroy(p.gameObject);
        }
        o.Write("stopAction",data.ToArray()); data.Clear();
        // Batch mode has no fixed unscaled step, so the test records only whether each clock moves.
        Time.timeScale=0;
        var scaled=Make("Scaled"); var unscaled=Make("Unscaled");
        var um=unscaled.main; um.useUnscaledTime=true;
        foreach(var p in new[]{scaled,unscaled}) { p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); var main=p.main; main.loop=true; main.duration=10; p.Play(); }
        float first=0,second=0;
        for(int i=0;i<8;i++) { yield return null; if(i>0){ data.Add(scaled.time>first?1:0); data.Add(unscaled.time>second?1:0); } first=scaled.time; second=unscaled.time; }
        Time.timeScale=1;
        o.Write("unscaled",data.ToArray()); data.Clear();
        Object.Destroy(scaled.gameObject); Object.Destroy(unscaled.gameObject);
    }
}
