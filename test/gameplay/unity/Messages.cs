// The physics messages that scripts get (PRD-019): who gets which message, from whom, and in which step.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Ear : MonoBehaviour {
    public static List<string> log=new List<string>();
    public static int step;
    static int Sign(float v) => v > 0.5f ? 1 : v < -0.5f ? -1 : 0;
    void Add(string message,string other) => log.Add(step+" "+name+" "+message+" "+other);
    void Contact(string message,Collision c) => Add(message,c.gameObject.name+" "+c.collider.name+" "+Sign(c.GetContact(0).normal.y)+" "+Sign(c.relativeVelocity.y)+" "+c.GetContact(0).thisCollider.name);
    void OnCollisionEnter(Collision c) => Contact("enter",c);
    void OnCollisionStay(Collision c) => Add("stay",c.collider.name);
    void OnCollisionExit(Collision c) => Add("exit",c.collider.name);
    void OnTriggerEnter(Collider other) => Add("trigger",other.name);
    void OnTriggerStay(Collider other) => Add("inside",other.name);
    void OnTriggerExit(Collider other) => Add("left",other.name);
    void OnControllerColliderHit(ControllerColliderHit hit) => Add("hit",hit.gameObject.name+" "+Sign(hit.normal.x)+" "+Sign(hit.moveDirection.x));
}

public static class Messages {
    static GameObject Make(string name,Vector3 at,Transform parent=null) {
        var g=new GameObject(name);
        if(parent!=null) g.transform.SetParent(parent,false);
        g.transform.localPosition=at;
        return g;
    }
    static GameObject Box(string name,Vector3 at,Vector3 size,bool trigger,Transform parent=null) {
        var g=Make(name,at,parent);
        var box=g.AddComponent<BoxCollider>();
        box.size=size;
        box.isTrigger=trigger;
        return g;
    }
    static Rigidbody Body(GameObject g,bool gravity) {
        var body=g.AddComponent<Rigidbody>();
        body.useGravity=gravity;
        return body;
    }
    // One step of the log: the order of one receiver counts, the order between receivers does not.
    static void Write(Oracle o,string key) {
        o.Write(key,Ear.log.OrderBy(line=>string.Join(" ",line.Split(' ').Take(2)),System.StringComparer.Ordinal).ToList());
        Ear.log.Clear();
    }
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;

        // A ball falls on a floor, and a disabled script hears it too.
        var floor=Box("floor",new Vector3(0,-0.5f,0),new Vector3(4,1,4),false);
        floor.AddComponent<Ear>().enabled=false;
        var ball=Make("ball",new Vector3(0,0.6f,0));
        ball.AddComponent<SphereCollider>();
        Body(ball,true);
        ball.AddComponent<Ear>();
        for(Ear.step=0;Ear.step<14;Ear.step++) Physics.Simulate(0.02f);
        Write(o,"fall");
        Object.DestroyImmediate(ball);
        Object.DestroyImmediate(floor);

        // A body with a child collider enters and leaves a trigger.
        var zone=Box("zone",new Vector3(10,0,0),Vector3.one,true);
        zone.AddComponent<Ear>();
        var car=Make("car",new Vector3(13,0,0));
        var body=Body(car,false);
        car.AddComponent<Ear>();
        var hand=Box("hand",Vector3.zero,Vector3.one,false,car.transform);
        hand.AddComponent<Ear>();
        for(Ear.step=0;Ear.step<6;Ear.step++) {
            body.position=new Vector3(Ear.step>=1&&Ear.step<4?10.5f:13,0,0);
            body.linearVelocity=Vector3.zero;
            Physics.SyncTransforms();
            Physics.Simulate(0.02f);
        }
        Write(o,"zone");

        // The same body pushes into a wall.
        var wall=Box("wall",new Vector3(20,0,0),Vector3.one,false);
        wall.AddComponent<Ear>();
        for(Ear.step=0;Ear.step<6;Ear.step++) {
            body.position=new Vector3(Ear.step>=1&&Ear.step<4?19.05f:16,0,0);
            body.linearVelocity=Vector3.zero;
            Physics.SyncTransforms();
            Physics.Simulate(0.02f);
        }
        Write(o,"wall");
        Object.DestroyImmediate(car);
        Object.DestroyImmediate(zone);
        Object.DestroyImmediate(wall);

        // A CharacterController walks through a trigger into a wall.
        var gate=Box("gate",new Vector3(32,0,0),Vector3.one,true);
        gate.AddComponent<Ear>();
        var post=Box("post",new Vector3(35,0,0),new Vector3(1,4,4),false);
        post.AddComponent<Ear>();
        var hero=Make("hero",new Vector3(30.1f,0,0));
        // No step puts it exactly at the edge of the gate, where a float decides.
        var controller=hero.AddComponent<CharacterController>();
        hero.AddComponent<Ear>();
        Physics.SyncTransforms();
        for(Ear.step=0;Ear.step<12;Ear.step++) {
            controller.Move(new Vector3(0.5f,0,0));
            Physics.Simulate(0.02f);
        }
        Write(o,"walk");
        Object.DestroyImmediate(hero);
        Object.DestroyImmediate(gate);
        Object.DestroyImmediate(post);

        Physics.simulationMode=mode;
        yield break;
    }
}
