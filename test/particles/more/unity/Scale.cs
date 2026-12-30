using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// What each scaling mode does with a turned and scaled parent.
public static class Scale {
    public static IEnumerator Run(Oracle o) {
        var parent=new GameObject("Parent").transform;
        parent.localScale=new Vector3(2,2,2); parent.position=new Vector3(1,0,0); parent.rotation=Quaternion.Euler(0,0,30);
        var p=new GameObject("Child").AddComponent<ParticleSystem>();
        p.transform.SetParent(parent,false); p.transform.localScale=new Vector3(3,3,3); p.transform.localPosition=new Vector3(0,1,0); p.transform.localRotation=Quaternion.Euler(0,0,15);
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.useAutoRandomSeed=false; p.randomSeed=42;
        var main=p.main; main.startLifetime=100; main.startSpeed=1; main.startSize=1; main.gravityModifier=1;
        var em=p.emission; em.enabled=false;
        var shape=p.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.SingleSidedEdge; shape.radius=1; shape.radiusMode=ParticleSystemShapeMultiModeValue.BurstSpread; shape.position=new Vector3(0,.5f,0);
        var r=p.GetComponent<ParticleSystemRenderer>(); r.maxParticleSize=100;
        var cam=new GameObject("Eye").AddComponent<Camera>(); cam.transform.position=new Vector3(0,0,-20); cam.orthographic=true; cam.orthographicSize=20; cam.aspect=1;
        var mesh=new Mesh(); var a=new ParticleSystem.Particle[4]; var data=new List<float>();
        void V(Vector3 v){data.Add(v.x);data.Add(v.y);data.Add(v.z);}
        foreach(var space in new[]{ParticleSystemSimulationSpace.Local,ParticleSystemSimulationSpace.World})
        foreach(var mode in new[]{ParticleSystemScalingMode.Hierarchy,ParticleSystemScalingMode.Local,ParticleSystemScalingMode.Shape}) {
            main.simulationSpace=space; main.scalingMode=mode; p.Clear(); p.Emit(2);
            p.Simulate(.25f,false,false,false);
            p.GetParticles(a);
            for(int i=0;i<2;i++){V(a[i].position);V(a[i].velocity);}
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            foreach(var x in mesh.vertices) V(x);
        }
        o.Write("scaling",data.ToArray());
        Object.Destroy(parent.gameObject); Object.Destroy(cam.gameObject);
        yield return null;
    }
}
