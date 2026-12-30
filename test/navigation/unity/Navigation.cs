using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class Navigation {
    static NavMeshBuildSource Box(float x,float y,float z,float w,float h,float d) =>
        new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Box, size=new Vector3(w,h,d),
            transform=Matrix4x4.Translate(new Vector3(x,y,z)) };
    static void Path(Oracle o,string key) {
        var p=new NavMeshPath();
        bool ok=NavMesh.CalculatePath(new Vector3(-12,0,0),new Vector3(12,0,0),NavMesh.AllAreas,p);
        float length=0;
        var v=p.corners;
        for(int i=1;i<v.Length;i++) length+=Vector3.Distance(v[i-1],v[i]);
        o.Write(key,ok,(int)p.status,length);
    }
    public static IEnumerator Run(Oracle o) {
        var settings=NavMesh.GetSettingsByIndex(0);
        var id=NavMesh.GetSettingsByID(settings.agentTypeID);
        o.Write("settings",NavMesh.GetSettingsCount(),id.agentTypeID,id.agentRadius,id.agentHeight,id.agentSlope,id.agentClimb,
            NavMesh.GetSettingsNameFromID(id.agentTypeID)=="Humanoid",NavMesh.GetAreaFromName("Walkable"),
            NavMesh.GetAreaFromName("Not Walkable"),NavMesh.GetAreaFromName("Jump"),NavMesh.GetAreaFromName("unknown"));
        var bounds=new Bounds(Vector3.zero,new Vector3(36,10,48));
        for(int i=0;i<5;i++){
            var sources=new List<NavMeshBuildSource>{Box(0,-.5f,0,32,1,44)};
            if(i>0) sources.Add(Box(0,1.5f,0,2,3,i==4?44:i*4));
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            var instance=NavMesh.AddNavMeshData(data);
            Path(o,"level"+i);
            if(i==4){
                var link=NavMesh.AddLink(new NavMeshLinkData {
                    startPosition=new Vector3(-3,0,0),endPosition=new Vector3(3,0,0),
                    area=2,bidirectional=true,costModifier=-1,width=0,agentTypeID=0
                });
                Path(o,"linked");
                var owner=new GameObject();
                NavMesh.SetLinkOwner(link,owner);
                o.Write("link",NavMesh.IsLinkActive(link),NavMesh.GetLinkOwner(link)==owner,NavMesh.IsLinkOccupied(link));
                Object.Destroy(owner);
                var alternative=NavMesh.AddLink(new NavMeshLinkData {
                    startPosition=new Vector3(-3,0,0),endPosition=new Vector3(3,0,0),
                    area=0,bidirectional=true,costModifier=-1
                },new Vector3(0,0,6),Quaternion.identity);
                float cost=NavMesh.GetAreaCost(2);
                NavMesh.SetAreaCost(2,50);
                Path(o,"expensive");
                NavMesh.SetAreaCost(2,cost);
                var custom=new NavMeshQueryFilter { areaMask=-1,agentTypeID=0 };
                custom.SetAreaCost(2,50);
                var detour=new NavMeshPath();
                NavMesh.CalculatePath(new Vector3(-12,0,0),new Vector3(12,0,0),custom,detour);
                o.Write("cost",custom.GetAreaCost(2),System.Array.Exists(detour.corners,c=>c.z>4));
                var walker=new GameObject();
                walker.transform.position=new Vector3(-12,0,0);
                var local=walker.AddComponent<NavMeshAgent>();
                local.SetAreaCost(2,50);
                local.CalculatePath(new Vector3(12,0,0),detour);
                bool avoided=System.Array.Exists(detour.corners,c=>c.z>4);
                NavMesh.RemoveLink(alternative);
                local.areaMask=1;
                local.CalculatePath(new Vector3(12,0,0),detour);
                o.Write("agentCost",local.GetAreaCost(2),avoided,(int)detour.status);
                Object.DestroyImmediate(walker);
                NavMesh.SetLinkActive(link,false);
                Path(o,"disabled");
                NavMesh.RemoveLink(link);
                o.Write("linkRemoved",NavMesh.IsLinkValid(link));
            }
            o.Write("valid"+i,instance.valid);
            instance.Remove();
            o.Write("removed"+i,instance.valid);
        }
        var mesh=new Mesh {
            vertices=new[]{new Vector3(-16,0,-6),new Vector3(-16,0,6),new Vector3(16,0,6),new Vector3(16,0,-6)},
            triangles=new[]{0,1,2,0,2,3}
        };
        var surface=new NavMeshData(0);
        var geometry=new List<NavMeshBuildSource>{new NavMeshBuildSource {
            shape=NavMeshBuildSourceShape.Mesh,sourceObject=mesh,transform=Matrix4x4.identity,area=2
        }};
        bool updated=NavMeshBuilder.UpdateNavMeshData(surface,settings,geometry,bounds);
        var attached=NavMesh.AddNavMeshData(surface,Vector3.zero,Quaternion.identity);
        Path(o,"mesh");
        bool allowed=NavMesh.SamplePosition(Vector3.zero,out var sample,1,4);
        o.Write("area",updated,attached.valid,allowed,sample.mask,NavMesh.SamplePosition(Vector3.zero,out sample,1,1));
        NavMesh.RemoveNavMeshData(attached);
        o.Write("unloaded",NavMesh.SamplePosition(Vector3.zero,out sample,1,-1));
        var left=NavMesh.AddNavMeshData(surface,new Vector3(-20,0,0),Quaternion.identity);
        var right=NavMesh.AddNavMeshData(surface,new Vector3(20,0,0),Quaternion.identity);
        var surfaceOwner=new GameObject();
        left.owner=surfaceOwner;
        o.Write("pair",left.valid,right.valid,left.owner==surfaceOwner,
            NavMesh.SamplePosition(new Vector3(-20,0,0),out sample,1,-1),
            NavMesh.SamplePosition(new Vector3(20,0,0),out sample,1,-1));
        left.Remove();
        o.Write("single",left.valid,right.valid,NavMesh.SamplePosition(new Vector3(-20,0,0),out sample,1,-1),
            NavMesh.SamplePosition(new Vector3(20,0,0),out sample,1,-1));
        NavMesh.RemoveAllNavMeshData();
        o.Write("empty",NavMesh.SamplePosition(new Vector3(20,0,0),out sample,1,-1));
        Object.Destroy(surfaceOwner);
        Object.Destroy(mesh);
        var collider=new GameObject().AddComponent<BoxCollider>();
        collider.size=new Vector3(32,1,44);
        collider.center=new Vector3(0,-.5f,0);
        var collected=new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds,-1,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),collected);
        o.Write("sources",collected.Count,collected[0].component==collider);
        var floor=NavMeshBuilder.BuildNavMeshData(settings,collected,bounds,Vector3.zero,Quaternion.identity);
        NavMesh.AddNavMeshData(floor);
        var start=new Vector3(-12,0,0);
        var end=new Vector3(12,0,0);
        var filter=new NavMeshQueryFilter { areaMask=NavMesh.AllAreas,agentTypeID=0 };
        var route=new NavMeshPath();
        var copied=new Vector3[8];
        bool found=NavMesh.CalculatePath(start,end,filter,route);
        int count=route.GetCornersNonAlloc(copied);
        route.ClearCorners();
        o.Write("queries",NavMesh.AllAreas,found,count,route.corners.Length,
            NavMesh.SamplePosition(start,out var hit,2,filter),hit.mask,hit.hit,
            NavMesh.Raycast(start,end,out hit,filter),NavMesh.FindClosestEdge(start,out hit,filter),
            NavMesh.SamplePosition(start,out hit,2,0),NavMesh.Raycast(start,new Vector3(24,0,0),out hit,-1));
        var tri=NavMesh.CalculateTriangulation();
        o.Write("triangles",tri.indices.Length>0,tri.areas.Length*3==tri.indices.Length,
            System.Array.TrueForAll(tri.indices,i=>i>=0 && i<tri.vertices.Length),
            System.Array.TrueForAll(tri.areas,i=>i==0));
        var obstacle=new GameObject().AddComponent<NavMeshObstacle>();
        obstacle.shape=NavMeshObstacleShape.Box;
        obstacle.size=new Vector3(2,4,8);
        obstacle.carveOnlyStationary=false;
        obstacle.carving=true;
        for(int i=0;i<5;i++) yield return null;
        Path(o,"carved");
        Object.Destroy(obstacle.gameObject);
        for(int i=0;i<5;i++) yield return null;
        Path(o,"restored");
        var probe=new GameObject().AddComponent<NavMeshAgent>();
        bool warped=probe.Warp(start);
        probe.speed=4;
        probe.acceleration=10;
        probe.isStopped=true;
        bool requested=probe.SetDestination(end);
        for(int f=0;f<15;f++) yield return null;
        o.Write("stopped",warped,requested,probe.isOnNavMesh,probe.hasPath,
            Mathf.Abs(probe.transform.position.x+12)<.01f,probe.CalculatePath(end,route),
            probe.FindClosestEdge(out hit),probe.Raycast(end,out hit));
        probe.isStopped=false;
        probe.updatePosition=false;
        probe.updateRotation=false;
        for(int f=0;f<45;f++) yield return null;
        o.Write("detached",probe.nextPosition.x>-11,probe.transform.position.x<-11.9f,
            probe.velocity.x>0,probe.desiredVelocity.x>0,probe.transform.forward.z>.99f);
        probe.updatePosition=true;
        probe.updateRotation=true;
        for(int f=0;f<60;f++) yield return null;
        o.Write("moving",probe.transform.position.x>-10,probe.transform.forward.x>.9f,
            probe.remainingDistance<23,probe.destination.x>11,probe.pathPending);
        o.Write("route",probe.path.status==NavMeshPathStatus.PathComplete,
            probe.pathStatus==NavMeshPathStatus.PathComplete,probe.steeringTarget.x>11,probe.pathEndPosition.x>11,
            probe.isOnOffMeshLink);
        probe.ResetPath();
        o.Write("reset",probe.hasPath);
        probe.Move(Vector3.forward);
        yield return null;
        bool shifted=probe.transform.position.z>.8f;
        probe.Warp(start);
        probe.stoppingDistance=2;
        probe.CalculatePath(new Vector3(-6,0,0),route);
        bool set=probe.SetPath(route);
        for(int f=0;f<180;f++) yield return null;
        o.Write("brake",shifted,set,Mathf.Abs(probe.transform.position.x+8)<.35f);
        o.Write("stopX",probe.transform.position.x);
        Object.Destroy(probe.gameObject);
        yield return null;
        var agents=new NavMeshAgent[20];
        for(int i=0;i<20;i++){
            var go=new GameObject();
            go.transform.position=new Vector3(-12,0,i*2-19);
            agents[i]=go.AddComponent<NavMeshAgent>();
            agents[i].speed=4;
            agents[i].acceleration=10;
            agents[i].SetDestination(new Vector3(12,0,i*2-19));
        }
        float gap=100;
        for(int frame=1;frame<=600;frame++){
            yield return null;
            bool done=true;
            for(int i=0;i<20;i++){
                var p=agents[i].transform.position;
                if(Vector3.Distance(p,new Vector3(12,0,i*2-19))>.25f) done=false;
                for(int j=0;j<i;j++) gap=Mathf.Min(gap,Vector3.Distance(p,agents[j].transform.position));
            }
            if(done){o.Write("arrival",frame,gap);break;}
        }
    }
}
