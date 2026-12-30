using UnityEngine;
using System.Collections.Generic;

static class Effects {
    public static void Sample(Oracle o,Camera cam) {
        foreach(var other in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            other.gameObject.SetActive(false);
        var g=new GameObject("Effects");
        var p=g.AddComponent<ParticleSystem>();
        var r=g.GetComponent<ParticleSystemRenderer>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=p.main;
        main.startSpeed=0;
        main.startLifetime=10;
        var shape=p.shape; shape.enabled=false;
        var emission=p.emission; emission.enabled=false;
        var mesh=new Mesh();
        var atlas=new Texture2D(2,2,TextureFormat.RGBA32,false);
        atlas.SetPixels(new[]{Color.blue,Color.yellow,Color.red,Color.green});
        atlas.Apply();
        atlas.filterMode=FilterMode.Point;
        r.sharedMaterial=new Material(Shader.Find("Unlit/Texture")){mainTexture=atlas};
        var sheet=p.textureSheetAnimation;
        sheet.enabled=true;
        sheet.mode=ParticleSystemAnimationMode.Grid;
        sheet.numTilesX=2;
        sheet.numTilesY=2;
        sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
        sheet.startFrame=.25f;
        sheet.cycleCount=2;
        var uv=new List<float>();
        void Tile() {
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            var min=Vector2.one; var max=Vector2.zero;
            foreach(var v in mesh.uv){min=Vector2.Min(min,v);max=Vector2.Max(max,v);}
            uv.AddRange(new[]{min.x,min.y,max.x,max.y});
        }
        p.Emit(1);
        for(int i=0;i<8;i++){p.Simulate(.75f,false,false,false);Tile();}
        o.Picture("sheet",cam,1280,720);
        sheet.animation=ParticleSystemAnimationType.SingleRow;
        sheet.rowMode=ParticleSystemAnimationRowMode.Custom;
        sheet.rowIndex=1;
        sheet.frameOverTimeMultiplier=.5f;
        sheet.startFrameMultiplier=0;
        for(int i=0;i<4;i++){p.Simulate(.5f,false,false,false);Tile();}
        sheet.animation=ParticleSystemAnimationType.WholeSheet;
        sheet.timeMode=ParticleSystemAnimationTimeMode.FPS;
        sheet.fps=3;
        for(int i=0;i<4;i++){p.Simulate(.25f,false,false,false);Tile();}
        sheet.timeMode=ParticleSystemAnimationTimeMode.Speed;
        sheet.speedRange=new Vector2(1,5);
        sheet.cycleCount=1;
        sheet.frameOverTimeMultiplier=1;
        foreach(float speed in new[]{.5f,1.5f,2.5f,3.5f,4.5f,6f}){
            Reset();
            p.Emit(new ParticleSystem.EmitParams {velocity=Vector3.right*speed},1);
            p.Simulate(.01f,false,false,false);
            Tile();
        }
        sheet.uvChannelMask=UnityEngine.Rendering.UVChannelFlags.UV1;
        Tile();
        o.Write("tiles",uv.ToArray());
        sheet.enabled=false;
        r.sharedMaterial=new Material(Shader.Find("Unlit/Color")){color=Color.red};
        var source=new Mesh();
        source.vertices=new[]{Vector3.left,Vector3.up,Vector3.right};
        source.triangles=new[]{0,1,2};
        void Reset() {p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);}
        var bounds=new List<float>();
        foreach(var mode in new[]{ParticleSystemRenderMode.Stretch,ParticleSystemRenderMode.HorizontalBillboard,ParticleSystemRenderMode.VerticalBillboard,ParticleSystemRenderMode.Mesh}) {
            Reset();
            r.renderMode=mode;
            if(mode==ParticleSystemRenderMode.Mesh) r.mesh=source;
            r.lengthScale=1.5f;
            r.velocityScale=.25f;
            p.Emit(new ParticleSystem.EmitParams {velocity=Vector3.right*2},1);
            p.Simulate(.5f,false,false,false);
            cam.transform.rotation=Quaternion.Euler(mode==ParticleSystemRenderMode.HorizontalBillboard?90:0,0,0);
            cam.transform.position=cam.transform.rotation*Vector3.back*5;
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            bounds.Add(mesh.vertexCount);
            for(int i=0;i<3;i++)bounds.Add(mesh.bounds.center[i]);
            for(int i=0;i<3;i++)bounds.Add(mesh.bounds.size[i]);
            o.Picture(mode.ToString(),cam,1280,720);
        }
        o.Write("modes",bounds.ToArray());
        Reset();
        r.renderMode=ParticleSystemRenderMode.Billboard;
        var trail=p.trails;
        trail.enabled=true; trail.lifetime=1; trail.minVertexDistance=.01f;trail.widthOverTrail=1;
        r.trailMaterial=new Material(Shader.Find("Unlit/Color")){color=Color.green};
        main.startSize=.4f;
        p.Emit(new ParticleSystem.EmitParams {position=Vector3.left,velocity=Vector3.right*2},1);
        for(int j=0;j<60;j++)p.Simulate(1f/60,false,false,false);
        o.Picture("twoMaterials",cam,1280,720);
        Reset();
        trail.enabled=false;
        var a=new ParticleSystem.Particle[4];
        var order=new List<float>();
        foreach(ParticleSystemSortMode mode in System.Enum.GetValues(typeof(ParticleSystemSortMode))) {
            r.sortMode=mode;
            Reset();
            foreach(var v in new[]{new Vector3(-4,0,0),new Vector3(0,0,1),new Vector3(1,0,-1)}){
                p.Emit(new ParticleSystem.EmitParams{position=v},1);
                p.Simulate(.1f,false,false,false);
            }
            r.BakeMesh(mesh,cam,ParticleSystemBakeMeshOptions.Default);
            order.Add((float)mode);
            for(int i=0;i<12;i+=4)order.Add(Mathf.Round(mesh.vertices[i].x));
        }
        o.Write("sortOrder",order.ToArray());
        Reset();
        var vmod=p.velocityOverLifetime;
        vmod.enabled=true; vmod.space=ParticleSystemSimulationSpace.Local;
        vmod.orbitalZ=1;vmod.orbitalOffsetX=.5f;
        var steps=new List<float>();
        foreach(float radial in new[]{0,.25f}){
            vmod.radial=radial;
            foreach(float dt in new[]{1f/60,1f/64,.1f,.25f,.5f,1f}){
                Reset();
                p.Emit(new ParticleSystem.EmitParams {position=Vector3.right},1);
                p.Simulate(dt,false,false,false);
                p.GetParticles(a);
                steps.AddRange(new[]{dt,a[0].position.x,a[0].position.y,a[0].animatedVelocity.x,a[0].animatedVelocity.y});
            }
        }
        o.Write("orbitSteps",steps.ToArray());
        vmod.radial=0;
        steps.Clear();
        foreach(float dt in new[]{.001f,.005f,.01f,.0125f,.014f,1f/64,.016f,1f/60,.017f,.02f,.025f,.029f,.03f}){
            Reset();
            p.Emit(new ParticleSystem.EmitParams {position=Vector3.right},1);
            p.Simulate(dt,false,false,false);
            p.GetParticles(a);
            steps.AddRange(new[]{dt,a[0].position.x,a[0].position.y});
        }
        o.Write("angles",steps.ToArray());
        steps.Clear();
        foreach(float speed in new[]{.25f,.5f,1f,2f}) {
            Reset();vmod.orbitalZ=speed;
            p.Emit(new ParticleSystem.EmitParams {position=Vector3.right},1);
            p.Simulate(1f/64,false,false,false);
            p.GetParticles(a);
            steps.AddRange(new[]{speed,a[0].animatedVelocity.x,a[0].animatedVelocity.y});
        }
        o.Write("angles64",steps.ToArray());
        vmod.enabled=false;
        Reset();
        shape.enabled=true;
        shape.shapeType=ParticleSystemShapeType.Box;
        Vector3 Sample(uint seed){
            Reset();
            p.randomSeed=seed;
            p.Emit(1);
            p.GetParticles(a);
            return a[0].position;
        }
        var first=Sample(123);
        o.Write("seedReplay",first==Sample(123)?1:0,first!=Sample(456)?1:0);
        Reset();
        shape.enabled=false;
        p.randomSeed=123;
        o.Write("seed",p.randomSeed,p.useAutoRandomSeed);
        var noise=p.noise;
        noise.enabled=true; noise.frequency=.5f; noise.strength=1;noise.damping=false;
        p.Emit(new ParticleSystem.EmitParams {position=Vector3.right,randomSeed=12},1);
        var path=new List<float>();
        for(int i=0;i<10;i++){
            p.Simulate(.1f,false,false,false);
            p.GetParticles(a);
            for(int j=0;j<3;j++)path.Add(a[0].position[j]);
        }
        o.Write("noisePath",path.ToArray());
        Reset();
        noise.separateAxes=true;
        noise.strengthX=1;noise.strengthY=2;noise.strengthZ=3;
        noise.remapEnabled=true;
        noise.remapX=.25f;noise.remapY=.5f;noise.remapZ=.75f;
        noise.positionAmount=.5f;
        noise.rotationAmount=.25f;
        noise.sizeAmount=.5f;
        main.startSize=1;
        p.Emit(1);
        path.Clear();
        for(int i=0;i<300;i++) {
            if(i==150){
                noise.strengthXMultiplier=2;noise.strengthYMultiplier=3;noise.strengthZMultiplier=4;
                noise.remapXMultiplier=.5f;noise.remapYMultiplier=.25f;noise.remapZMultiplier=.5f;
            }
            p.Simulate(1f/60,false,false,false);
            path.Add(p.GetParticles(a));
            for(int j=0;j<3;j++)path.Add(a[0].position[j]);
            path.Add(a[0].rotation);path.Add(a[0].GetCurrentSize(p));
            for(int j=0;j<3;j++)path.Add(a[0].animatedVelocity[j]);
        }
        o.Write("noiseRemap",path.ToArray());
        Reset();path.Clear();
        noise.separateAxes=false;noise.strength=2;noise.remap=.25f;
        noise.frequency=.5f;noise.damping=true;
        p.Emit(1);
        for(int i=0;i<300;i++) {
            if(i==60)noise.remapMultiplier=.75f;
            if(i==120)noise.frequency=2;
            if(i==180)noise.strengthMultiplier=.5f;
            if(i==240)noise.damping=false;
            p.Simulate(1f/64,false,false,false);p.GetParticles(a);
            foreach(var point in new[]{a[0].position,a[0].animatedVelocity})for(int j=0;j<3;j++)path.Add(point[j]);
        }
        o.Write("noiseSingle",path.ToArray());
    }
}
