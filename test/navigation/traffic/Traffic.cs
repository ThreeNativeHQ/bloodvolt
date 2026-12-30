using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class Traffic {
    static Vector3 P(int i,int end){
        int group=i/4;
        var center=group==4?Vector3.zero:new Vector3(group%2==0?-8:8,0,group<2?-11:11);
        float sign=i%2==0?1:-1;
        return center+sign*(i%4<2?new Vector3(end*5,0,.25f):new Vector3(-.25f,0,end*5));
    }
    public static IEnumerator Run(Oracle o){
        var floor=new NavMeshBuildSource {shape=NavMeshBuildSourceShape.Box,size=new Vector3(32,1,44),transform=Matrix4x4.Translate(new Vector3(0,-.5f,0))};
        var data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),new List<NavMeshBuildSource>{floor},new Bounds(Vector3.zero,new Vector3(36,10,48)),Vector3.zero,Quaternion.identity);
        NavMesh.AddNavMeshData(data);
        for(int mode=0;mode<2;mode++){
            var agents=new NavMeshAgent[20];
            for(int i=0;i<20;i++){
                var g=new GameObject();
                g.transform.position=P(i,-1);
                var a=g.AddComponent<NavMeshAgent>();
                a.speed=4;a.acceleration=10;
                if(mode==0)a.obstacleAvoidanceType=ObstacleAvoidanceType.NoObstacleAvoidance;
                a.destination=P(i,1);
                agents[i]=a;
            }
            float gap=100;
            int frame=0;
            for(;frame<600;){
                yield return null;
                frame++;
                bool arrived=true;
                for(int i=0;i<20;i++){
                    var p=agents[i].transform.position;
                    p.y=0;
                    if(Vector3.Distance(p,P(i,1))>.25f)arrived=false;
                    for(int j=0;j<i;j++){
                        var q=agents[j].transform.position;
                        q.y=0;
                        gap=Mathf.Min(gap,Vector3.Distance(p,q));
                    }
                }
                if(arrived)break;
            }
            o.Write("traffic"+mode,frame,gap);
            foreach(var a in agents)Object.DestroyImmediate(a.gameObject);
        }
    }
}
