using UnityEngine;
using System.Collections.Generic;

static class MeshChoice {
    public static void Sample(Oracle o,Camera cam) {
        foreach(var other in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
        var g=new GameObject("Mesh choice");
        var p=g.AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=p.main;m.startSpeed=0;m.startLifetime=10;
        var shape=p.shape;shape.enabled=false;
        var em=p.emission;em.enabled=false;
        var r=g.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Mesh;
        r.sharedMaterial=new Material(Shader.Find("Unlit/Color")){color=Color.red};
        var one=new Mesh();var two=new Mesh();
        one.vertices=new[]{Vector3.left,Vector3.up,Vector3.right};
        two.vertices=new[]{Vector3.left,Vector3.right,Vector3.down};
        one.triangles=two.triangles=new[]{0,1,2};
        r.SetMeshes(new[]{one,two});
        r.meshDistribution=ParticleSystemMeshDistribution.NonUniformRandom;
        r.SetMeshWeightings(new[]{1f,0f});
        var data=new List<float>();
        var meshes=new Mesh[2];var weights=new float[2];
        data.Add(r.meshCount);data.Add(r.GetMeshes(meshes));data.Add(meshes[1]==two?1:0);
        data.Add(r.GetMeshWeightings(weights));data.AddRange(weights);
        p.AllocateMeshIndexAttribute();
        var ep=new ParticleSystem.EmitParams{meshIndex=1,position=Vector3.right};
        p.Emit(ep,1);
        ep.ResetMeshIndex();ep.position=Vector3.left;p.Emit(ep,1);
        p.Simulate(.01f,false,false,false);
        o.Picture("meshChoice",cam,1280,720);
        var a=new ParticleSystem.Particle[2];
        var mesh=new Mesh();
        void Read(){
            data.Add(p.GetParticles(a));
            foreach(var q in a)data.Add(q.GetMeshIndex(p));
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            data.Add(mesh.vertexCount);
            foreach(var v in mesh.vertices){data.Add(v.x);data.Add(v.y);}
        }
        Read();
        a[1].SetMeshIndex(1);
        p.SetParticles(a);
        p.Simulate(.01f,false,false,false);
        Read();
        o.Write("meshChoice",data.ToArray());
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);data.Clear();
        one.normals=new[]{Vector3.back,Vector3.back,Vector3.back};
        one.colors=new[]{Color.red,Color.green,Color.blue};
        r.renderMode=ParticleSystemRenderMode.Billboard;
        shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Mesh;
        shape.mesh=one;shape.meshShapeType=ParticleSystemMeshShapeType.Vertex;
        shape.meshSpawnMode=ParticleSystemShapeMultiModeValue.BurstSpread;
        shape.normalOffset=.25f;shape.useMeshColors=true;
        m.startSpeed=2;
        var verts=new ParticleSystem.Particle[6];
        p.Emit(6);data.Add(p.GetParticles(verts));
        foreach(var q in verts){
            var c=q.startColor;
            data.AddRange(new[]{q.position.x,q.position.y,q.position.z,q.velocity.z,c.r,c.g,c.b});
        }
        o.Write("meshEmit",data.ToArray());
    }
}
