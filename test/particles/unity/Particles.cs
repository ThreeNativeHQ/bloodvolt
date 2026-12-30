using UnityEngine;
using System.Collections;

public static class Particles {
    public static IEnumerator Run(Oracle o) {
        var go = new GameObject("Emitter");
        var p = go.AddComponent<ParticleSystem>();
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        p.randomSeed = 42;
        var main = p.main;
        main.maxParticles = 10000;
        main.startLifetime = 10;
        main.startSpeed = 2;
        main.startSize = 2;
        main.startColor = Color.yellow;
        var shape = p.shape;
        shape.enabled = false;
        var emission = p.emission;
        emission.enabled = false;
        var velocity = p.velocityOverLifetime;
        velocity.enabled = true;
        velocity.x = 1;
        var size = p.sizeOverLifetime;
        size.enabled = true;
        size.size = .5f;
        var color = p.colorOverLifetime;
        color.enabled = true;
        color.color = Color.red;
        var spin = p.rotationOverLifetime;
        spin.enabled = true;
        spin.z = 1;
        var force = p.forceOverLifetime;
        force.enabled = true;
        force.y = 2;
        var a = new ParticleSystem.Particle[10000];
        p.Emit(1);
        var frames = new float[300*10];
        int n=0;
        for(int i=0;i<300;i++) {
            p.Simulate(1f/60,false,false,false);
            frames[n++]=p.GetParticles(a);
            var q=a[0];
            frames[n++]=q.position.x;
            frames[n++]=q.position.y;
            frames[n++]=q.position.z;
            frames[n++]=q.GetCurrentSize(p);
            Color c=q.GetCurrentColor(p);
            frames[n++]=c.r;
            frames[n++]=c.g;
            frames[n++]=c.b;
            frames[n++]=q.rotation;
            frames[n++]=q.remainingLifetime;
        }
        o.Write("frames",frames);
        p.Clear();
        velocity.enabled=false;
        spin.enabled=false;
        force.enabled=false;
        main.startSpeed=0;
        main.startColor=Color.white;
        color.enabled=false;
        var r=go.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Billboard;
        r.sharedMaterial=new Material(Shader.Find("Unlit/Color")) {color=Color.red};
        var cam=new GameObject("Camera").AddComponent<Camera>();
        cam.transform.position=new Vector3(0,0,-5);
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.black;
        cam.orthographic=true;
        cam.orthographicSize=2;
        for(int i=-1;i<=1;i++) p.Emit(new ParticleSystem.EmitParams{position=new Vector3(i*1.5f,i*.5f,0)},1);
        p.Simulate(.01f,false,false,false);
        o.Picture("quads",cam,1280,720);
        var baked=new Mesh();
        r.BakeMesh(baked,cam,ParticleSystemBakeMeshOptions.Default);
        o.Write("baked",baked.vertexCount,baked.triangles.Length,baked.bounds);
        r.pivot=new Vector3(.25f,.5f,0);
        r.BakeMesh(baked,cam,ParticleSystemBakeMeshOptions.Default);
        o.Write("pivot",baked.bounds);
        r.pivot=Vector3.zero;
        r.renderMode=ParticleSystemRenderMode.HorizontalBillboard;
        r.BakeMesh(baked,cam,ParticleSystemBakeMeshOptions.Default);
        o.Write("horizontal",baked.bounds);
        r.renderMode=ParticleSystemRenderMode.VerticalBillboard;
        r.BakeMesh(baked,cam,ParticleSystemBakeMeshOptions.Default);
        o.Write("vertical",baked.bounds);
        r.renderMode=ParticleSystemRenderMode.Billboard;
        p.Clear();
        main.startSize=new ParticleSystem.MinMaxCurve(1,3);
        shape.enabled=true;
        shape.shapeType=ParticleSystemShapeType.Box;
        shape.scale=new Vector3(4,1,1);
        p.Emit(10000);
        int count=p.GetParticles(a);
        double sum=0,squares=0,x2=0;
        foreach(var q in a){sum+=q.startSize; squares+=q.startSize*q.startSize; x2+=q.position.x*q.position.x;}
        o.Write("random",count,sum/count,System.Math.Sqrt(squares/count-sum*sum/count/count),System.Math.Sqrt(x2/count));
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        emission.enabled=true;
        emission.rateOverTime=10;
        p.Simulate(1,false,true,false);
        o.Write("rate",p.particleCount);
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        emission.enabled=false;
        shape.enabled=false;
        size.enabled=false;
        p=new GameObject("Drop").AddComponent<ParticleSystem>();
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        emission=p.emission; emission.enabled=false;
        shape=p.shape; shape.enabled=false;
        main=p.main;
        main.startSize=.5f;
        var plane=new GameObject("Plane").transform;
        var collision=p.collision;
        collision.enabled=true;
        collision.type=ParticleSystemCollisionType.Planes;
        collision.AddPlane(plane);
        collision.radiusScale=1;
        collision.bounce=1;
        collision.dampen=0;
        collision.lifetimeLoss=0;
        p.Emit(new ParticleSystem.EmitParams{position=Vector3.up,velocity=Vector3.down*2,startSize=.5f},1);
        var fall=new float[60*3];
        for(int i=0;i<60;i++) {
            p.Simulate(1f/60,false,false,false);
            fall[i*3]=p.GetParticles(a);
            fall[i*3+1]=a[0].position.y;
            fall[i*3+2]=a[0].velocity.y;
        }
        o.Write("plane",fall);
        var otherPlane=new GameObject("Other Plane").transform;
        collision.SetPlane(0,otherPlane);
        int planes=collision.planeCount;
        bool replaced=collision.GetPlane(0)==otherPlane;
        collision.RemovePlane(otherPlane);
        o.Write("planes",planes,replaced?1:0,collision.planeCount);
        o.Write("impactSize",a[0].startSize,a[0].GetCurrentSize(p),collision.radiusScale);
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        collision.enabled=false;
        emission.enabled=true;
        emission.rateOverTime=0;
        var burst=new ParticleSystem.Burst(0,(short)3,(short)3,2,.5f);
        emission.SetBursts(new[]{burst});
        p.Simulate(.1f,false,true,false);
        int first=p.particleCount;
        p.Simulate(.5f,false,false,false);
        var copy=new ParticleSystem.Burst[1];
        int copied=emission.GetBursts(copy);
        var b0=emission.GetBurst(0);
        o.Write("burstData",copied,b0.minCount,b0.maxCount,copy[0].cycleCount,copy[0].repeatInterval,copy[0].time,copy[0].probability,copy[0].count.Evaluate(0));
        o.Write("bursts",emission.burstCount,first,p.particleCount);
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        emission.enabled=false;
        var child=new GameObject("Child").AddComponent<ParticleSystem>();
        child.transform.SetParent(p.transform);
        child.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var childEmission=child.emission;
        childEmission.rateOverTime=0;
        childEmission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)2)});
        var sub=p.subEmitters;
        sub.enabled=true;
        sub.AddSubEmitter(child,ParticleSystemSubEmitterType.Manual,ParticleSystemSubEmitterProperties.InheritNothing);
        p.Play(false);
        p.Emit(3);
        p.TriggerSubEmitter(0);
        p.Simulate(.01f,true,false,false);
        o.Write("sub",sub.subEmittersCount,sub.GetSubEmitterEmitProbability(0),child.particleCount);
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var events=new System.Collections.Generic.List<int>();
        foreach(var eventType in new[]{ParticleSystemSubEmitterType.Birth,ParticleSystemSubEmitterType.Death}) {
            sub.SetSubEmitterType(0,eventType);
            sub.SetSubEmitterProperties(0,ParticleSystemSubEmitterProperties.InheritSize);
            sub.SetSubEmitterEmitProbability(0,1);
            p.Play(false);
            p.Emit(new ParticleSystem.EmitParams{startSize=3,startLifetime=.1f},2);
            p.Simulate(.05f,true,false,false);
            events.Add(child.particleCount);
            p.Simulate(.1f,true,false,false);
            events.Add(child.particleCount);
            events.Add((int)sub.GetSubEmitterType(0));
            events.Add((int)sub.GetSubEmitterProperties(0));
            events.Add(sub.GetSubEmitterSystem(0)==child?1:0);
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        var alternate=new GameObject("Alternate").AddComponent<ParticleSystem>();
        alternate.transform.SetParent(p.transform);
        alternate.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var alternateEmission=alternate.emission;
        alternateEmission.rateOverTime=0;
        alternateEmission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)3)});
        sub.SetSubEmitterSystem(0,alternate);
        sub.SetSubEmitterType(0,ParticleSystemSubEmitterType.Birth);
        sub.SetSubEmitterProperties(0,ParticleSystemSubEmitterProperties.InheritSize);
        foreach(float probability in new[]{0f,1f}){
            sub.SetSubEmitterEmitProbability(0,probability);
            p.Play(false);
            p.Emit(new ParticleSystem.EmitParams{startSize=3},1);
            p.Simulate(.01f,true,false,false);
            events.Add(child.particleCount);
            int emitted=alternate.GetParticles(a);
            events.Add(emitted);events.Add(emitted>0?Mathf.RoundToInt(a[0].startSize):0);
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        sub.RemoveSubEmitter(0);
        events.Add(sub.subEmittersCount);
        o.Write("subEvents",events);
        sub.enabled=false;
        var trailGO=new GameObject("Tracer");
        var tracer=trailGO.AddComponent<ParticleSystem>();
        tracer.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var trailMain=tracer.main;
        trailMain.startLifetime=3;
        trailMain.startSize=.4f;
        var te=tracer.emission;
        te.enabled=false;
        var ts=tracer.shape;
        ts.enabled=false;
        var trails=tracer.trails;
        trails.enabled=true;
        trails.lifetime=1;
        trails.minVertexDistance=.01f;
        trails.widthOverTrail=1;
        var tr=trailGO.GetComponent<ParticleSystemRenderer>();
        tr.sharedMaterial=r.sharedMaterial;
        tr.trailMaterial=r.sharedMaterial;
        go.SetActive(false);
        p.gameObject.SetActive(false);
        tracer.Emit(new ParticleSystem.EmitParams { position=Vector3.left,velocity=Vector3.right*2 },1);
        for(int i=0;i<60;i++) tracer.Simulate(1f/60,false,false,false);
        o.Picture("trail",cam,1280,720);
        var mesh=new Mesh();
        tr.BakeTrailsMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
        o.Write("trailMesh",mesh.vertexCount,mesh.bounds);
        Texture2D strip=null,faces=null;
        int stripCount=tr.BakeTrailsTexture(ref strip,ref faces,cam,ParticleSystemBakeTextureOptions.PerVertex);
        var pixels=new System.Collections.Generic.List<float>{stripCount};
        foreach(var tex in new[]{strip,faces}){
            if(tex==null){pixels.Add(-1);continue;}
            pixels.AddRange(new[]{(float)tex.width,tex.height,(float)tex.format});
            for(int i=0;i<24;i++)pixels.Add(tex.GetPixel(i%tex.width,i/tex.width).r);
        }
        o.Write("stripPixels",pixels.ToArray());
        var playback=tracer.GetPlaybackState();
        var snapshot=tracer.GetTrails();
        int saved=tracer.GetParticles(a);
        tracer.Simulate(.1f,false,false,false);
        tracer.Clear(false);
        tracer.SetPlaybackState(playback);
        tracer.SetParticlesAndTrails(a,snapshot,saved,0);
        tr.BakeTrailsMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
        o.Write("restored",tracer.particleCount,tracer.time,mesh.vertexCount,mesh.bounds);
        tracer.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        trails.enabled=false;
        var flags=new System.Collections.Generic.List<int>();
        void State() {
            flags.Add(tracer.isPlaying?1:0); flags.Add(tracer.isEmitting?1:0);
            flags.Add(tracer.isPaused?1:0); flags.Add(tracer.isStopped?1:0);
            flags.Add(tracer.IsAlive(false)?1:0); flags.Add(tracer.particleCount);
        }
        State();
        te.enabled=true;
        tracer.Play(false); State();
        tracer.Emit(2); State();
        tracer.Pause(false); State();
        tracer.Play(false); State();
        tracer.Stop(false); State();
        tracer.Clear(false); State();
        o.Write("state",flags);
        te.enabled=false;
        var ep=new ParticleSystem.EmitParams {position=new Vector3(1,2,3),velocity=new Vector3(3,2,1),
            startColor=Color.green,startSize=2,startLifetime=4,rotation=30,angularVelocity=20,randomSeed=17};
        tracer.Emit(ep,1);
        tracer.Simulate(.25f,false,false,false);
        tracer.GetParticles(a);
        var item=a[0];
        o.Write("overrides",item.position,item.velocity,item.startSize,item.startLifetime,item.remainingLifetime,
            item.rotation,item.angularVelocity,item.randomSeed,(Color)item.startColor,item.totalVelocity,item.animatedVelocity);
        item.position=Vector3.left;
        item.velocity=Vector3.up;
        a[0]=item;
        tracer.SetParticles(a,1);
        tracer.Simulate(.25f,false,false,false);
        tracer.GetParticles(a);
        o.Write("set",a[0].position,a[0].velocity,a[0].remainingLifetime);
        tracer.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        trailMain.startSize3D=true;
        trailMain.startSizeY=1;
        trailMain.startSizeZ=1;
        var overrides=new ParticleSystem.EmitParams {
            startSize3D=new Vector3(1,2,3),rotation3D=new Vector3(5,10,15),
            angularVelocity3D=new Vector3(10,20,30),position=Vector3.up,
            velocity=Vector3.right,startLifetime=2,startColor=Color.cyan,randomSeed=23
        };
        o.Write("emitParams",overrides.startSize3D,overrides.rotation3D,overrides.angularVelocity3D,
            overrides.position,overrides.velocity,overrides.startLifetime,(Color)overrides.startColor,overrides.randomSeed);
        tracer.Emit(overrides,1);
        tracer.Simulate(.25f,false,false,false);
        tracer.GetParticles(a);
        o.Write("emit3d",a[0].startSize3D,a[0].rotation3D,a[0].angularVelocity3D,a[0].position,a[0].remainingLifetime);
        tracer.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        overrides.ResetPosition();
        overrides.ResetVelocity();
        overrides.ResetAngularVelocity();
        overrides.ResetRotation();
        overrides.ResetStartSize();
        overrides.ResetStartLifetime();
        overrides.ResetStartColor();
        overrides.ResetRandomSeed();
        tracer.Emit(overrides,1);
        tracer.Simulate(.25f,false,false,false);
        tracer.GetParticles(a);
        o.Write("reset",a[0].startSize3D,a[0].rotation3D,a[0].angularVelocity3D,a[0].position,a[0].remainingLifetime,(Color)a[0].startColor,a[0].randomSeed==23?1:0);
        tracer.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        trailMain.startSize3D=true;
        trailMain.startSizeX=2;
        trailMain.startSizeY=3;
        trailMain.startSizeZ=4;
        trailMain.startRotation3D=true;
        trailMain.startRotationX=.1f;
        trailMain.startRotationY=.2f;
        trailMain.startRotationZ=.3f;
        trailMain.startSpeed=2;
        trailMain.gravityModifier=.5f;
        trailMain.simulationSpeed=2;
        trailMain.startLifetime=10;
        var sizes=tracer.sizeOverLifetime;
        sizes.enabled=true;
        sizes.separateAxes=true;
        sizes.x=2;
        sizes.y=.5f;
        sizes.z=3;
        var spins=tracer.rotationOverLifetime;
        spins.enabled=true;
        spins.separateAxes=true;
        spins.x=1;
        spins.y=2;
        spins.z=3;
        tracer.Emit(1);
        var axes=new float[300*13];
        int cursor=0;
        for (int frame=0;frame<300;frame++) {
            if (frame==150) {
                sizes.xMultiplier=1;
                sizes.yMultiplier=2;
                sizes.zMultiplier=1;
                spins.xMultiplier=2;
                spins.yMultiplier=1;
                spins.zMultiplier=2;
                trailMain.gravityModifierMultiplier=1;
            }
            tracer.Simulate(1f/120,false,false,false);
            axes[cursor++]=tracer.GetParticles(a);
            var sample=a[0];
            foreach (var v in new[]{sample.position,sample.startSize3D,sample.GetCurrentSize3D(tracer),sample.rotation3D})
                for (int axis=0;axis<3;axis++) axes[cursor++]=v[axis];
        }
        o.Write("axes",axes);
        var linear=AnimationCurve.Linear(0,0,1,1);
        var reverse=AnimationCurve.Linear(0,1,1,0);
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(Color.red,0),new GradientColorKey(Color.blue,1)},
                     new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
        ParticleSystem.MinMaxCurve constant=3f;
        ParticleSystem.MinMaxGradient solid=Color.green;
        ParticleSystem.MinMaxGradient ramp=grad;
        var pair=new ParticleSystem.MinMaxCurve(1,5);
        var curves=new ParticleSystem.MinMaxCurve(2,linear,reverse);
        var colors=new ParticleSystem.MinMaxGradient(Color.red,Color.blue);
        var gradients=new ParticleSystem.MinMaxGradient(grad,new Gradient());
        o.Write("ranges",constant.constant,pair.constantMin,pair.constantMax,(int)pair.mode,
            curves.curveMultiplier,curves.curveMin.Evaluate(.25f),curves.curveMax.Evaluate(.25f),curves.curve.Evaluate(.25f),
            solid.color,colors.colorMin,colors.colorMax,(int)colors.mode,
            ramp.gradient.Evaluate(.25f),gradients.gradientMin.Evaluate(.25f),gradients.gradientMax.Evaluate(.25f));
        var by=new GameObject("By speed").AddComponent<ParticleSystem>();
        by.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var bs=by.shape; bs.enabled=false;
        var be=by.emission; be.enabled=false;
        var bm=by.main; bm.startSpeed=2; bm.startSize=2; bm.startLifetime=10;
        var sz=by.sizeBySpeed; sz.enabled=true; sz.range=new Vector2(1,5);
        sz.size=new ParticleSystem.MinMaxCurve(2,linear);
        var co=by.colorBySpeed; co.enabled=true; co.range=new Vector2(0,4);
        co.color=grad;
        var ro=by.rotationBySpeed; ro.enabled=true; ro.range=new Vector2(1,3);
        ro.z=new ParticleSystem.MinMaxCurve(2,linear);
        by.Emit(1);
        var speedFrames=new float[300*8];
        int off=0;
        for(int i=0;i<300;i++) {
            by.Simulate(1f/60,false,false,false);
            speedFrames[off++]=by.GetParticles(a);
            var q=a[0];
            speedFrames[off++]=q.position.z;
            speedFrames[off++]=q.GetCurrentSize(by);
            speedFrames[off++]=q.rotation;
            var tint=q.GetCurrentColor(by);
            speedFrames[off++]=tint.r;
            speedFrames[off++]=tint.g;
            speedFrames[off++]=tint.b;
            speedFrames[off++]=tint.a;
        }
        o.Write("speedFrames",speedFrames);
        var custom=by.customData;
        custom.enabled=true;
        var one=ParticleSystemCustomData.Custom1;
        var two=ParticleSystemCustomData.Custom2;
        custom.SetMode(one,ParticleSystemCustomDataMode.Vector);
        custom.SetVectorComponentCount(one,4);
        custom.SetMode(two,ParticleSystemCustomDataMode.Color);
        custom.SetColor(two,Color.red);
        for(int k=0;k<4;k++) custom.SetVector(one,k,k+1);
        by.Simulate(.01f,false,false,false);
        var output=new System.Collections.Generic.List<Vector4>();
        int amount=by.GetCustomParticleData(output,one);
        o.Write("custom",amount,output,(int)custom.GetMode(one),custom.GetVectorComponentCount(one),custom.GetVector(one,2).constant);
        by.GetCustomParticleData(output,two);
        o.Write("customColor",output,custom.GetColor(two).color);
        custom.enabled=false;
        output.Clear();
        output.Add(new Vector4(3,4,5,6));
        by.SetCustomParticleData(output,one);
        by.GetCustomParticleData(output,one);
        o.Write("customSet",output);
        var moving=new GameObject("Moving").AddComponent<ParticleSystem>();
        moving.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        moving.transform.position=new Vector3(3,2,1);
        var movingMain=moving.main;
        movingMain.simulationSpace=ParticleSystemSimulationSpace.World;
        movingMain.startSpeedMultiplier=2;
        movingMain.startSizeMultiplier=3;
        movingMain.startLifetimeMultiplier=8;
        movingMain.startRotationMultiplier=.25f;
        movingMain.emitterVelocityMode=ParticleSystemEmitterVelocityMode.Custom;
        movingMain.emitterVelocity=new Vector3(4,0,0);
        var inherited=moving.inheritVelocity;
        inherited.enabled=true;
        inherited.mode=ParticleSystemInheritVelocityMode.Initial;
        inherited.curve=.5f;
        var life=moving.lifetimeByEmitterSpeed;
        life.enabled=true;
        life.range=new Vector2(0,8);
        life.curve=new ParticleSystem.MinMaxCurve(1,linear);
        var ms=moving.shape; ms.enabled=false;
        var me=moving.emission; me.enabled=false;
        moving.Emit(1);
        moving.transform.position=Vector3.zero;
        moving.Simulate(.25f,false,false,false);
        moving.GetParticles(a);
        o.Write("world",a[0].position,a[0].velocity,a[0].startSize,a[0].startLifetime,a[0].rotation);
        moving.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        inherited.curveMultiplier=.75f;life.curveMultiplier=.5f;moving.Emit(1);
        moving.Simulate(.25f,false,false,false);moving.GetParticles(a);
        o.Write("inheritScale",a[0].velocity,a[0].startLifetime);
        var field=new GameObject("Wind").AddComponent<ParticleSystemForceField>();
        field.shape=ParticleSystemForceFieldShape.Sphere;
        field.endRange=50;
        field.gravity=0;
        field.directionX=1;
        field.directionY=2;
        field.directionZ=-1;
        var wind=new GameObject("Wind test").AddComponent<ParticleSystem>();
        wind.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var wm=wind.main; wm.startSpeed=0; wm.startLifetime=10;
        var ws=wind.shape; ws.enabled=false;
        var we=wind.emission; we.enabled=false;
        var ext=wind.externalForces;
        ext.enabled=true;
        ext.influenceFilter=ParticleSystemGameObjectFilter.List;
        ext.AddInfluence(field);
        ext.multiplier=.5f;
        wind.Emit(1);
        var fieldFrames=new float[300*4];
        int fi=0;
        for(int i=0;i<300;i++) {
            wind.Simulate(1f/60,false,false,false);
            fieldFrames[fi++]=wind.GetParticles(a);
            for(int j=0;j<3;j++) fieldFrames[fi++]=a[0].position[j];
        }
        o.Write("field",fieldFrames);
        o.Write("influences",ext.influenceCount,ext.IsAffectedBy(field)?1:0,ext.GetInfluence(0)==field?1:0,ParticleSystemForceField.FindAll().Length);
        ext.RemoveInfluence(field);
        o.Write("removed",ext.influenceCount);
        var second=new GameObject("Second").AddComponent<ParticleSystemForceField>();
        second.gameObject.layer=11;second.gravity=0;second.directionY=4;second.endRange=50;
        ext.AddInfluence(field);
        ext.SetInfluence(0,second);
        ext.multiplierCurve=2;
        var influencePath=new System.Collections.Generic.List<float>();
        for(int i=0;i<4;i++){
            if(i==1)ext.RemoveAllInfluences();
            if(i==2){ext.influenceFilter=ParticleSystemGameObjectFilter.LayerMask;ext.influenceMask=1<<11;}
            if(i==3)ext.influenceMask=0;
            wind.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            wind.Emit(1);
            wind.Simulate(.015625f,false,false,false);
            wind.GetParticles(a);
            influencePath.Add(a[0].velocity.y);
        }
        o.Write("influencePath",influencePath.ToArray());
        var obstacle=new GameObject("Gate").AddComponent<BoxCollider>();
        Physics.SyncTransforms();
        var gate=wind.trigger;
        wind.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        ext.enabled=false;
        gate.enabled=true;
        gate.inside=ParticleSystemOverlapAction.Kill;
        gate.enter=ParticleSystemOverlapAction.Kill;
        gate.AddCollider(obstacle);
        gate.radiusScale=1;
        wind.Emit(new ParticleSystem.EmitParams{position=Vector3.zero},2);
        wind.Emit(new ParticleSystem.EmitParams{position=new Vector3(5,0,0)},3);
        wind.Simulate(.1f,false,false,false);
        wind.Simulate(.1f,false,false,false);
        int survivors=wind.GetParticles(a);
        o.Write("trigger",gate.colliderCount,gate.GetCollider(0)==obstacle?1:0,survivors,a[0].position.x);
        gate.RemoveCollider(0);
        o.Write("triggerRemoved",gate.colliderCount);
        var orbit=new GameObject("Orbit").AddComponent<ParticleSystem>();
        orbit.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var om=orbit.main; om.startSpeed=0; om.startLifetime=10;
        var os=orbit.shape; os.enabled=false;
        var oe=orbit.emission; oe.enabled=false;
        var ov=orbit.velocityOverLifetime;
        ov.enabled=true;
        ov.space=ParticleSystemSimulationSpace.Local;
        ov.orbitalZ=1;
        ov.orbitalOffsetX=.5f;
        ov.radial=.25f;
        orbit.Emit(new ParticleSystem.EmitParams {position=Vector3.right},1);
        var orbitFrames=new float[300*3];
        for(int i=0;i<300;i++) {
            orbit.Simulate(1f/60,false,false,false);
            orbitFrames[i*3]=orbit.GetParticles(a);
            orbitFrames[i*3+1]=a[0].position.x;
            orbitFrames[i*3+2]=a[0].position.y;
        }
        o.Write("orbit",orbitFrames);
        orbit.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        orbit.Emit(new ParticleSystem.EmitParams {position=Vector3.right},1);
        for(int i=0;i<300;i++) {
            orbit.Simulate(1f/64,false,false,false);
            orbitFrames[i*3]=orbit.GetParticles(a);
            orbitFrames[i*3+1]=a[0].position.x;
            orbitFrames[i*3+2]=a[0].position.y;
        }
        o.Write("orbit64",orbitFrames);
        orbit.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        ov.enabled=false;
        om.startSpeed=8;
        var cap=orbit.limitVelocityOverLifetime;
        cap.enabled=true;
        cap.limit=3;
        cap.limitMultiplier=2;
        cap.dampen=1;
        orbit.Emit(1);
        var limited=new float[300*3];
        for(int i=0;i<300;i++) {
            orbit.Simulate(1f/60,false,false,false);
            limited[i*3]=orbit.GetParticles(a);
            limited[i*3+1]=a[0].position.z;
            limited[i*3+2]=a[0].velocity.z;
        }
        o.Write("limited",limited);
        var cloud=new GameObject("Cloud").AddComponent<ParticleSystem>();
        cloud.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        cloud.randomSeed=42;
        var cm=cloud.main; cm.maxParticles=10000; cm.startSpeed=1;
        var cs=cloud.shape;
        cs.enabled=true;
        var moments=new double[16];
        int mi=0;
        foreach(var kind in new[]{ParticleSystemShapeType.Sphere, ParticleSystemShapeType.Hemisphere,
                                   ParticleSystemShapeType.Circle, ParticleSystemShapeType.Cone}) {
            cloud.Clear();
            cs.shapeType=kind;
            cs.radius=2;
            cs.radiusThickness=1;
            cs.angle=30;
            cs.position=Vector3.right;
            cloud.Emit(10000);
            int samples=cloud.GetParticles(a);
            double dist=0,dist2=0,forward=0;
            foreach(var q in a) {
                float radius=(q.position-Vector3.right).magnitude;
                dist+=radius;
                dist2+=radius*radius;
                forward+=Mathf.Abs(q.velocity.z);
            }
            moments[mi++]=samples;
            moments[mi++]=dist/samples;
            moments[mi++]=System.Math.Sqrt(dist2/samples);
            moments[mi++]=forward/samples;
        }
        o.Write("shapes",moments);
        cloud.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        cs.enabled=false;
        var ce=cloud.emission; ce.enabled=false;
        cm.startLifetime=10;
        cm.startSpeed=0;
        var cv=cloud.velocityOverLifetime;
        cv.enabled=true;
        cv.space=ParticleSystemSimulationSpace.Local;
        cv.x=1; cv.y=2; cv.z=3;
        cv.speedModifier=2;
        var cf=cloud.forceOverLifetime;
        cf.enabled=true;
        cf.space=ParticleSystemSimulationSpace.Local;
        cf.x=2; cf.y=3; cf.z=1;
        var csize=cloud.sizeOverLifetime;
        csize.enabled=true;
        csize.size=1;
        cloud.Emit(1);
        var combined=new float[300*8];
        int ci=0;
        for(int i=0;i<300;i++) {
            if(i==150) {
                cv.xMultiplier=2; cv.yMultiplier=3; cv.zMultiplier=4;
                cf.xMultiplier=4; cf.yMultiplier=1; cf.zMultiplier=2;
                cv.speedModifierMultiplier=1;
                csize.sizeMultiplier=2;
            }
            cloud.Simulate(1f/60,false,false,false);
            combined[ci++]=cloud.GetParticles(a);
            combined[ci++]=a[0].GetCurrentSize(cloud);
            for(int k=0;k<3;k++) combined[ci++]=a[0].position[k];
            for(int k=0;k<3;k++) combined[ci++]=a[0].totalVelocity[k];
        }
        o.Write("combined",combined);
        var random=new ParticleSystem.MinMaxGradient(grad){mode=ParticleSystemGradientMode.RandomColor};
        o.Write("curves",new ParticleSystem.MinMaxCurve(3).Evaluate(.25f),
            new ParticleSystem.MinMaxCurve(1,5).Evaluate(.25f,.75f),
            new ParticleSystem.MinMaxCurve(2,linear).Evaluate(.25f),
            new ParticleSystem.MinMaxCurve(2,linear,reverse).Evaluate(.25f,.75f),
            new ParticleSystem.MinMaxGradient(Color.red).Evaluate(.25f),
            new ParticleSystem.MinMaxGradient(Color.red,Color.blue).Evaluate(.25f,.75f),
            new ParticleSystem.MinMaxGradient(grad).Evaluate(.25f),
            new ParticleSystem.MinMaxGradient(grad,new Gradient()).Evaluate(.25f,.75f),
            random.Evaluate(.25f,.75f));
        o.Write("enums",new int[] {
            (int)UnityEngine.Rendering.UVChannelFlags.UV0, (int)UnityEngine.Rendering.UVChannelFlags.UV1, (int)UnityEngine.Rendering.UVChannelFlags.UV2, (int)UnityEngine.Rendering.UVChannelFlags.UV3,
            (int)ParticleSystemAnimationMode.Grid,
            (int)ParticleSystemAnimationMode.Sprites,
            (int)ParticleSystemAnimationRowMode.Custom,
            (int)ParticleSystemAnimationRowMode.MeshIndex,
            (int)ParticleSystemAnimationRowMode.Random,
            (int)ParticleSystemAnimationTimeMode.FPS,
            (int)ParticleSystemAnimationTimeMode.Lifetime,
            (int)ParticleSystemAnimationTimeMode.Speed,
            (int)ParticleSystemAnimationType.SingleRow,
            (int)ParticleSystemAnimationType.WholeSheet,
            (int)ParticleSystemBakeMeshOptions.BakePosition,
            (int)ParticleSystemBakeMeshOptions.BakeRotationAndScale,
            (int)ParticleSystemBakeMeshOptions.Default,
            (int)ParticleSystemBakeTextureOptions.BakePosition,
            (int)ParticleSystemBakeTextureOptions.BakeRotationAndScale,
            (int)ParticleSystemBakeTextureOptions.Default,
            (int)ParticleSystemBakeTextureOptions.IncludeParticleIndices,
            (int)ParticleSystemBakeTextureOptions.PerParticle,
            (int)ParticleSystemBakeTextureOptions.PerVertex,
            (int)ParticleSystemColliderQueryMode.All,
            (int)ParticleSystemColliderQueryMode.Disabled,
            (int)ParticleSystemColliderQueryMode.One,
            (int)ParticleSystemCollisionMode.Collision2D,
            (int)ParticleSystemCollisionMode.Collision3D,
            (int)ParticleSystemCollisionQuality.High,
            (int)ParticleSystemCollisionQuality.Low,
            (int)ParticleSystemCollisionQuality.Medium,
            (int)ParticleSystemCollisionType.Planes,
            (int)ParticleSystemCollisionType.World,
            (int)ParticleSystemCullingMode.AlwaysSimulate,
            (int)ParticleSystemCullingMode.Automatic,
            (int)ParticleSystemCullingMode.Pause,
            (int)ParticleSystemCullingMode.PauseAndCatchup,
            (int)ParticleSystemCurveMode.Constant,
            (int)ParticleSystemCurveMode.Curve,
            (int)ParticleSystemCurveMode.TwoConstants,
            (int)ParticleSystemCurveMode.TwoCurves,
            (int)ParticleSystemCustomData.Custom1,
            (int)ParticleSystemCustomData.Custom2,
            (int)ParticleSystemCustomDataMode.Color,
            (int)ParticleSystemCustomDataMode.Disabled,
            (int)ParticleSystemCustomDataMode.Vector,
            (int)ParticleSystemEmitterVelocityMode.Custom,
            (int)ParticleSystemEmitterVelocityMode.Rigidbody,
            (int)ParticleSystemEmitterVelocityMode.Transform,
            (int)ParticleSystemForceFieldShape.Box,
            (int)ParticleSystemForceFieldShape.Cylinder,
            (int)ParticleSystemForceFieldShape.Hemisphere,
            (int)ParticleSystemForceFieldShape.Sphere,
            (int)ParticleSystemGameObjectFilter.LayerMask,
            (int)ParticleSystemGameObjectFilter.LayerMaskAndList,
            (int)ParticleSystemGameObjectFilter.List,
            (int)ParticleSystemGradientMode.Color,
            (int)ParticleSystemGradientMode.Gradient,
            (int)ParticleSystemGradientMode.RandomColor,
            (int)ParticleSystemGradientMode.TwoColors,
            (int)ParticleSystemGradientMode.TwoGradients,
            (int)ParticleSystemGravitySource.Physics2D,
            (int)ParticleSystemGravitySource.Physics3D,
            (int)ParticleSystemInheritVelocityMode.Current,
            (int)ParticleSystemInheritVelocityMode.Initial,
            (int)ParticleSystemMeshDistribution.NonUniformRandom,
            (int)ParticleSystemMeshDistribution.UniformRandom,
            (int)ParticleSystemMeshShapeType.Edge,
            (int)ParticleSystemMeshShapeType.Triangle,
            (int)ParticleSystemMeshShapeType.Vertex,
            (int)ParticleSystemNoiseQuality.High,
            (int)ParticleSystemNoiseQuality.Low,
            (int)ParticleSystemNoiseQuality.Medium,
            (int)ParticleSystemOverlapAction.Callback,
            (int)ParticleSystemOverlapAction.Ignore,
            (int)ParticleSystemOverlapAction.Kill,
            (int)ParticleSystemRenderMode.Billboard,
            (int)ParticleSystemRenderMode.HorizontalBillboard,
            (int)ParticleSystemRenderMode.Mesh,
            (int)ParticleSystemRenderMode.None,
            (int)ParticleSystemRenderMode.Stretch,
            (int)ParticleSystemRenderMode.VerticalBillboard,
            (int)ParticleSystemRenderSpace.Facing,
            (int)ParticleSystemRenderSpace.Local,
            (int)ParticleSystemRenderSpace.Velocity,
            (int)ParticleSystemRenderSpace.View,
            (int)ParticleSystemRenderSpace.World,
            (int)ParticleSystemRingBufferMode.Disabled,
            (int)ParticleSystemRingBufferMode.LoopUntilReplaced,
            (int)ParticleSystemRingBufferMode.PauseUntilReplaced,
            (int)ParticleSystemScalingMode.Hierarchy,
            (int)ParticleSystemScalingMode.Local,
            (int)ParticleSystemScalingMode.Shape,
            (int)ParticleSystemShapeMultiModeValue.BurstSpread,
            (int)ParticleSystemShapeMultiModeValue.Loop,
            (int)ParticleSystemShapeMultiModeValue.PingPong,
            (int)ParticleSystemShapeMultiModeValue.Random,
            (int)ParticleSystemShapeTextureChannel.Alpha,
            (int)ParticleSystemShapeTextureChannel.Blue,
            (int)ParticleSystemShapeTextureChannel.Green,
            (int)ParticleSystemShapeTextureChannel.Red,
            (int)ParticleSystemShapeType.Box,
            (int)ParticleSystemShapeType.BoxEdge,
            (int)ParticleSystemShapeType.BoxShell,
            (int)ParticleSystemShapeType.Circle,
            (int)ParticleSystemShapeType.Cone,
            (int)ParticleSystemShapeType.ConeVolume,
            (int)ParticleSystemShapeType.Donut,
            (int)ParticleSystemShapeType.Hemisphere,
            (int)ParticleSystemShapeType.Mesh,
            (int)ParticleSystemShapeType.MeshRenderer,
            (int)ParticleSystemShapeType.Rectangle,
            (int)ParticleSystemShapeType.SingleSidedEdge,
            (int)ParticleSystemShapeType.SkinnedMeshRenderer,
            (int)ParticleSystemShapeType.Sphere,
            (int)ParticleSystemShapeType.Sprite,
            (int)ParticleSystemShapeType.SpriteRenderer,
            (int)ParticleSystemSimulationSpace.Custom,
            (int)ParticleSystemSimulationSpace.Local,
            (int)ParticleSystemSimulationSpace.World,
            (int)ParticleSystemSortMode.Depth,
            (int)ParticleSystemSortMode.DepthReverse,
            (int)ParticleSystemSortMode.Distance,
            (int)ParticleSystemSortMode.DistanceReverse,
            (int)ParticleSystemSortMode.None,
            (int)ParticleSystemSortMode.OldestInFront,
            (int)ParticleSystemSortMode.YoungestInFront,
            (int)ParticleSystemStopAction.Callback,
            (int)ParticleSystemStopAction.Destroy,
            (int)ParticleSystemStopAction.Disable,
            (int)ParticleSystemStopAction.None,
            (int)ParticleSystemStopBehavior.StopEmitting,
            (int)ParticleSystemStopBehavior.StopEmittingAndClear,
            (int)ParticleSystemSubEmitterProperties.InheritColor,
            (int)ParticleSystemSubEmitterProperties.InheritDuration,
            (int)ParticleSystemSubEmitterProperties.InheritEverything,
            (int)ParticleSystemSubEmitterProperties.InheritLifetime,
            (int)ParticleSystemSubEmitterProperties.InheritNothing,
            (int)ParticleSystemSubEmitterProperties.InheritRotation,
            (int)ParticleSystemSubEmitterProperties.InheritSize,
            (int)ParticleSystemSubEmitterType.Birth,
            (int)ParticleSystemSubEmitterType.Collision,
            (int)ParticleSystemSubEmitterType.Death,
            (int)ParticleSystemSubEmitterType.Manual,
            (int)ParticleSystemSubEmitterType.Trigger,
            (int)ParticleSystemTrailMode.PerParticle,
            (int)ParticleSystemTrailMode.Ribbon,
            (int)ParticleSystemTrailTextureMode.DistributePerSegment,
            (int)ParticleSystemTrailTextureMode.RepeatPerSegment,
            (int)ParticleSystemTrailTextureMode.Static,
            (int)ParticleSystemTrailTextureMode.Stretch,
            (int)ParticleSystemTrailTextureMode.Tile,
            (int)ParticleSystemTriggerEventType.Enter,
            (int)ParticleSystemTriggerEventType.Exit,
            (int)ParticleSystemTriggerEventType.Inside,
            (int)ParticleSystemTriggerEventType.Outside,
            (int)ParticleSystemVertexStream.AgePercent,
            (int)ParticleSystemVertexStream.AnimBlend,
            (int)ParticleSystemVertexStream.AnimFrame,
            (int)ParticleSystemVertexStream.Center,
            (int)ParticleSystemVertexStream.Color,
            (int)ParticleSystemVertexStream.ColorPackedAsTwoFloats,
            (int)ParticleSystemVertexStream.Custom1X,
            (int)ParticleSystemVertexStream.Custom1XY,
            (int)ParticleSystemVertexStream.Custom1XYZ,
            (int)ParticleSystemVertexStream.Custom1XYZW,
            (int)ParticleSystemVertexStream.Custom2X,
            (int)ParticleSystemVertexStream.Custom2XY,
            (int)ParticleSystemVertexStream.Custom2XYZ,
            (int)ParticleSystemVertexStream.Custom2XYZW,
            (int)ParticleSystemVertexStream.InvStartLifetime,
            (int)ParticleSystemVertexStream.MeshAxisOfRotation,
            (int)ParticleSystemVertexStream.MeshIndex,
            (int)ParticleSystemVertexStream.NextTrailCenter,
            (int)ParticleSystemVertexStream.NoiseImpulseX,
            (int)ParticleSystemVertexStream.NoiseImpulseXY,
            (int)ParticleSystemVertexStream.NoiseImpulseXYZ,
            (int)ParticleSystemVertexStream.NoiseSumX,
            (int)ParticleSystemVertexStream.NoiseSumXY,
            (int)ParticleSystemVertexStream.NoiseSumXYZ,
            (int)ParticleSystemVertexStream.Normal,
            (int)ParticleSystemVertexStream.ParticleIndex,
            (int)ParticleSystemVertexStream.PercentageAlongTrail,
            (int)ParticleSystemVertexStream.Position,
            (int)ParticleSystemVertexStream.PreviousTrailCenter,
            (int)ParticleSystemVertexStream.Rotation,
            (int)ParticleSystemVertexStream.Rotation3D,
            (int)ParticleSystemVertexStream.RotationSpeed,
            (int)ParticleSystemVertexStream.RotationSpeed3D,
            (int)ParticleSystemVertexStream.SizeX,
            (int)ParticleSystemVertexStream.SizeXY,
            (int)ParticleSystemVertexStream.SizeXYZ,
            (int)ParticleSystemVertexStream.Speed,
            (int)ParticleSystemVertexStream.StableRandomX,
            (int)ParticleSystemVertexStream.StableRandomXY,
            (int)ParticleSystemVertexStream.StableRandomXYZ,
            (int)ParticleSystemVertexStream.StableRandomXYZW,
            (int)ParticleSystemVertexStream.Tangent,
            (int)ParticleSystemVertexStream.TrailWidth,
            (int)ParticleSystemVertexStream.UV,
            (int)ParticleSystemVertexStream.UV2,
            (int)ParticleSystemVertexStream.UV3,
            (int)ParticleSystemVertexStream.UV4,
            (int)ParticleSystemVertexStream.VaryingRandomX,
            (int)ParticleSystemVertexStream.VaryingRandomXY,
            (int)ParticleSystemVertexStream.VaryingRandomXYZ,
            (int)ParticleSystemVertexStream.VaryingRandomXYZW,
            (int)ParticleSystemVertexStream.Velocity,
            (int)ParticleSystemVertexStream.VertexID
        });
        Effects.Sample(o,cam);
        ParticleHitProbe.Check(o);
        Extra.Sample(o,cam);
        Motion.Sample(o,cam);
        MeshChoice.Sample(o,cam);
        Details.Sample(o,cam);
        yield break;
    }
}
