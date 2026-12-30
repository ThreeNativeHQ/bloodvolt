// The collider that CreatePrimitive adds: its kind, its size and where a ray hits it (PRD-019).
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class Primitives {
    static string N(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    public static IEnumerator Run(Oracle o) {
        var all=new List<object>();
        var types=new[]{PrimitiveType.Sphere,PrimitiveType.Capsule,PrimitiveType.Cylinder,PrimitiveType.Cube,PrimitiveType.Plane,PrimitiveType.Quad};
        for(int i=0;i<types.Length;i++) {
            var g=GameObject.CreatePrimitive(types[i]);
            g.transform.position=new Vector3(100+i*20,0,0);
            Physics.SyncTransforms();
            var size=g.GetComponent<Collider>().bounds.size;
            // Off the middle, so that a box, a ball and a capsule give different distances.
            var from=g.transform.position+new Vector3(0.3f,5,0);
            var direction=Vector3.down;
            if(types[i]==PrimitiveType.Quad) { from=g.transform.position+new Vector3(0.3f,0,-5); direction=Vector3.forward; }
            var hit=Physics.Raycast(from,direction,out RaycastHit h,20);
            all.Add($"{(g.GetComponent<BoxCollider>()!=null?1:0)}{(g.GetComponent<SphereCollider>()!=null?1:0)}{(g.GetComponent<CapsuleCollider>()!=null?1:0)}{(g.GetComponent<MeshCollider>()!=null?1:0)} {N(size.x)} {N(size.y)} {N(size.z)} {N(hit?h.distance:-1)}");
            Object.DestroyImmediate(g);
        }
        // The material of a particle renderer, set before the system has drawn anything.
        var burst=new GameObject("burst").AddComponent<ParticleSystem>();
        var paint=new Material(Shader.Find("Sprites/Default"));
        burst.GetComponent<ParticleSystemRenderer>().material=paint;
        all.Add(burst.GetComponent<ParticleSystemRenderer>().sharedMaterial==paint?"particle material":"other material");
        Object.DestroyImmediate(burst.gameObject);
        o.Write("primitives",all);
        yield break;
    }
}
