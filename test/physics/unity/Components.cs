using UnityEngine.SceneManagement;
using UnityEngine;
using System.Collections;

public static class Components {
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        var floor=new GameObject().AddComponent<BoxCollider>();
        floor.center=new Vector3(0,-.5f,0);
        floor.size=new Vector3(30,1,30);
        var player=new GameObject();
        player.transform.position=Vector3.up*2;
        var cc=player.AddComponent<CharacterController>();
        var side=cc.Move(Vector3.right);
        var down=cc.Move(Vector3.down*2);
        o.Write("controller",(int)side,(int)down,cc.isGrounded,player.transform.position,cc.SimpleMove(Vector3.zero));
        Object.Destroy(player);
        yield return null;
        var g=new GameObject();
        g.transform.position=new Vector3(0,3,0);
        var c=g.AddComponent<BoxCollider>();
        var b=g.AddComponent<Rigidbody>();
        b.mass=2;
        Physics.SyncTransforms();
        var p=Vector3.up*6;
        o.Write("closest",c.ClosestPoint(p),c.ClosestPointOnBounds(p),b.ClosestPointOnBounds(p),Physics.ClosestPoint(p,c,b.position,b.rotation),c.bounds);
        var hitRay=c.Raycast(new Ray(p,Vector3.down),out var hit,10);
        o.Write("ray",hitRay,hit.point,hit.normal,hit.distance,hit.triangleIndex,hit.collider==c,hit.transform==g.transform,hit.rigidbody==b,hit.textureCoord,hit.textureCoord2,hit.barycentricCoordinate);
        o.Write("line",Physics.Linecast(p,Vector3.zero,out hit),hit.distance);
        var overlap=Physics.ComputePenetration(c,Vector3.up*.25f,Quaternion.identity,floor,Vector3.zero,Quaternion.identity,out var n,out var distance);
        o.Write("penetration",overlap,n,distance);
        Physics.IgnoreCollision(c,floor);
        o.Write("ignore",Physics.GetIgnoreCollision(c,floor));
        Physics.IgnoreCollision(c,floor,false);
        Physics.IgnoreLayerCollision(10,11);
        o.Write("layers",Physics.GetIgnoreLayerCollision(11,10));
        Physics.IgnoreLayerCollision(10,11,false);
        o.Write("sweep",b.SweepTest(Vector3.down,out hit,10),hit.distance,b.SweepTestAll(Vector3.down,10).Length);
        b.angularVelocity=Vector3.forward;
        b.linearVelocity=Vector3.right;
        o.Write("point",b.GetPointVelocity(b.position+Vector3.right),b.GetRelativePointVelocity(Vector3.right));
        b.AddForce(Vector3.right*2); b.AddRelativeForce(Vector3.up*3);
        b.AddTorque(Vector3.forward*4); b.AddRelativeTorque(Vector3.up);
        b.AddForceAtPosition(Vector3.right,b.position+Vector3.up);
        o.Write("forces",b.GetAccumulatedForce(),b.GetAccumulatedTorque());
        b.Sleep();
        o.Write("sleep",b.IsSleeping());
        b.WakeUp();
        o.Write("wake",b.IsSleeping());
        var scene=Physics.defaultPhysicsScene;
        var results=new RaycastHit[4];
        var colliders=new Collider[4];
        var h=Vector3.one*.1f;
        var q=Quaternion.identity;
        var d=Vector3.down;
        o.Write("scene",scene.IsValid(),scene.IsEmpty(),scene.Equals(scene),scene==g.scene.GetPhysicsScene(),scene!=g.scene.GetPhysicsScene(),
            scene.Raycast(p,d,results,10),scene.SphereCast(p,.1f,d,results,10),scene.BoxCast(p,h,d,results,q,10),
            scene.CapsuleCast(p,p+Vector3.up,.1f,d,results,10),scene.OverlapSphere(b.position,.1f,colliders,-1,QueryTriggerInteraction.UseGlobal),
            scene.OverlapBox(b.position,h,colliders,q),scene.OverlapCapsule(b.position,b.position+Vector3.up,.1f,colliders));
        Object.Destroy(g);
        yield return null;
        Rigidbody Part(float y) {
            var obj=new GameObject();
            obj.transform.position=Vector3.up*y;
            obj.AddComponent<BoxCollider>();
            return obj.AddComponent<Rigidbody>();
        }
        var root=Part(2);
        var torso=Part(3);
        var head=Part(4);
        var hip=torso.gameObject.AddComponent<CharacterJoint>();
        hip.anchor=Vector3.down*.5f;
        hip.connectedBody=root;
        o.Write("articulationJoint",hip.connectedArticulationBody==null);
        var neck=head.gameObject.AddComponent<CharacterJoint>();
        neck.anchor=Vector3.down*.5f;
        neck.connectedBody=torso;
        for(int i=1;i<=2000;i++){
            scene.Simulate(.02f);
            if(i==500||i==2000)o.Write("rag"+i,root.IsSleeping(),torso.IsSleeping(),head.IsSleeping(),root.position,torso.position,head.position);
        }
        foreach(var part in new[]{root,torso,head})Object.Destroy(part.gameObject);
        Object.Destroy(floor.gameObject);
        Physics.simulationMode=mode;
        yield return null;
    }
}
