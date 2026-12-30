using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class Builds {
    static Vector3 P(float x,float y=0,float z=0)=>new Vector3(x,y,z);
    static Bounds bounds=new Bounds(Vector3.zero,P(32,16,24));
    static NavMeshBuildSource Box(float x=0,float y=-.5f,float w=24,float h=1,float d=16)=>new NavMeshBuildSource {
        transform=Matrix4x4.Translate(P(x,y)),size=P(w,h,d),shape=NavMeshBuildSourceShape.Box
    };
    static NavMeshData Bake(NavMeshBuildSettings b,params NavMeshBuildSource[] sources){
        NavMesh.RemoveAllNavMeshData();
        var data=NavMeshBuilder.BuildNavMeshData(b,new List<NavMeshBuildSource>(sources),bounds,Vector3.zero,Quaternion.identity);
        if(data)NavMesh.AddNavMeshData(data);
        return data;
    }
    static bool Sample(float x,float y=0,float z=0,int type=0){
        return NavMesh.SamplePosition(P(x,y,z),out _,.4f,new NavMeshQueryFilter {agentTypeID=type,areaMask=-1});
    }
    static int Route(float y=0,bool reverse=false){
        var path=new NavMeshPath();
        var a=P(-7,y);var b=P(7);
        NavMesh.CalculatePath(reverse?b:a,reverse?a:b,-1,path);
        return (int)path.status;
    }
    public static IEnumerator Run(Oracle o){
        var initial=NavMesh.GetSettingsByIndex(0);
        var b=initial;
        for(int i=0;i<3;i++){
            var left=Box(-6,-.5f,10); var right=Box(6,-.5f,10);
            left.generateLinks=i!=0;
            right.generateLinks=i!=0;
            b.maxJumpAcrossDistance=5;
            if(i==2){
                left=Box(-6,2.5f,12);
                left.generateLinks=true;
                right=Box(6,-.5f,12);
                b.maxJumpAcrossDistance=0;
                b.ledgeDropHeight=4;
            }
            Bake(b,left,right);
            float y=i==2?3:0;
            o.Write("links"+i,Route(y),Route(y,true));
        }
        b=initial;
        var data=Bake(b,Box(-7,-.5f,8));
        var sources=new List<NavMeshBuildSource>{Box(7,-.5f,8)};
        var op=NavMeshBuilder.UpdateNavMeshDataAsync(data,b,sources,bounds);
        bool done=false;
        op.completed+=_=>done=true;
        for(int j=0;j<300&&!done;j++)yield return null;
        o.Write("async",done,op.isDone,op.progress,Sample(-7),Sample(7));
        op=NavMeshBuilder.UpdateNavMeshDataAsync(data,b,new List<NavMeshBuildSource>{Box(-7,-.5f,8)},bounds);
        NavMeshBuilder.Cancel(data);
        for(int j=0;j<60&&!op.isDone;j++)yield return null;
        o.Write("cancel",op.isDone,Sample(-7),Sample(7));
        for(int i=0;i<3;i++){
            var shape=Box(0,0,4,6,4);
            shape.shape=i==0?NavMeshBuildSourceShape.Sphere:i==1?NavMeshBuildSourceShape.Capsule:NavMeshBuildSourceShape.ModifierBox;
            shape.area=1;
            Bake(b,Box(),shape);
            o.Write("shape"+i,Sample(0),Sample(1),Sample(5),NavMesh.Raycast(P(-7),P(7),out var hit,-1),hit.position.x,hit.normal.x,hit.distance);
        }
        var root=new GameObject();
        var child=new GameObject();
        child.transform.parent=root.transform;
        child.AddComponent<SphereCollider>().radius=2;
        child.AddComponent<CapsuleCollider>().height=5;
        for(int i=0;i<3;i++){
            var m=new NavMeshBuildMarkup {root=root.transform,applyToChildren=i!=0,overrideArea=true,area=2,overrideGenerateLinks=true,generateLinks=true,overrideIgnore=true,ignoreFromBuild=i==2};
            NavMeshBuilder.CollectSources(root.transform,-1,NavMeshCollectGeometry.PhysicsColliders,0,false,new List<NavMeshBuildMarkup>{m},false,sources);
            o.Write("collect"+i,sources.Count);
            foreach(var src in sources)o.Write("src"+i+src.shape,src.area,src.generateLinks,src.size.x,src.size.y,src.size.z);
        }
        Object.DestroyImmediate(root);
        for(int i=0;i<2;i++){
            b=initial;b.agentHeight=i==0?2:4;
            Bake(b,Box(),Box(0,3.5f,8));
            bool clearance=Sample(0);
            b=initial;b.agentRadius=i==0?.4f:2;
            Bake(b,Box());
            bool edge=Sample(11);
            b=initial;b.agentClimb=i==0?.1f:.75f;
            Bake(b,Box(),Box(6,0,12));
            int steps=Route();
            b=initial;b.agentSlope=i==0?10:40;
            var slope=Box(0,-.5f,10);
            slope.transform=Matrix4x4.TRS(P(0,-.5f),Quaternion.Euler(0,0,25),Vector3.one);
            Bake(b,slope);
            bool ramp=Sample(0);
            b=initial;b.minRegionArea=i==0?0:50;
            Bake(b,Box(0,-.5f,5,1,5));
            o.Write("settings"+i,clearance,edge,steps,ramp,Sample(0));
        }
        b=initial;
        b.overrideTileSize=true;b.tileSize=32;b.overrideVoxelSize=true;b.voxelSize=.25f;
        data=Bake(b,Box());
        o.Write("tiles",Route(),data.sourceBounds.size.x,data.sourceBounds.size.z);
        NavMesh.RemoveAllNavMeshData();
        data.position=P(18);data.rotation=Quaternion.Euler(0,90,0);
        NavMesh.AddNavMeshData(data);
        o.Write("pose",Sample(0),Sample(18,0,10),Sample(28));
        var profile=NavMesh.CreateSettings();
        profile.agentRadius=1;
        profile.agentHeight=2;
        profile.agentSlope=45;
        profile.agentClimb=.5f;
        data=Bake(profile,Box(-7,-.5f,8));
        var instance=NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(initial,new List<NavMeshBuildSource>{Box(7,-.5f,8)},bounds,Vector3.zero,Quaternion.identity));
        var g=new GameObject();
        instance.owner=g;
        g.transform.position=P(7);
        var a=g.AddComponent<NavMeshAgent>();
        yield return null;
        o.Write("profiles",Sample(-7),Sample(7),Sample(-7,0,0,profile.agentTypeID),Sample(7,0,0,profile.agentTypeID),a.navMeshOwner==g);
        a.enabled=false;
        a.agentTypeID=profile.agentTypeID;
        g.transform.position=P(-7);
        a.enabled=true;
        a.destination=P(-5);
        for(int i=0;i<60;i++)yield return null;
        o.Write("custom",a.isOnNavMesh,g.transform.position.x> -6);
        Object.DestroyImmediate(g);
        NavMesh.RemoveSettings(profile.agentTypeID);
        b=initial;
        o.Write("valid",b.ValidationReport(bounds).Length);
        b.agentClimb=8;
        o.Write("invalid",(object)b.ValidationReport(bounds));
    }
}
