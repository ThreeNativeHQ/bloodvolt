using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class Enemies {
    static Vector3 P(float x,float z=0)=>new Vector3(x,0,z);
    static NavMeshBuildSource Box(float x,float w)=>new NavMeshBuildSource {
        transform=Matrix4x4.Translate(new Vector3(x,-.5f,0)),size=new Vector3(w,1,30),shape=NavMeshBuildSourceShape.Box
    };
    static NavMeshAgent Agent(float x,float z=0) {
        var g=new GameObject();
        g.transform.position=P(x,z);
        return g.AddComponent<NavMeshAgent>();
    }
    static void Remove(NavMeshAgent a)=>Object.DestroyImmediate(a.gameObject);
    static void Surface(bool split){
        NavMesh.RemoveAllNavMeshData();
        var boxes=split?new List<NavMeshBuildSource>{Box(-9,14),Box(9,14)}:new List<NavMeshBuildSource>{Box(0,32)};
        var data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),boxes,new Bounds(Vector3.zero,new Vector3(34,8,32)),Vector3.zero,Quaternion.identity);
        NavMesh.AddNavMeshData(data);
    }
    public static IEnumerator Run(Oracle o){
        int n=NavMesh.GetSettingsCount();
        var custom=NavMesh.CreateSettings();
        o.Write("create",NavMesh.GetSettingsCount()==n+1,NavMesh.GetSettingsByIndex(n).agentTypeID==custom.agentTypeID,custom.agentTypeID!=0);
        NavMesh.RemoveSettings(custom.agentTypeID);
        o.Write("remove",NavMesh.GetSettingsCount()==n,NavMesh.GetSettingsByID(custom.agentTypeID).agentTypeID);
        o.Write("names", (object)NavMesh.GetAreaNames());
        Surface(false);
        int pre=0;
        NavMesh.OnNavMeshPreUpdate cb=()=>pre++;
        NavMesh.onPreUpdate+=cb;
        var a=Agent(-9);
        a.agentTypeID=0;
        a.angularSpeed=30;
        a.baseOffset=1;
        a.destination=P(8);
        for(int i=0;i<60;i++)yield return null;
        NavMesh.onPreUpdate-=cb;
        Vector3 p=a.transform.position;
        o.Write("turn",pre>0,p.x>-8,p.y>.9f,p.y<1.3f,a.transform.forward.x>.3f,a.transform.forward.x<.7f,a.isOnNavMesh);
        bool blocked=a.SamplePathPosition(-1,2,out var hit);
        o.Write("sample",blocked,hit.position.x>p.x+1.5f,hit.position.x<p.x+2.5f,hit.mask,hit.hit,hit.distance);
        Remove(a);
        for(int i=0;i<2;i++){
            a=Agent(-6);
            a.autoBraking=i==0;
            a.acceleration=4;
            a.destination=P(0);
            float max=-6,approach=0;
            for(int j=0;j<210;j++){yield return null;max=Mathf.Max(max,a.transform.position.x);if(a.transform.position.x<-.25f)approach=a.velocity.x;}
            o.Write("brake"+i,max,approach);
            Remove(a);
        }
        a=Agent(-6);
        a.nextPosition=P(-5);
        for(int i=0;i<15;i++){a.velocity=P(3);yield return null;}
        o.Write("manual",a.transform.position.x> -5,a.transform.position.x< -4);
        Remove(a);
        for(int i=0;i<7;i++){
            a=Agent(-4);
            var b=Agent(0);
            a.obstacleAvoidanceType=i==0?ObstacleAvoidanceType.NoObstacleAvoidance:ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            if(i>=4)a.obstacleAvoidanceType=(ObstacleAvoidanceType)(i-3);
            a.avoidancePriority=i==2?1:90;
            b.avoidancePriority=50;
            a.radius=b.radius=i==3?.8f:.4f;
            a.height=b.height=1;
            b.isStopped=true;
            a.destination=P(4);
            float drift=0,clearance=10;
            for(int j=0;j<180;j++){
                yield return null;
                drift=Mathf.Max(drift,Mathf.Abs(a.transform.position.z));
                clearance=Mathf.Min(clearance,Vector3.Distance(a.transform.position,b.transform.position));
            }
            o.Write("avoid"+i,drift,clearance,a.transform.position.x);
            Remove(a);Remove(b);
        }
        // Same crossing in projection on two storeys. Only tall agents overlap vertically.
        NavMesh.RemoveAllNavMeshData();
        var top=Box(0,32);
        top.transform=Matrix4x4.Translate(new Vector3(0,3f,0));
        var floors=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),new List<NavMeshBuildSource>{Box(0,32),top},new Bounds(Vector3.zero,new Vector3(34,10,32)),Vector3.zero,Quaternion.identity);
        NavMesh.AddNavMeshData(floors);
        for(int i=0;i<2;i++){
            a=Agent(-4);
            var g=new GameObject();
            g.transform.position=new Vector3(0,3.5f,0);
            var b=g.AddComponent<NavMeshAgent>();
            b.isStopped=true;
            a.height=b.height=i==0?1:5;
            a.destination=P(4);
            float drift=0;
            for(int j=0;j<160;j++){
                yield return null;
                drift=Mathf.Max(drift,Mathf.Abs(a.transform.position.z));
            }
            o.Write("height"+i,drift,a.transform.position.x,b.transform.position.y);
            Remove(a);Remove(b);
        }
        Surface(true);
        var link=NavMesh.AddLink(new NavMeshLinkData { startPosition=P(-3),endPosition=P(3),area=2,costModifier=-1,bidirectional=true });
        var owner=new GameObject();
        NavMesh.SetLinkOwner(link,owner);
        a=Agent(-8);
        a.autoTraverseOffMeshLink=false;
        var path=new NavMeshPath();
        a.CalculatePath(P(8),path);
        bool set=a.SetPath(path);
        bool next=false;
        for(int j=0;j<240 && !a.isOnOffMeshLink;j++){
            yield return null;
            next|=a.nextOffMeshLinkData.valid;
        }
        var d=a.currentOffMeshLinkData;
        o.Write("link",set,next,a.isOnOffMeshLink,d.valid,d.activated,d.owner==owner,d.startPos.x< -2,d.endPos.x>2,(int)d.linkType,NavMesh.IsLinkOccupied(link));
        a.ActivateCurrentOffMeshLink(false);
        o.Write("toggle",a.currentOffMeshLinkData.activated,NavMesh.IsLinkActive(link));
        a.ActivateCurrentOffMeshLink(true);
        a.CompleteOffMeshLink();
        for(int j=0;j<8;j++)yield return null;
        o.Write("finish",a.isOnOffMeshLink,a.transform.position.x>2,NavMesh.IsLinkOccupied(link));
        Remove(a);
        a=Agent(-8);
        a.autoTraverseOffMeshLink=true;
        a.path=path;
        for(int j=0;j<355;j++)yield return null;
        o.Write("auto",a.transform.position.x>7);
        Remove(a);
        NavMesh.RemoveLink(link);
        Object.DestroyImmediate(owner);
        for(int i=0;i<2;i++){
            link=NavMesh.AddLink(new NavMeshLinkData { startPosition=P(-3),endPosition=P(3),area=2,costModifier=-1,bidirectional=true });
            a=Agent(-8);
            a.autoRepath=i==1;
            a.destination=P(8);
            for(int j=0;j<20;j++)yield return null;
            a.areaMask=1;
            bool stale=a.isPathStale;
            for(int j=0;j<50;j++)yield return null;
            o.Write("stale"+i,stale,a.isPathStale,a.hasPath,(int)a.pathStatus,a.transform.position.x);
            Remove(a);
            NavMesh.RemoveLink(link);
        }
        for(int i=0;i<2;i++){
            a=Agent(-8);
            a.autoRepath=i==1;
            a.destination=P(8);
            for(int j=0;j<180;j++)yield return null;
            link=NavMesh.AddLink(new NavMeshLinkData { startPosition=P(-3),endPosition=P(3),area=2,costModifier=-1,bidirectional=true });
            for(int j=0;j<300;j++)yield return null;
            o.Write("repath"+i,a.transform.position.x>2,a.transform.position.x,a.hasPath);
            Remove(a);
            NavMesh.RemoveLink(link);
        }
    }
}
