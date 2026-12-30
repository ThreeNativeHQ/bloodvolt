using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public static class Probe {
    public static IEnumerator Run(Oracle o) {
        var random=new System.Random(42);
        for(int n=3;n<=6;n++) {
            var ratios=new List<float>();
            var v=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            for(int i=0;i<n;i++) {
                float ratio=random.Next(1,80), side=Mathf.Sqrt(ratio);
                ratios.Add(ratio);
                v.Add(Vector3.zero);v.Add(Vector3.right*side);v.Add(Vector3.up*side);
                uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);
                for(int j=0;j<3;j++) indices.Add(3*i+j);
            }
            var mesh=new Mesh{vertices=v.ToArray(),uv=uv.ToArray()};
            var result=new List<float>();
            for(int i=0;i<n;i++) {
                mesh.triangles=indices.ToArray();
                mesh.RecalculateUVDistributionMetric(0);
                result.Add(mesh.GetUVDistributionMetric(0));
                indices.AddRange(indices.GetRange(0,3));indices.RemoveRange(0,3);
            }
            o.Write("ratios"+n,ratios.ToArray(),result.ToArray());
        }
        // Separate surface area from UV area, then move a single outlier.
        foreach(bool equalArea in new[]{false,true}) {
            var results=new List<float>();
            foreach(int n in new[]{3,4,5,6,8,10,16,32}) {
                foreach(float high in new[]{2f,4f,10f,100f,10000f}) {
                    var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
                    for(int j=0;j<n;j++) {
                        float ratio=j==0?high:1,side=equalArea?1:Mathf.Sqrt(ratio),u=side/Mathf.Sqrt(ratio);
                        v.Add(Vector3.zero);v.Add(Vector3.right*side);v.Add(Vector3.up*side);
                        uv.Add(Vector2.zero);uv.Add(Vector2.right*u);uv.Add(Vector2.up*u);
                        ix.Add(3*j);ix.Add(3*j+1);ix.Add(3*j+2);
                    }
                    var m=new Mesh{vertices=v.ToArray(),uv=uv.ToArray(),triangles=ix.ToArray()};
                    m.RecalculateUVDistributionMetric(0);results.Add(m.GetUVDistributionMetric(0));
                }
            }
            o.Write("equalArea"+equalArea,results.ToArray());
        }
        var cam=new GameObject("Eye").AddComponent<Camera>();
        cam.transform.position=new Vector3(0,6,-4);
        cam.transform.LookAt(Vector3.zero);
        cam.orthographic=true;cam.orthographicSize=3;
        cam.clearFlags=CameraClearFlags.SolidColor;
        var light=new GameObject("Sun").AddComponent<Light>();
        light.type=LightType.Directional;light.shadows=LightShadows.Hard;
        light.transform.rotation=Quaternion.Euler(45,60,0);
        light.shadowBias=.001f;light.shadowNormalBias=0;
        QualitySettings.shadows=ShadowQuality.All;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position=Vector3.down*.05f;floor.transform.localScale=new Vector3(14,.1f,14);
        floor.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Standard"));
        var p=new GameObject("Caster").AddComponent<ParticleSystem>();
        p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=p.main;main.startSpeed=0;main.startSize=4;main.startLifetime=10;
        var shape=p.shape;shape.enabled=false;
        var em=p.emission;em.enabled=false;
        var r=p.GetComponent<ParticleSystemRenderer>();
        r.maxParticleSize=2;r.renderMode=ParticleSystemRenderMode.HorizontalBillboard;
        r.sharedMaterial=r.trailMaterial=new Material(Shader.Find("Particles/Standard Surface"));
        r.receiveShadows=true;
        r.sharedMaterial.color=Color.red;
        var tr=p.trails;
        o.Write("defaults",r.shadowBias,tr.shadowBias);
        foreach(bool ribbon in new[]{false,true}) {
            p.Clear();
            if(ribbon) {
                r.renderMode=ParticleSystemRenderMode.Billboard;tr.enabled=true;tr.mode=ParticleSystemTrailMode.Ribbon;tr.splitSubEmitterRibbons=false;tr.generateLightingData=true;
                tr.sizeAffectsWidth=false;tr.widthOverTrail=2;main.startSize=.01f;
                r.trailMaterial=new Material(Shader.Find("Particles/Standard Surface")){color=Color.blue};
                r.trailMaterial.SetInt("_Cull",0);
                for(int i=0;i<5;i++){p.Emit(new ParticleSystem.EmitParams{position=new Vector3(i-2,.65f,0)},1);p.Simulate(.01f,false,false,false);}
            } else p.Emit(new ParticleSystem.EmitParams{position=Vector3.up*.3f},1);
            if(ribbon) {var trailMesh=new Mesh();r.BakeTrailsMesh(trailMesh,cam,ParticleSystemBakeMeshOptions.Default);o.Write("trailVertices",trailMesh.vertexCount);}
            var biases=new List<float>();
            foreach(float bias in new[]{-1f,0f,.5f,1f,5f}) {
                r.shadowCastingMode=bias<0?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                r.shadowBias=ribbon?0:Mathf.Max(0,bias);tr.shadowBias=ribbon?Mathf.Max(0,bias):0;
                biases.Add(ribbon?tr.shadowBias:r.shadowBias);
                yield return null;
                o.Picture((ribbon?"trail":"quad")+bias,cam,1280,720);
            }
            o.Write(ribbon?"trailBias":"quadBias",biases.ToArray());
        }
        tr.enabled=false;r.renderMode=ParticleSystemRenderMode.Stretch;r.lengthScale=1;r.velocityScale=0;
        main.startSize=1;cam.orthographic=false;
        var sweep=new List<float>();
        foreach(bool angled in new[]{true,false}) {
            cam.transform.position=angled?new Vector3(1,2,-6):Vector3.back*5;
            cam.transform.rotation=angled?Quaternion.Euler(10,-15,25):Quaternion.identity;
            foreach(var v in new[]{new Vector3(3,4,0),new Vector3(1,0,1),new Vector3(1,1,0)}) {
                foreach(float scale in new[]{.999999f,1f,1.000001f}) {
                    p.Clear();p.Emit(new ParticleSystem.EmitParams{position=Vector3.zero,velocity=v*scale},1);
                    var baked=new Mesh();r.BakeMesh(baked,cam,ParticleSystemBakeMeshOptions.Default);
                    sweep.Add(cam.worldToCameraMatrix.MultiplyVector(v*scale).sqrMagnitude);
                    sweep.Add((baked.vertices[0]-baked.vertices[1]).magnitude);
                }
            }
        }
        o.Write("stretchSweep",sweep.ToArray());
    }
}
