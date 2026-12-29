using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public static class Impacts {
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        var all=new List<Rigidbody>();
        Rigidbody Make(Vector3 p,Vector3 size,Quaternion q,bool sphere=false) {
            var g=new GameObject();
            g.transform.SetPositionAndRotation(p,q);
            if(sphere) g.AddComponent<SphereCollider>().radius=.25f;
            else g.AddComponent<BoxCollider>().size=size;
            var b=g.AddComponent<Rigidbody>();
            all.Add(b);
            return b;
        }
        var floor=new GameObject().AddComponent<BoxCollider>();
        floor.size=new Vector3(200,1,200);
        floor.center=Vector3.down*.5f;
        Make(new Vector3(0,1.2f,0),Vector3.one,Quaternion.Euler(0,0,30));
        Make(new Vector3(0,1.2f,5),Vector3.one,Quaternion.Euler(20,0,30));
        var q=Quaternion.Euler(0,0,-20);
        var ramp=new GameObject().AddComponent<BoxCollider>();
        ramp.size=new Vector3(16,1,4);
        ramp.transform.SetPositionAndRotation(new Vector3(0,5,10),q);
        Make(ramp.transform.position+q*Vector3.up,Vector3.one,q).linearVelocity=q*Vector3.right*2;
        Make(new Vector3(0,.5f,15),Vector3.one,Quaternion.identity);
        Make(new Vector3(-1.5f,.25f,15.35f),Vector3.one,Quaternion.identity,true).linearVelocity=Vector3.right*5;
        for(int i=0;i<4;i++){
            var b=Make(new Vector3(0,20,5*i),new Vector3(4,.4f,.4f),Quaternion.identity);
            b.useGravity=false;
            b.AddTorque((i==0?Vector3.right:i==1?Vector3.up:i==2?Vector3.forward:Vector3.one)*.1f,ForceMode.Impulse);
        }
        for(int i=0;i<20;i++){
            var b=Make(new Vector3(i*.42f,.6f,25),new Vector3(.16f,1.2f,.6f),Quaternion.identity);
            if(i==0) b.angularVelocity=Vector3.back*4;
        }
        Physics.SyncTransforms();
        for(int i=1;i<=500;i++){
            Physics.Simulate(.02f);
            if(i<=20 || i==250 || i==500)
                o.Write("impact"+i,all.ConvertAll(b=>new object[]{b.position,b.rotation,b.angularVelocity,b.IsSleeping()}));
        }
        foreach(var b in all) Object.Destroy(b.gameObject);
        Object.Destroy(floor.gameObject);
        Object.Destroy(ramp.gameObject);
        Physics.simulationMode=mode;
        yield return null;
    }
}
