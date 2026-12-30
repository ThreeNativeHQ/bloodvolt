using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class Details {
    static Vector3 P(float x,float z=0)=>new Vector3(x,0,z);
    static NavMeshBuildSource Box(float x,float w)=>new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.Translate(new Vector3(x,-.5f,0)),size=new Vector3(w,1,20) };
    static void Bake(bool split){
        NavMesh.RemoveAllNavMeshData();
        var sources=split?new List<NavMeshBuildSource>{Box(-9,14),Box(9,14)}:new List<NavMeshBuildSource>{Box(0,32)};
        NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,new Bounds(Vector3.zero,new Vector3(36,10,22)),Vector3.zero,Quaternion.identity));
    }
    static bool Blocked(float z=0)=>NavMesh.Raycast(P(-7,z),P(7,z),out _,-1);
    static float Length(float z,bool reverse){
        var path=new NavMeshPath();
        float x=reverse?9:-9;
        NavMesh.CalculatePath(P(x,z),P(-x,z),-1,path);
        if(path.status!=NavMeshPathStatus.PathComplete)return -1;
        var v=path.corners;
        float n=0;
        for(int i=1;i<v.Length;i++)n+=Vector3.Distance(v[i-1],v[i]);
        return n;
    }
    public static IEnumerator Run(Oracle o){
        Bake(true);
        for(int i=0;i<2;i++){
            var link=NavMesh.AddLink(new NavMeshLinkData{startPosition=P(-3),endPosition=P(3),bidirectional=i==1,width=i*8,costModifier=-1,area=2});
            o.Write("width"+i,Length(3,false),Length(3,true));
            var g=new GameObject();
            g.transform.position=P(-12);
            var a=g.AddComponent<NavMeshAgent>();
            a.autoRepath=i==1;
            a.destination=P(9);
            for(int j=0;j<20;j++)yield return null;
            NavMesh.RemoveLink(link);
            for(int j=0;j<20;j++)yield return null;
            bool active=a.hasPath;
            link=NavMesh.AddLink(new NavMeshLinkData{startPosition=P(-3),endPosition=P(3),area=2,costModifier=-1});
            for(int j=0;j<420;j++)yield return null;
            o.Write("lost"+i,active,g.transform.position.x,a.hasPath);
            Object.DestroyImmediate(g);
            NavMesh.RemoveLink(link);
        }
        for(int i=0;i<2;i++){
            var direct=NavMesh.AddLink(new NavMeshLinkData{startPosition=P(-3),endPosition=P(3),area=2,costModifier=i==0?-1:50});
            var alternate=NavMesh.AddLink(new NavMeshLinkData{startPosition=P(-3,6),endPosition=P(3,6),area=2,costModifier=1});
            o.Write("cost"+i,Length(0,false));
            NavMesh.RemoveLink(direct);NavMesh.RemoveLink(alternate);
        }
        Bake(false);
        var obstacle=new GameObject();
        var obs=obstacle.AddComponent<NavMeshObstacle>();
        obs.shape=NavMeshObstacleShape.Capsule;
        obs.center=P(0,3);
        obs.height=4;obs.radius=1.5f;
        obs.carvingMoveThreshold=1;
        obs.carvingTimeToStationary=.5f;
        obs.carveOnlyStationary=true;
        obs.carving=true;
        for(int j=0;j<5;j++)yield return null;
        bool early=Blocked(3);
        for(int j=0;j<40;j++)yield return null;
        o.Write("capsule",early,Blocked(),Blocked(3),Blocked(4),Blocked(6));
        obstacle.transform.position=P(.25f);
        for(int j=0;j<4;j++)yield return null;
        bool small=Blocked(3);
        obstacle.transform.position=P(3);
        for(int j=0;j<4;j++)yield return null;
        bool large=Blocked(3);
        for(int j=0;j<40;j++)yield return null;
        o.Write("threshold",small,large,Blocked(3));
        Object.DestroyImmediate(obstacle);
        Bake(false);
        for(int i=0;i<2;i++){
            NavMesh.avoidancePredictionTime=i==0?.2f:3;
            var g=new GameObject();
            g.transform.position=P(-5);
            var a=g.AddComponent<NavMeshAgent>();
            a.destination=P(6);
            var other=new GameObject();
            var b=other.AddComponent<NavMeshAgent>();
            b.isStopped=true;
            float earlyZ=0;
            for(int j=0;j<60;j++){yield return null;earlyZ=Mathf.Max(earlyZ,Mathf.Abs(g.transform.position.z));}
            o.Write("horizon"+i,earlyZ,g.transform.position.x);
            Object.DestroyImmediate(other);
            Object.DestroyImmediate(g);
        }
        for(int i=0;i<2;i++){
            NavMesh.RemoveAllNavMeshData();
            var settings=NavMesh.GetSettingsByIndex(0);
            settings.overrideTileSize=true; settings.tileSize=32;
            var course=new List<NavMeshBuildSource>{Box(0,110)};
            NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings,course,new Bounds(Vector3.zero,new Vector3(112,10,22)),Vector3.zero,Quaternion.identity));
            NavMesh.pathfindingIterationsPerFrame=i==0?1:100;
            var g=new GameObject();
            g.transform.position=P(-50);
            var a=g.AddComponent<NavMeshAgent>();
            a.destination=P(50);
            int frames=0;
            while(a.pathPending&&frames<120){yield return null;frames++;}
            o.Write("budget"+i,frames);
            Object.DestroyImmediate(g);
        }
        Bake(false);
        for(int i=0;i<2;i++){
            var g=new GameObject();
            g.transform.position=P(-4);
            var a=g.AddComponent<NavMeshAgent>();
            a.destination=P(5);
            var other=new GameObject();
            other.transform.position=P(0,1.5f);
            var moving=other.AddComponent<NavMeshObstacle>();
            moving.shape=NavMeshObstacleShape.Capsule;
            moving.radius=.6f;
            moving.height=3;
            float drift=0;
            for(int j=0;j<75;j++){
                moving.velocity=P(0,i==0?0:-1.6f);
                yield return null;
                drift=Mathf.Max(drift,Mathf.Abs(g.transform.position.z));
            }
            o.Write("velocity"+i,drift,g.transform.position.x);
            Object.DestroyImmediate(other);
            Object.DestroyImmediate(g);
        }
        var detachedAgent=new NavMeshAgent();
        var detachedObstacle=new NavMeshObstacle();
        o.Write("detached",detachedAgent==null,detachedObstacle==null);
    }
}
