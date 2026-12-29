using System.Collections;
using UnityEngine;
public static class Constraints {
    public static IEnumerator Run(Oracle o) {
        var before=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        var all=new Rigidbody[6];
        for(int i=0;i<all.Length;i++){
            var g=new GameObject();
            g.transform.position=Vector3.right*i*5;
            g.AddComponent<BoxCollider>();
            var b=all[i]=g.AddComponent<Rigidbody>();
            b.useGravity=false;
            if(i==0)g.AddComponent<FixedJoint>();
            if(i==1)g.AddComponent<HingeJoint>();
            if(i==2){
                var j=g.AddComponent<SpringJoint>();
                j.autoConfigureConnectedAnchor=false;
                j.connectedAnchor=b.position;
                j.spring=10;
                j.damper=1;
            }
            if(i==3)g.AddComponent<ConfigurableJoint>().yMotion=ConfigurableJointMotion.Locked;
            if(i==4)g.AddComponent<ConstantForce>().force=Vector3.up;
            if(i==5)b.collisionDetectionMode=CollisionDetectionMode.Continuous;
            b.linearVelocity=Vector3.up*(i==5?100:i==4?0:1);
        }
        var plate=new GameObject().AddComponent<BoxCollider>();
        plate.size=new Vector3(3,.1f,3);
        plate.transform.position=new Vector3(25,1,0);
        Physics.SyncTransforms();
        for(int i=0;i<10;i++)Physics.Simulate(.02f);
        o.Write("constraints",System.Array.ConvertAll(all,b=>b.position.y));
        foreach(var b in all)Object.Destroy(b.gameObject);
        Object.Destroy(plate.gameObject);
        Physics.simulationMode=before;
        yield return null;
    }
}
