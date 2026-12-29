using System.Collections;
using UnityEngine;

public static class Cooking {
    public static IEnumerator Run(Oracle o) {
        o.Write("constructor",new MeshCollider()==null);
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var mesh=cube.GetComponent<MeshFilter>().sharedMesh;
        cube.SetActive(false);
        var options=MeshColliderCookingOptions.CookForFasterSimulation|MeshColliderCookingOptions.EnableMeshCleaning|
            MeshColliderCookingOptions.UseFastMidphase|MeshColliderCookingOptions.WeldColocatedVertices;
        o.Write("flags",(int)MeshColliderCookingOptions.None,(int)MeshColliderCookingOptions.CookForFasterSimulation,
            (int)MeshColliderCookingOptions.EnableMeshCleaning,(int)MeshColliderCookingOptions.UseFastMidphase,
            (int)MeshColliderCookingOptions.WeldColocatedVertices);
        foreach(bool convex in new[]{false,true}) {
            var g=new GameObject();
            var c=g.AddComponent<MeshCollider>();
            if(!convex)o.Write("defaults",c.convex,(int)c.cookingOptions,c.sharedMesh==null);
            Physics.BakeMesh(mesh.GetEntityId(),convex,options);
            c.convex=convex;
            c.cookingOptions=options;
            c.sharedMesh=mesh;
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.position=Vector3.up*3;
            var b=sphere.AddComponent<Rigidbody>();
            Physics.SyncTransforms();
            for(int i=0;i<200;i++)Physics.Simulate(.02f);
            o.Write(convex?"convex":"triangles",c.convex,(int)c.cookingOptions,c.sharedMesh==mesh,b.position.y);
            g.SetActive(false);sphere.SetActive(false);
            Object.Destroy(g);Object.Destroy(sphere);
        }
        Object.Destroy(cube);
        Physics.simulationMode=mode;
        yield return null;
    }
}
