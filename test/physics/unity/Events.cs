using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Listener : MonoBehaviour {
    public List<int> events=new List<int>();
    public int step;
    public Oracle oracle;
    public int index;
    void OnCollisionEnter(Collision c){
        events.Add(step*10+1);
        if(index!=0)return;
        var p=c.GetContact(0); var buffer=new ContactPoint[4];
        oracle.Write("collision",c.contactCount,c.GetContacts(buffer),c.contacts.Length,c.collider==p.otherCollider,c.thisCollider==p.thisCollider,c.rigidbody==null,c.thisRigidbody==GetComponent<Rigidbody>(),c.gameObject==c.collider.gameObject,c.transform==c.collider.transform,c.thisGameObject==gameObject,c.thisTransform==transform,c.relativeVelocity,p.normal,p.separation,p.point);
        oracle.Write("velocity",c.linearVelocity,c.angularVelocity,c.thisLinearVelocity,c.thisAngularVelocity,c.body==null,c.thisBody==GetComponent<Rigidbody>(),c.impulse,p.impulse);
        oracle.Write("articulationPair",c.articulationBody==null,c.thisArticulationBody==null);
    }
    void OnCollisionStay(Collision c){events.Add(step*10+2);}
    void OnCollisionExit(Collision c){events.Add(step*10+3);}
    void OnTriggerEnter(Collider c){events.Add(step*10+4);}
    void OnTriggerStay(Collider c){events.Add(step*10+5);}
    void OnTriggerExit(Collider c){events.Add(step*10+6);}
}
public static class Events {
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        for(int i=0;i<20;i++){
            var g=new GameObject();
            var target=new GameObject();
            var box=target.AddComponent<BoxCollider>();
            box.isTrigger=i%2!=0;
            if(i%4<2) g.AddComponent<SphereCollider>();
            else g.AddComponent<BoxCollider>();
            var b=g.AddComponent<Rigidbody>();
            b.useGravity=false;
            var log=g.AddComponent<Listener>();
            log.oracle=o; log.index=i;
            for(int step=0;step<10;step++){
                log.step=step;
                b.position=Vector3.right*(step>=1+i%3 && step<5+i%4?.99f:3f);
                b.linearVelocity=Vector3.zero;
                Physics.SyncTransforms();
                Physics.Simulate(.02f);
            }
            o.Write("events"+i,log.events);
            Object.Destroy(g); Object.Destroy(target);
            yield return null;
        }
        Physics.simulationMode=mode;
    }
}
