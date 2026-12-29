using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Motion {
    static Rigidbody Body(Vector3 p,bool sphere=false) {
        var g=new GameObject();
        g.transform.position=p;
        if(sphere) g.AddComponent<SphereCollider>();
        else g.AddComponent<BoxCollider>();
        return g.AddComponent<Rigidbody>();
    }
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        var floor=new GameObject().AddComponent<BoxCollider>();
        floor.size=new Vector3(200,1,200);
        floor.center=Vector3.down*.5f;
        var falling=Body(new Vector3(120,10,0));
        var slide=Body(new Vector3(0,.5f,-10));
        slide.freezeRotation=true;
        slide.linearVelocity=Vector3.right*8;
        var roll=Body(new Vector3(0,.5f,10),true);
        roll.linearVelocity=Vector3.right*4;
        var bounce=Body(new Vector3(-15,4,0),true);
        var rubber=new PhysicsMaterial { bounciness=.75f,bounceCombine=PhysicsMaterialCombine.Maximum };
        bounce.GetComponent<Collider>().sharedMaterial=rubber;
        var stack=new List<Rigidbody>();
        for(int i=0;i<10;i++) stack.Add(Body(new Vector3(0,i+.5f,0)));
        foreach(var body in stack) body.solverIterations=128;
        var pyramid=new List<Rigidbody>();
        for(int i=0;i<10;i++) for(int j=0;j<10-i;j++) pyramid.Add(Body(new Vector3(30+(j+i*.5f)*1.05f,i+.5f,0)));
        Physics.SyncTransforms();
        for(int i=1;i<=2000;i++) {
            Physics.Simulate(.02f);
            if(i<=250) o.Write("motion"+i,falling.position.y,slide.position.x,roll.position.x,bounce.position.y);
            if(i==500 || i==2000) {
                o.Write("stack"+i,stack.ConvertAll(b=>b.position));
                o.Write("asleep"+i,stack.TrueForAll(b=>b.IsSleeping()),pyramid.TrueForAll(b=>b.IsSleeping()));
            }
        }
        foreach(var b in stack) Object.Destroy(b.gameObject);
        foreach(var b in pyramid) Object.Destroy(b.gameObject);
        foreach(var b in new[]{falling,slide,roll,bounce}) Object.Destroy(b.gameObject);
        Object.Destroy(rubber);
        yield return null;
        var bodies=new List<Rigidbody>();
        for(int i=0;i<1000;i++) {
            int x=i%10,y=i/100,z=i/10%10;
            bodies.Add(Body(new Vector3((x-4.5f)*1.2f+(y%3)*.3f,1+y*1.4f,(z-4.5f)*1.2f+(y%2)*.3f)));
        }
        Physics.SyncTransforms();
        for(int i=0;i<500;i++) Physics.Simulate(.02f);
        float top=0;
        foreach(var b in bodies) {top=Mathf.Max(top,b.position.y); Object.Destroy(b.gameObject);}
        o.Write("top",top);
        Object.Destroy(floor.gameObject);
        Physics.simulationMode=mode;
        yield return null;
    }
}
