using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

public static class Storage {
    public static IEnumerator Run(Oracle o) {
        var data=new List<int>();
        foreach(var c in new Component[]{new ParticleSystem(),new ParticleSystemRenderer(),new ParticleSystemForceField()}) {
            data.Add(c==null?1:0);
        }
        o.Write("detached",data.ToArray()); data.Clear();
        for(int i=0;i<3;i++) {
            var p=new GameObject("Buffer").AddComponent<ParticleSystem>();
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main; main.maxParticles=10000;
            p.Emit(10000);
            for(int j=0;j<2;j++) {
                long before=Profiler.GetRuntimeMemorySizeLong(p);
                if(i==0) p.AllocateAxisOfRotationAttribute();
                if(i==1) p.AllocateMeshIndexAttribute();
                if(i==2) p.AllocateCustomDataAttribute(ParticleSystemCustomData.Custom1);
                data.Add((int)(Profiler.GetRuntimeMemorySizeLong(p)-before));
            }
            Object.Destroy(p.gameObject);
        }
        o.Write("storage",data.ToArray());
        yield return null;
    }
}
