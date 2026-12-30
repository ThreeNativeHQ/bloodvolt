using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.AI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class CrowdSpeed : MonoBehaviour {
#if UNITY_EDITOR
    public static void Build() {
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        new GameObject().AddComponent<CrowdSpeed>();
        EditorSceneManager.SaveScene(scene,"Assets/Crowd.unity");
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Crowd.unity"},"out/Crowd",BuildTarget.StandaloneLinux64,BuildOptions.None);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Navigation player build failed");
    }
#endif
    [DllImport("libc")] static extern int clock_gettime(int clock,out Stamp stamp);
    struct Stamp { public long s,ns; }
    long previous;
    int frame;
    readonly double[] samples=new double[180];
    Transform first;
    void Start(){
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        Time.captureFramerate=60;
        var sources=new List<NavMeshBuildSource>{new NavMeshBuildSource{
            shape=NavMeshBuildSourceShape.Box,size=new Vector3(32,1,44),
            transform=Matrix4x4.Translate(Vector3.down*.5f)
        }};
        var bounds=new Bounds(Vector3.zero,new Vector3(36,10,48));
        var data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,bounds,Vector3.zero,Quaternion.identity);
        NavMesh.AddNavMeshData(data);
        for(int i=0;i<300;i++){
            var go=new GameObject();
            var z=i%20*2-19;
            go.transform.position=new Vector3(i/20*1.1f-12,0,z);
            if(i==0) first=go.transform;
            var agent=go.AddComponent<NavMeshAgent>();
            agent.speed=4;
            agent.acceleration=10;
            if(!agent.SetDestination(new Vector3(12,0,z))) Application.Quit(1);
        }
    }
    void Update(){
        if(clock_gettime(2,out var t)!=0) { Application.Quit(1); return; }
        long now=t.s*1000000000+t.ns;
        if(frame>=60 && frame<240) samples[frame-60]=(now-previous)*1e-6;
        previous=now;
        if(++frame==240){
            System.IO.File.WriteAllLines(System.Environment.GetEnvironmentVariable("UA017_OUT"),
                System.Array.ConvertAll(samples,x=>x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
            Application.Quit(first.position.x>-12?0:1);
        }
    }
}
