using System.Collections;
using UnityEngine;

public static class Forms {
    public static IEnumerator Run(Oracle o) {
        var g = new GameObject();
        g.AddComponent<BoxCollider>();
        g.transform.rotation = Quaternion.Euler(0,90,0);
        var b = g.AddComponent<Rigidbody>();
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        Physics.SyncTransforms();
        Physics.defaultPhysicsScene.RunSimulationStages(.02f,SimulationStage.All,SimulationOption.SyncTransforms);
        o.Write("stageOptions", b.position);
        Physics.simulationMode = mode;
        b.AddForce(1,2,3);
        b.AddForce(2,3,4,ForceMode.Impulse);
        b.AddTorque(4,5,6);
        b.AddTorque(1,3,2,ForceMode.Impulse);
        o.Write("world", b.GetAccumulatedForce(), b.GetAccumulatedTorque());
        b.AddRelativeForce(2,4,6);
        b.AddRelativeForce(1,2,3,ForceMode.Impulse);
        b.AddRelativeTorque(6,4,2);
        b.AddRelativeTorque(3,2,1,ForceMode.Impulse);
        o.Write("local", b.GetAccumulatedForce(), b.GetAccumulatedTorque());
        o.Write("mask", Physics.CheckBox(Vector3.zero,Vector3.one),
            Physics.CheckBox(Vector3.zero,Vector3.one,Quaternion.identity,1,QueryTriggerInteraction.Ignore),
            Physics.CheckBox(Vector3.zero,Vector3.one,Quaternion.identity,1),
            Physics.CheckBox(Vector3.zero,Vector3.one,Quaternion.identity,2));
        Object.Destroy(g);
        yield return null;
    }
}
