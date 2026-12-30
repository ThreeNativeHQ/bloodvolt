using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Emitter shapes that come from renderers and sprites, and the direction controls.
public static class Shapes {
    public static IEnumerator Run(Oracle o) {
        var p=new GameObject("Shapes").AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        p.useAutoRandomSeed=false; p.randomSeed=42;
        var main=p.main; main.startLifetime=10; main.startSpeed=2; main.startSize=1; main.maxParticles=10000;
        var em=p.emission; em.enabled=false;
        var shape=p.shape;
        var a=new ParticleSystem.Particle[10000];
        var data=new List<float>();
        void V(Vector3 v){data.Add(v.x);data.Add(v.y);data.Add(v.z);}
        // The particles of one Emit, in the order of their positions: the order in the buffer is not part of the API.
        void Dump(int n,bool rotations) {
            // The spawn position over vertices continues from one Emit to the next. A Stop puts it back.
            p.Simulate(.01f,false,false,false); p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.Emit(n);
            int c=p.GetParticles(a);
            var list=new List<ParticleSystem.Particle>();
            for(int i=0;i<c;i++) list.Add(a[i]);
            list.Sort((x,y)=>{ var u=x.position; var w=y.position; int k=Mathf.Round(u.x*1000).CompareTo(Mathf.Round(w.x*1000)); if(k==0)k=Mathf.Round(u.y*1000).CompareTo(Mathf.Round(w.y*1000)); if(k==0)k=Mathf.Round(u.z*1000).CompareTo(Mathf.Round(w.z*1000)); return k; });
            data.Add(c);
            foreach(var q in list) { V(q.position); V(q.velocity); if(rotations) V(q.rotation3D); }
        }
        var mesh=new Mesh();
        mesh.vertices=new[]{new Vector3(1,0,0),new Vector3(0,1,0),new Vector3(0,0,1),new Vector3(-1,-1,0),new Vector3(2,1,1),new Vector3(0,-2,1)};
        mesh.normals=new[]{Vector3.right,Vector3.up,Vector3.forward,new Vector3(-1,-1,0).normalized,new Vector3(1,1,1).normalized,Vector3.down};
        mesh.subMeshCount=2;
        mesh.SetTriangles(new[]{0,1,2},0);
        mesh.SetTriangles(new[]{3,4,5},1);
        shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Mesh; shape.mesh=mesh;
        shape.meshShapeType=ParticleSystemMeshShapeType.Vertex;
        shape.meshSpawnMode=ParticleSystemShapeMultiModeValue.BurstSpread;
        shape.alignToDirection=true; main.startRotation=.5f;
        Dump(6,true);
        shape.alignToDirection=false; main.startRotation=0;
        o.Write("aligned",data.ToArray()); data.Clear();
        // Which vertices take births under each submesh choice.
        shape.meshSpawnMode=ParticleSystemShapeMultiModeValue.Random;
        foreach(var index in new[]{1,0,-1}) {
            shape.useMeshMaterialIndex=index>=0; shape.meshMaterialIndex=Mathf.Max(0,index);
            p.Clear(); p.Emit(200);
            int c=p.GetParticles(a); data.Add(c);
            foreach(var v in mesh.vertices) { bool seen=false; for(int i=0;i<c;i++) if((a[i].position-v).sqrMagnitude<1e-6f) seen=true; data.Add(seen?1:0); }
        }
        o.Write("material",data.ToArray()); data.Clear();
        // One particle at a time: the spawn position walks the vertices whatever the speed says.
        foreach(var mode in new[]{ParticleSystemShapeMultiModeValue.Loop,ParticleSystemShapeMultiModeValue.PingPong})
        foreach(var speed in new[]{0f,5f}) {
            shape.meshSpawnMode=mode; shape.meshSpawnSpeed=speed;
            p.Simulate(.01f,false,false,false); p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            for(int j=0;j<14;j++) { p.Clear(); p.Emit(1); p.GetParticles(a); V(a[0].position); p.Simulate(.29f,false,false,false); }
        }
        o.Write("spawnSpeed",data.ToArray()); data.Clear();
        shape.meshSpawnMode=ParticleSystemShapeMultiModeValue.BurstSpread;
        // The vertices of another object, with its transform.
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        var source=new GameObject("Source");
        source.transform.position=new Vector3(3,-1,2); source.transform.rotation=Quaternion.Euler(0,90,0); source.transform.localScale=new Vector3(2,1,1);
        source.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=source.AddComponent<MeshRenderer>();
        p.transform.position=new Vector3(1,0,0);
        shape.shapeType=ParticleSystemShapeType.MeshRenderer; shape.meshRenderer=renderer; Dump(6,false);
        main.simulationSpace=ParticleSystemSimulationSpace.World; Dump(6,false); main.simulationSpace=ParticleSystemSimulationSpace.Local;
        o.Write("meshRenderer",data.ToArray()); data.Clear();
        var skin=new GameObject("Skin");
        skin.transform.position=new Vector3(-2,1,0); skin.transform.rotation=Quaternion.Euler(90,0,0);
        var skinned=skin.AddComponent<SkinnedMeshRenderer>(); skinned.sharedMesh=mesh;
        shape.shapeType=ParticleSystemShapeType.SkinnedMeshRenderer; shape.skinnedMeshRenderer=skinned; Dump(6,false);
        main.simulationSpace=ParticleSystemSimulationSpace.World; Dump(6,false); main.simulationSpace=ParticleSystemSimulationSpace.Local;
        o.Write("skinned",data.ToArray()); data.Clear();
        var atlas=new Texture2D(32,16);
        var sprite=Sprite.Create(atlas,new Rect(0,0,16,8),new Vector2(.25f,.5f),8,0,SpriteMeshType.FullRect);
        data.Add(sprite.vertices.Length);
        shape.shapeType=ParticleSystemShapeType.Sprite; shape.sprite=sprite; Dump(4,false);
        o.Write("sprite",data.ToArray()); data.Clear();
        var holder=new GameObject("Holder");
        holder.transform.position=new Vector3(0,2,0); holder.transform.rotation=Quaternion.Euler(0,0,90);
        var sr=holder.AddComponent<SpriteRenderer>(); sr.sprite=sprite;
        shape.shapeType=ParticleSystemShapeType.SpriteRenderer; shape.spriteRenderer=sr; Dump(4,false);
        o.Write("spriteRenderer",data.ToArray()); data.Clear();
        // Populations of the direction and position controls.
        p.transform.position=Vector3.zero;
        void Stats(int n) {
            // Ten seeds of n: the mean of all of them.
            int c=0;
            double ax=0,ay=0,az=0,vx=0,vy=0,vz=0,radius=0,along=0;
            for(uint seed=0;seed<10;seed++) {
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.randomSeed=42+seed; p.Emit(n);
            int got=p.GetParticles(a); c+=got;
            for(int i=0;i<got;i++) {
                var x=a[i].position; var v=a[i].velocity;
                ax+=Mathf.Abs(x.x); ay+=Mathf.Abs(x.y); az+=Mathf.Abs(x.z);
                vx+=Mathf.Abs(v.x); vy+=Mathf.Abs(v.y); vz+=Mathf.Abs(v.z);
                radius+=x.magnitude;
                along+=Vector3.Dot(x.normalized,v.normalized);
            }
            }
            data.Add(c); V(new Vector3((float)(ax/c),(float)(ay/c),(float)(az/c))); V(new Vector3((float)(vx/c),(float)(vy/c),(float)(vz/c))); data.Add((float)(radius/c)); data.Add((float)(along/c));
            p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear); p.randomSeed=42;
        }
        shape.shapeType=ParticleSystemShapeType.SingleSidedEdge; shape.radius=1;
        foreach(var k in new[]{.5f,1f}) { shape.randomDirectionAmount=k; Stats(10000); }
        shape.randomDirectionAmount=0;
        foreach(var k in new[]{.5f,1f}) { shape.sphericalDirectionAmount=k; Stats(10000); }
        shape.sphericalDirectionAmount=0;
        foreach(var k in new[]{.5f,2f}) { shape.randomPositionAmount=k; Stats(10000); }
        shape.randomPositionAmount=0;
        o.Write("directions",data.ToArray()); data.Clear();
        // The moving place over mesh edges.
        shape.shapeType=ParticleSystemShapeType.Mesh; shape.meshShapeType=ParticleSystemMeshShapeType.Edge; shape.meshSpawnMode=ParticleSystemShapeMultiModeValue.Loop;
        foreach(var speed in new[]{.5f,2f}) {
            shape.meshSpawnSpeedMultiplier=speed; shape.meshSpawnSpread=speed>1?.17f:0;
            p.Simulate(.01f,false,false,false); p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            for(int i=0;i<10;i++){ p.Simulate(.125f,false,i==0,false); p.Clear(); p.Emit(1); p.GetParticles(a); V(a[0].position); }
        }
        o.Write("edgeSpeed",data.ToArray()); data.Clear();
        shape.shapeType=ParticleSystemShapeType.BoxShell; shape.scale=new Vector3(2,2,2);
        foreach(var t in new[]{new Vector3(0,0,0),new Vector3(.5f,.5f,.5f),new Vector3(1,.2f,0)}) { shape.boxThickness=t; Stats(10000); }
        shape.shapeType=ParticleSystemShapeType.BoxEdge;
        foreach(var t in new[]{new Vector3(0,0,0),new Vector3(.5f,.5f,.5f)}) { shape.boxThickness=t; Stats(10000); }
        o.Write("thickness",data.ToArray()); data.Clear();
        yield return null;
        Object.Destroy(p.gameObject);
    }
}
