using UnityEngine;
using System.Collections.Generic;

public class ParticleTriggerProbe : MonoBehaviour {
    public ParticleSystem p;
    public BoxCollider box;
    public List<float> data;
    void OnParticleTrigger(){
        var triggered=new List<ParticleSystem.Particle>();
        foreach(var type in new[]{ParticleSystemTriggerEventType.Inside,ParticleSystemTriggerEventType.Outside,ParticleSystemTriggerEventType.Enter,ParticleSystemTriggerEventType.Exit}){
            data.Add(ParticlePhysicsExtensions.GetSafeTriggerParticlesSize(p,type));
            data.Add(p.GetTriggerParticles(type,triggered));
        }
        var inside=ParticleSystemTriggerEventType.Inside;
        int n=p.GetTriggerParticles(inside,triggered,out var cd);
        data.Add(n);
        if(n>0){
            int count=cd.GetColliderCount(0);
            data.Add(count);data.Add(count>0 && cd.GetCollider(0,0)==box?1:0);
            var q=triggered[0];q.position=Vector3.right*3;triggered[0]=q;
            p.SetTriggerParticles(inside,triggered);
        }
    }
}
