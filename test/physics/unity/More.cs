using UnityEngine;
using UnityEngine.LowLevelPhysics;
using System.Collections;

public class ControllerLog:MonoBehaviour {
    public ControllerColliderHit last;
    void OnControllerColliderHit(ControllerColliderHit hit) { last=hit; }
}
public static class More {
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        var scene=Physics.defaultPhysicsScene;
        var g=new GameObject();
        var c=g.AddComponent<BoxCollider>();
        var rb=g.AddComponent<Rigidbody>();
        rb.useGravity=false;
        Physics.SyncTransforms();
        var qp=new QueryParameters(12,true,QueryTriggerInteraction.Ignore,true);
        o.Write("queryArgs",qp.layerMask,qp.hitMultipleFaces,qp.hitTriggers==QueryTriggerInteraction.Ignore,qp.hitBackfaces);
        var contact=new Collision();
        var hit=new ControllerColliderHit();
        o.Write("empty",contact.contactCount,hit.moveLength);
        o.Write("geometry",(int)c.GeometryHolder.Type,c.GetGeometry<BoxGeometry>().HalfExtents);
        o.Write("material",c.material.staticFriction,c.sharedMaterial==c.material);
        c.Raycast(new Ray(Vector3.up*2,Vector3.down),out var ray,5);
        o.Write("hitExtra",ray.colliderEntityId==c.GetEntityId(),ray.lightmapCoord);
        using(var scope=new PhysicsSceneLoadScope(scene))o.Write("scope",scope.scene==scene);
        var info=Physics.GetCurrentIntegrationInfo();
        o.Write("integration",info.id,info.name,info.isFallback);
        rb.centerOfMass=Vector3.up;
        rb.inertiaTensor=Vector3.one;
        rb.ResetCenterOfMass();
        rb.ResetInertiaTensor();
        o.Write("reset",rb.centerOfMass,rb.inertiaTensor,rb.automaticCenterOfMass,rb.automaticInertiaTensor);
        rb.AddExplosionForce(10,Vector3.left*2,5);
        o.Write("explosion",rb.GetAccumulatedForce());
        scene.RunSimulationStages(.02f,SimulationStage.All);
        rb.PublishTransform();
        o.Write("stages",rb.position,g.transform.position);
        scene.InterpolateBodies();
        scene.ResetInterpolationPoses();
        scene.ReleaseLastSimulationStepBuffers();
        rb.isKinematic=true;
        rb.MovePosition(Vector3.up);
        rb.MoveRotation(Quaternion.Euler(0,45,0));
        scene.Simulate(.02f);
        o.Write("move1",rb.position,rb.rotation);
        rb.Move(Vector3.right*2,Quaternion.identity);
        scene.Simulate(.02f);
        o.Write("move2",rb.position,rb.rotation);
        Object.Destroy(g);
        yield return null;
        var world=new GameObject().AddComponent<BoxCollider>();
        world.size=new Vector3(10,1,10);
        world.center=Vector3.down*.5f;
        var player=new GameObject();
        player.transform.position=Vector3.up*2+Vector3.right;
        var log=player.AddComponent<ControllerLog>();
        var cc=player.AddComponent<CharacterController>();
        cc.Move(Vector3.down*2);
        var h=log.last;
        o.Write("controllerHit",h.collider==world,h.controller==cc,h.gameObject==world.gameObject,h.transform==world.transform,h.rigidbody==null,h.point,h.normal,h.moveDirection,h.moveLength);
        Object.Destroy(player);
        Object.Destroy(world.gameObject);
        Physics.simulationMode=mode;
        yield return null;
    }
}
