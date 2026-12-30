using UnityEngine;
using System.Collections.Generic;

static class Motion {
    public static void Sample(Oracle o,Camera cam) {
        var g=new GameObject("Motion");
        var p=g.AddComponent<ParticleSystem>();
        void Reset(){p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);}
        Reset();
        var main=p.main; main.startLifetime=10;main.startSpeed=0;
        var shape=p.shape;shape.enabled=false;
        var em=p.emission;em.enabled=false;
        var a=new ParticleSystem.Particle[1];
        var data=new List<float>();
        void V(Vector3 v){data.Add(v.x);data.Add(v.y);data.Add(v.z);}
        void Read(){p.GetParticles(a);V(a[0].position);V(a[0].velocity);}
        var size=p.sizeBySpeed;
        size.enabled=true;size.separateAxes=true;
        size.x=.5f;size.y=1.5f;size.z=2;
        var spin=p.rotationBySpeed;
        spin.enabled=true;spin.separateAxes=true;
        spin.x=.1f;spin.y=.2f;spin.z=.3f;
        var limit=p.limitVelocityOverLifetime;
        limit.enabled=true;limit.separateAxes=true;limit.dampen=1;
        limit.limitX=1;limit.limitY=2;limit.limitZ=3;
        p.Emit(new ParticleSystem.EmitParams{velocity=new Vector3(4,-5,6)},1);
        for(int i=0;i<300;i++) {
            if(i==150){
                size.xMultiplier=2;size.yMultiplier=3;size.zMultiplier=4;
                spin.xMultiplier=.2f;spin.yMultiplier=.4f;spin.zMultiplier=.6f;
                limit.limitXMultiplier=.5f;limit.limitYMultiplier=1;limit.limitZMultiplier=1.5f;
            }
            p.Simulate(1f/64,false,false,false);
            Read();V(a[0].GetCurrentSize3D(p));V(a[0].rotation3D);
        }
        o.Write("speedAxes",data.ToArray());
        Reset();data.Clear();
        size.separateAxes=false;size.sizeMultiplier=3;
        spin.enabled=false;limit.enabled=false;
        main.startRotation=.5f;main.flipRotation=1;
        main.simulationSpace=ParticleSystemSimulationSpace.Custom;
        var space=new GameObject("Space").transform;
        space.position=new Vector3(-1,2,3);
        main.customSimulationSpace=space;
        g.transform.position=new Vector3(4,1,-2);
        p.Emit(1);p.Simulate(.01f,false,false,false);
        Read();V(a[0].GetCurrentSize3D(p));V(a[0].rotation3D);
        Reset();size.enabled=false;
        main.simulationSpace=ParticleSystemSimulationSpace.Local;
        main.startRotation=0;main.flipRotation=0;main.startSpeed=2;
        em.enabled=true;em.rateOverTime=0;
        em.SetBursts(new[]{new ParticleSystem.Burst(0,2)});
        em.SetBurst(0,new ParticleSystem.Burst(0,5));
        p.Simulate(.1f,false,true,false);
        data.Add(p.particleCount);
        Reset();em.enabled=false;
        shape.enabled=true;shape.radius=2;shape.radiusThickness=0;
        shape.shapeType=ParticleSystemShapeType.Circle;
        shape.arcMode=ParticleSystemShapeMultiModeValue.Loop;
        shape.arcSpeed=.5f;shape.arcSpread=.125f;
        for(int i=0;i<2;i++){
            if(i==1){
                var edge=new GameObject("Edge").AddComponent<ParticleSystem>();
                p=edge; Reset(); shape=p.shape;
                var edgeMain=p.main;edgeMain.startSpeed=2;
                var edgeEmission=p.emission;edgeEmission.enabled=false;
                shape.enabled=true;shape.radius=2;
                shape.shapeType=ParticleSystemShapeType.SingleSidedEdge;
                shape.radiusMode=ParticleSystemShapeMultiModeValue.Loop;
                shape.radiusSpeed=.5f;shape.radiusSpread=.125f;
            }
            Reset();
            for(int j=0;j<6;j++){
                if(j==3){if(i==0)shape.arcSpeedMultiplier=1;else shape.radiusSpeedMultiplier=1;}
                p.Simulate(.29f,false,false,false);
                p.Clear();p.Emit(1);Read();
            }
        }
        o.Write("spaceAndShape",data.ToArray());
        p=g.GetComponent<ParticleSystem>();shape=p.shape;
        Reset();shape.enabled=false;data.Clear();
        main.startSpeed=0;main.startSize=2;limit.enabled=true;limit.separateAxes=false;limit.limit=100;
        limit.drag=.5f;
        for(int i=0;i<8;i++){
            Reset();main.startSize=i>=4?1:2;limit.multiplyDragByParticleSize=(i&1)!=0;limit.multiplyDragByParticleVelocity=(i&2)!=0;
            p.Emit(new ParticleSystem.EmitParams{velocity=new Vector3(3,4,0)},1);
            for(int j=0;j<5;j++){
                if(j==2)limit.dragMultiplier=1;
                p.Simulate(1f/64,false,false,false);
                Read();
            }
            limit.dragMultiplier=.5f;
        }
        o.Write("dragSteps",data.ToArray());
        Reset();limit.enabled=false;data.Clear();
        var v=p.velocityOverLifetime;
        v.enabled=true;v.space=ParticleSystemSimulationSpace.Local;
        v.orbitalOffsetX=.2f;v.orbitalOffsetY=.3f;v.orbitalOffsetZ=.4f;
        v.orbitalX=1;v.orbitalY=0;v.orbitalZ=0;
        p.Emit(new ParticleSystem.EmitParams {position=Vector3.one},1);
        for(int i=0;i<300;i++){
            if(i==100){
                v.orbitalXMultiplier=0;v.orbitalY=.5f;v.orbitalOffsetZMultiplier=.1f;
            }
            if(i==200){
                v.orbitalYMultiplier=0;v.orbitalZMultiplier=.25f;
                v.orbitalOffsetXMultiplier=.1f;v.orbitalOffsetYMultiplier=.2f;
                v.radialMultiplier=.1f;
            }
            p.Simulate(1f/64,false,false,false);
            p.GetParticles(a);V(a[0].position);
        }
        o.Write("orbitAxes",data.ToArray());
        Reset();v.enabled=false;data.Clear();
        var sheet=p.textureSheetAnimation;
        var atlas=new Texture2D(32,16);
        var r=g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=new Material(Shader.Find("Unlit/Texture")){mainTexture=atlas};
        Sprite Frame(int x,int y)=>Sprite.Create(atlas,new Rect(x,y,8,8),new Vector2(.5f,.5f),8,0,SpriteMeshType.FullRect);
        var first=Frame(0,0);var last=Frame(24,8);
        sheet.enabled=true;sheet.mode=ParticleSystemAnimationMode.Sprites;
        sheet.AddSprite(first);sheet.AddSprite(first);sheet.AddSprite(first);
        sheet.SetSprite(2,last);sheet.RemoveSprite(1);
        data.Add(sheet.spriteCount);data.Add(sheet.GetSprite(1)==last?1:0);
        var mesh=new Mesh();
        foreach(float frame in new[]{.1f,.6f}){
            Reset();sheet.frameOverTime=frame;
            p.Emit(1);p.Simulate(.01f,false,false,false);
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            foreach(var uv in mesh.uv) { data.Add(uv.x);data.Add(uv.y); }
        }
        o.Write("spriteTiles",data.ToArray());
        Reset();sheet.enabled=false;data.Clear();
        g.transform.position=Vector3.zero;main.startSize=.1f;
        var gate=p.trigger;gate.enabled=true;
        gate.inside=gate.enter=gate.exit=gate.outside=ParticleSystemOverlapAction.Callback;
        gate.colliderQueryMode=ParticleSystemColliderQueryMode.All;
        var box=new GameObject("Near").AddComponent<BoxCollider>();
        var far=new GameObject("Far").AddComponent<BoxCollider>();
        far.transform.position=Vector3.up*10;
        Physics.SyncTransforms();
        gate.AddCollider(far);gate.SetCollider(0,box);
        p.Emit(new ParticleSystem.EmitParams {position=Vector3.zero},1);
        p.Emit(new ParticleSystem.EmitParams {position=Vector3.left*5},1);
        var callback=g.AddComponent<ParticleTriggerProbe>();
        callback.p=p;callback.box=box;callback.data=data;
        for(int i=0;i<2;i++){
            p.Simulate(.01f,false,false,false);
            p.GetParticles(a);data.Add(a[0].position.x);
        }
        o.Write("triggerEvents",data.ToArray());
    }
}
