using UnityEngine;
using System.Collections;
public static class Loop {
    public static IEnumerator Run(Oracle o) {
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.FixedUpdate;
        var g=new GameObject();
        var c=g.AddComponent<BoxCollider>();
        var b=g.AddComponent<Rigidbody>();
        b.useGravity=false;
        b.mass=2;
        var f=g.AddComponent<ConstantForce>();
        f.force=Vector3.right*4;
        var clone=Object.Instantiate(g);
        clone.transform.position=Vector3.up*5;
        clone.GetComponent<Rigidbody>().mass=4;
        clone.GetComponent<BoxCollider>().size=Vector3.one*2;
        yield return new WaitForFixedUpdate();
        o.Write("loop",b.mass,c.size,b.linearVelocity,clone.GetComponent<Rigidbody>().linearVelocity,clone.GetComponent<BoxCollider>().size);
        Object.Destroy(clone);
        Object.Destroy(g);
        Physics.simulationMode=mode;
        yield return null;
    }
}
