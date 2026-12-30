using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
public static class Options {
    static Vector3 P(float x,float y=0,float z=0)=>new Vector3(x,y,z);
    static NavMeshBuildSource Box(float x,float w,float z=0,float d=16)=>new NavMeshBuildSource {
        shape=NavMeshBuildSourceShape.Box,size=P(w,1,d),transform=Matrix4x4.Translate(P(x,-.5f,z))
    };
    static bool Sample(float x,float z=0)=>NavMesh.SamplePosition(P(x,0,z),out _,.4f,-1);
    public static IEnumerator Run(Oracle o){
        var bounds=new Bounds(Vector3.zero,P(48,16,24));
        for(int i=0;i<2;i++){
            var b=NavMesh.GetSettingsByIndex(0);
            b.overrideTileSize=true;b.tileSize=32;b.overrideVoxelSize=true;b.voxelSize=.25f;
            b.preserveTilesOutsideBounds=i==1;
            var data=NavMeshBuilder.BuildNavMeshData(b,new List<NavMeshBuildSource>{Box(-14,8),Box(14,8)},bounds,Vector3.zero,Quaternion.identity);
            NavMesh.AddNavMeshData(data);
            var update=new Bounds(P(14),P(12,10,20));
            NavMeshBuilder.UpdateNavMeshData(data,b,new List<NavMeshBuildSource>{Box(14,6)},update);
            o.Write("preserve"+i,Sample(-14),Sample(14));
            NavMesh.RemoveAllNavMeshData();
            b=NavMesh.GetSettingsByIndex(0);
            b.minRegionArea=i==0?0:50;
            data=NavMeshBuilder.BuildNavMeshData(b,new List<NavMeshBuildSource>{Box(8,5,6,5)},bounds,Vector3.zero,Quaternion.identity);
            NavMesh.AddNavMeshData(data);
            o.Write("region"+i,Sample(8,6));
            NavMesh.RemoveAllNavMeshData();
            b=NavMesh.GetSettingsByIndex(0);
            b.buildHeightMesh=i==1;
            var ramp=Box(0,14);
            ramp.transform=Matrix4x4.TRS(P(0,-.5f),Quaternion.Euler(0,0,15),Vector3.one);
            data=NavMeshBuilder.BuildNavMeshData(b,new List<NavMeshBuildSource>{ramp},bounds,Vector3.zero,Quaternion.identity);
            NavMesh.AddNavMeshData(data);
            NavMesh.SamplePosition(P(2),out var hit,2,-1);
            o.Write("height"+i,hit.position.y);
            NavMesh.RemoveAllNavMeshData();
            b=NavMesh.GetSettingsByIndex(0);
            var left=Box(-6,10);var right=Box(6,10);
            left.generateLinks=right.generateLinks=true;
            b.maxJumpAcrossDistance=5;
            if(i==1){
                left=Box(-6,12);right=Box(6,12);
                left.transform=Matrix4x4.Translate(P(-6,2.5f));
                left.generateLinks=true;
                b.maxJumpAcrossDistance=0;b.ledgeDropHeight=4;
            }
            data=NavMeshBuilder.BuildNavMeshData(b,new List<NavMeshBuildSource>{left,right},bounds,Vector3.zero,Quaternion.identity);
            NavMesh.AddNavMeshData(data);
            var g=new GameObject();
            g.transform.position=P(-7,i*3);
            var a=g.AddComponent<NavMeshAgent>();
            a.autoTraverseOffMeshLink=false;
            a.destination=P(7);
            for(int j=0;j<240 && !a.isOnOffMeshLink;j++)yield return null;
            o.Write("type"+i,a.isOnOffMeshLink,a.currentOffMeshLinkData.linkType.ToString());
            Object.DestroyImmediate(g);
            NavMesh.RemoveAllNavMeshData();
            data=NavMeshBuilder.BuildNavMeshData(b,new List<NavMeshBuildSource>{Box(0,32)},bounds,Vector3.zero,Quaternion.identity);
            NavMesh.AddNavMeshData(data);
            g=new GameObject();
            a=g.AddComponent<NavMeshAgent>();
            a.updateUpAxis=i==1;
            a.updateRotation=false;
            g.transform.rotation=Quaternion.Euler(0,0,45);
            a.destination=P(5);
            for(int j=0;j<40;j++)yield return null;
            o.Write("up"+i,g.transform.up.y);
            Object.DestroyImmediate(g);
            NavMesh.RemoveAllNavMeshData();
        }
        var profile=NavMesh.CreateSettings();
        profile.agentRadius=.5f;profile.agentHeight=2;profile.agentClimb=.75f;profile.agentSlope=45;
        var split=NavMeshBuilder.BuildNavMeshData(profile,new List<NavMeshBuildSource>{Box(-9,14),Box(9,14)},bounds,Vector3.zero,Quaternion.identity);
        NavMesh.AddNavMeshData(split);
        var filter=new NavMeshQueryFilter { agentTypeID=profile.agentTypeID,areaMask=-1 };
        var path=new NavMeshPath();
        NavMesh.CalculatePath(P(-7),P(7),filter,path);
        bool before=path.status==NavMeshPathStatus.PathComplete;
        var link=NavMesh.AddLink(new NavMeshLinkData{agentTypeID=profile.agentTypeID,startPosition=P(-3),endPosition=P(3),area=2,costModifier=-1});
        NavMesh.CalculatePath(P(-7),P(7),filter,path);
        o.Write("typed",before,path.status==NavMeshPathStatus.PathComplete);
        NavMesh.RemoveLink(link);
        NavMesh.RemoveAllNavMeshData();
        NavMesh.RemoveSettings(profile.agentTypeID);
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var sources=new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(cube.transform,-1,NavMeshCollectGeometry.RenderMeshes,0,new List<NavMeshBuildMarkup>(),sources);
        o.Write("render",sources.Count,sources[0].shape.ToString());
        Object.DestroyImmediate(cube);
        var invalid=new NavMeshPath();
        NavMesh.CalculatePath(P(0),P(2),-1,invalid);
        o.Write("invalid",invalid.status.ToString());
    }
}
