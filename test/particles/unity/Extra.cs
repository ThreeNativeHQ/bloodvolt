using UnityEngine;
using System.Collections.Generic;

static class Extra {
    public static void Sample(Oracle o,Camera cam) {
        foreach(var other in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
        var g=new GameObject("Lamp");
        var p=g.AddComponent<ParticleSystem>();
        var r=g.GetComponent<ParticleSystemRenderer>();
        void Stop(){p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);}
        Stop();
        var m=p.main;m.startSpeed=0;m.startLifetime=10;m.startSize=2;
        var s=p.shape;s.enabled=false;
        var e=p.emission;e.enabled=false;
        var template=new GameObject("Template").AddComponent<Light>();
        template.type=LightType.Point;template.range=4;template.intensity=2;
        template.transform.position=Vector3.down*15;
        var l=p.lights;
        l.enabled=true;l.light=template;l.ratio=1;l.maxLights=2;l.range=.75f;l.intensity=1.5f;
        l.sizeAffectsRange=true;l.alphaAffectsIntensity=true;l.useParticleColor=true;
        m.startColor=new Color(1,.5f,0,.5f);
        p.Emit(new ParticleSystem.EmitParams{position=Vector3.right},3);
        p.Simulate(.1f,false,false,false);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        RenderSettings.reflectionIntensity=0;
        var wall=GameObject.CreatePrimitive(PrimitiveType.Quad);
        wall.transform.position=Vector3.forward*2;
        wall.transform.localScale=Vector3.one*3;
        var paint=new Material(Shader.Find("Standard"));
        paint.SetFloat("_Glossiness",0);
        wall.GetComponent<MeshRenderer>().sharedMaterial=paint;
        r.renderMode=ParticleSystemRenderMode.None;
        o.Picture("lamps",cam,1280,720);
        Stop();
        l.useRandomDistribution=false;l.ratio=.5f;l.maxLights=4;
        l.rangeMultiplier=.5f;l.intensityMultiplier=.75f;
        p.Emit(new ParticleSystem.EmitParams{position=Vector3.right},4);
        p.Simulate(.1f,false,false,false);
        o.Picture("lampScale",cam,1280,720);
        r.renderMode=ParticleSystemRenderMode.Billboard;
        wall.SetActive(false);
        var lights=new List<float>();
        foreach(var item in Resources.FindObjectsOfTypeAll<Light>()){
            if(item==template || !item.gameObject.scene.IsValid())continue;
            lights.AddRange(new[]{item.transform.position.x,item.range,item.intensity,item.color.g});
        }
        o.Write("lamps",lights.ToArray());
        Stop();
        l.enabled=false;
        r.sharedMaterial=new Material(Shader.Find("Unlit/Color")){color=Color.white};
        m.startSize=1;
        m.startColor=Color.white;
        p.Emit(2);
        p.Simulate(.1f,false,false,false);
        var list=new List<ParticleSystemVertexStream>{ ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV };
        r.SetActiveVertexStreams(list);
        list.Clear();r.GetActiveVertexStreams(list);
        var streams=new List<int>{r.activeVertexStreamsCount};
        foreach(var key in list)streams.Add((int)key);
        var mesh=new Mesh();
        r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
        streams.Add(mesh.colors32.Length);streams.Add(mesh.uv.Length);streams.Add(mesh.normals.Length);
        r.SetActiveTrailVertexStreams(list);
        list.Clear();r.GetActiveTrailVertexStreams(list);
        streams.Add(r.activeTrailVertexStreamsCount);
        foreach(var key in list)streams.Add((int)key);
        o.Write("streams",streams.ToArray());
        Texture2D verts=null,indices=null;
        var bake=new List<float>();
        foreach(var opt in new[]{ParticleSystemBakeTextureOptions.PerVertex,ParticleSystemBakeTextureOptions.PerParticle}){
            int n=r.BakeTexture(ref verts,ref indices,cam,opt);
            bake.Add(n);
            foreach(var t in new[]{verts,indices}){
                if(t==null){bake.Add(-1);continue;}
                bake.AddRange(new[]{(float)t.width,t.height,(float)t.format});
                if(t.isReadable) for(int i=0;i<Mathf.Min(t.width,8);i++){
                    var c=t.GetPixel(i,0);
                    bake.AddRange(new[]{c.r,c.g,c.b,c.a});
                }
            }
        }
        o.Write("bakeTexture",bake.ToArray());
        var layouts=new List<float>();
        foreach(int count in new[]{1,3,15,16,17,21,22,31,32,33,50,64,100,1000}) {
            p.Clear(); p.Emit(count); p.Simulate(.01f,false,false,false);
            Texture2D data=null,ids=null;
            int n=r.BakeTexture(ref data,ref ids,cam,ParticleSystemBakeTextureOptions.PerVertex);
            layouts.AddRange(new[]{(float)n,data.width,data.height,ids.width,ids.height});
            if(count==1)for(int i=0;i<24;i++)layouts.Add(data.GetPixel(i%data.width,i/data.width).r);
        }
        o.Write("layouts",layouts.ToArray());
        Stop();
        var a=new ParticleSystem.Particle[4];
        m.startRotation=.5f;
        var mp=new Mesh();
        r.renderMode=ParticleSystemRenderMode.Mesh;
        r.mesh=mp;
        p.AllocateAxisOfRotationAttribute();
        p.AllocateMeshIndexAttribute();
        p.AllocateCustomDataAttribute(ParticleSystemCustomData.Custom1);
        var ep=new ParticleSystem.EmitParams{axisOfRotation=Vector3.right,meshIndex=0};
        p.Emit(ep,1);
        p.GetParticles(a);
        o.Write("attrs",a[0].axisOfRotation,a[0].GetMeshIndex(p),a[0].rotation);
        Stop();
        r.renderMode=ParticleSystemRenderMode.Billboard;
        var spins=new List<float>();
        m.startRotation3D=true;m.startSize3D=true;
        m.startRotationXMultiplier=.1f;m.startRotationYMultiplier=.2f;m.startRotationZMultiplier=.3f;
        m.startSizeXMultiplier=2;m.startSizeYMultiplier=3;m.startSizeZMultiplier=4;
        p.Emit(1);p.Simulate(.01f,false,false,false);
        p.GetParticles(a);
        o.Write("main3d",a[0].rotation3D,a[0].startSize3D,p.has3DParticleRotations,p.hasNonUniformParticleSizes);
        Stop();
        p=new GameObject("Delayed").AddComponent<ParticleSystem>();
        Stop();
        m=p.main;
        e=p.emission;
        s=p.shape;
        m.startLifetime=10;
        m.loop=false;m.duration=1;m.startDelay=.5f;m.startDelayMultiplier=.25f;
        e.enabled=true;e.rateOverTimeMultiplier=8;
        for(int i=0;i<12;i++) {
            p.Simulate(.125f,false,i==0,false);
            spins.Add(p.particleCount);spins.Add(p.time);spins.Add(p.totalTime);
        }
        o.Write("delay",spins.ToArray());
        Stop();
        e.enabled=false;
        p.randomSeed=42;
        m.startSpeed=2;m.maxParticles=10000;m.startDelay=0;m.loop=true;
        s.enabled=true;s.shapeType=ParticleSystemShapeType.Circle;
        s.radius=1;s.radiusThickness=0;s.arc=180;
        s.arcMode=ParticleSystemShapeMultiModeValue.BurstSpread;
        s.rotation=new Vector3(0,90,0);
        var spread=new List<float>();
        p.Emit(new ParticleSystem.EmitParams{position=Vector3.right,applyShapeToPosition=true},4);
        p.GetParticles(a);
        foreach(var q in a) foreach(var v in new[]{q.position,q.velocity})for(int j=0;j<3;j++)spread.Add(v[j]);
        o.Write("arc",spread.ToArray());
        var dist=new List<float>();
        var batch=new ParticleSystem.Particle[10000];
        s.rotation=Vector3.zero;s.arc=360;s.arcMode=ParticleSystemShapeMultiModeValue.Random;
        s.radiusThickness=1;s.boxThickness=Vector3.zero;s.length=2;s.donutRadius=.25f;
        foreach(var kind in new[]{ParticleSystemShapeType.BoxShell,ParticleSystemShapeType.BoxEdge,ParticleSystemShapeType.Rectangle,ParticleSystemShapeType.SingleSidedEdge,ParticleSystemShapeType.Donut,ParticleSystemShapeType.ConeVolume}){
            // Ten seeds of 10,000: one standard deviation of one seed is near 1% of a mean.
            int count=0;
            double rad=0,z=0,forward=0;
            for(uint seed=0;seed<10;seed++) {
                p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);s.shapeType=kind;
                p.randomSeed=42+seed;
                p.Emit(10000);
                int n=p.GetParticles(batch);count+=n;
                for(int i=0;i<n;i++){var q=batch[i];rad+=q.position.sqrMagnitude;z+=Mathf.Abs(q.position.z);forward+=Mathf.Abs(q.velocity.z);}
            }
            dist.AddRange(new[]{(float)count,(float)(rad/count),(float)(z/count),(float)(forward/count)});
        }
        o.Write("solids",dist.ToArray());
    }
}
