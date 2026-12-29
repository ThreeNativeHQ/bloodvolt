using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

public static class Surface {
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        var scene=Physics.defaultPhysicsScene;
        var scope=new PhysicsSceneLoadScope(scene);
        scope.Dispose();
        o.Write("disposed",scope.scene==scene);
        var parts=new List<bool>();
        foreach(var part in new Component[]{new BoxCollider(),new CapsuleCollider(),new CharacterController(),new CharacterJoint(),new Collider(),new ConfigurableJoint(),new ConstantForce(),new FixedJoint(),new HingeJoint(),new Joint(),new Rigidbody(),new SphereCollider(),new SpringJoint()})
            parts.Add(part==null);
        o.Write("constructed",parts,new Physics()!=null);
        var g=new GameObject();
        var box=g.AddComponent<BoxCollider>();
        var b=g.AddComponent<Rigidbody>();
        b.useGravity=false;
        b.linearVelocity=Vector3.up;
        Physics.SyncTransforms();
        scene.Simulate(.02f);
        scene.InterpolateBodies();
        o.Write("interpolate",g.transform.position);
        scene.ResetInterpolationPoses();
        o.Write("resetPose",g.transform.position);
        scene.ReleaseLastSimulationStepBuffers();
        o.Write("release",b.position);
        Physics.RebuildBroadphaseRegions(new Bounds(Vector3.zero,Vector3.one*100),4);
        o.Write("rebuild",Physics.CheckSphere(b.position,.1f));
        b.linearVelocity=Vector3.zero;
        b.position=Vector3.zero;
        box.hasModifiableContacts=true;
        var wall=new GameObject().AddComponent<BoxCollider>();
        wall.transform.position=Vector3.right*.99f;
        Physics.SyncTransforms();
        int headers=0,modified=0,continuous=0;
        Physics.ContactEventDelegate report=(s,h)=>Interlocked.Add(ref headers,h.Length);
        System.Action<PhysicsScene,Unity.Collections.NativeArray<ModifiableContactPair>> modify=(s,h)=>Interlocked.Add(ref modified,h.Length);
        System.Action<PhysicsScene,Unity.Collections.NativeArray<ModifiableContactPair>> ccd=(s,h)=>Interlocked.Add(ref continuous,h.Length);
        Physics.ContactEvent+=report;
        Physics.ContactModifyEvent+=modify;
        Physics.ContactModifyEventCCD+=ccd;
        box.providesContacts=true;
        scene.Simulate(.02f);
        o.Write("callbacks",headers,modified,continuous);
        wall.transform.position=Vector3.right*2;
        b.position=Vector3.zero;
        b.collisionDetectionMode=CollisionDetectionMode.Continuous;
        b.linearVelocity=Vector3.right*150;
        Physics.SyncTransforms();
        scene.Simulate(.02f);
        o.Write("ccdEvent",continuous);
        Physics.ContactEvent-=report;
        Physics.ContactModifyEvent-=modify;
        Physics.ContactModifyEventCCD-=ccd;
        o.Write("articulation",box.attachedArticulationBody==null,Physics.Raycast(new Vector3(0,3,0),Vector3.down,out var ray) ? ray.articulationBody==null : box.attachedArticulationBody==null);
        Object.Destroy(g);
        Object.Destroy(wall.gameObject);
        Physics.simulationMode=mode;
        yield return null;
    }
}
