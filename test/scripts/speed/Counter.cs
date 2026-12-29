using UnityEngine;
using System.Diagnostics;
using System;
public class Counter : MonoBehaviour {
    public int value;
    void Update(){ value++; }
}
[DefaultExecutionOrder(-1000)]
public class Before : MonoBehaviour {
    public static long begin;
    void Update(){ begin=Stopwatch.GetTimestamp(); }
}
[DefaultExecutionOrder(1000)]
public class After : MonoBehaviour {
    static Counter[] counters=new Counter[10000];
    long[] times=new long[10000];
    int frame=-200;
    [RuntimeInitializeOnLoadMethod]
    static void Setup(){
        Application.targetFrameRate=-1;
        QualitySettings.vSyncCount=0;
        var root=new GameObject();
        root.AddComponent<Before>();
        for(int i=0;i<counters.Length;i++) counters[i]=new GameObject().AddComponent<Counter>();
        root.AddComponent<After>();
    }
    System.Collections.IEnumerator Start(){
        int start=Time.frameCount;
        yield return new WaitForEndOfFrame();
        UnityEngine.Debug.Log($"SCRIPT_END {Time.frameCount-start} {UnityEngine.Debug.isDebugBuild}");
        yield return new YieldInstruction();
        UnityEngine.Debug.Log($"SCRIPT_YIELD {Time.frameCount-start}");
    }
    void Update(){
        long duration=Stopwatch.GetTimestamp()-Before.begin;
        if(frame>=0)times[frame]=duration;
        if(++frame!=times.Length)return;
        Array.Sort(times);
        long sum=0;
        foreach(var c in counters)sum+=c.value;
        UnityEngine.Debug.Log($"SCRIPT_RESULT {sum} {times[5000]*1e6/Stopwatch.Frequency} {times[9500]*1e6/Stopwatch.Frequency}");
        Application.Quit();
    }
}
#if UNITY_EDITOR
public static class SpeedBuild {
    public static void Build(){
        var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"Assets/Bench.unity");
        UnityEditor.PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Server,UnityEditor.ScriptingImplementation.IL2CPP);
        var r=UnityEditor.BuildPipeline.BuildPlayer(new UnityEditor.BuildPlayerOptions{
            scenes=new[]{"Assets/Bench.unity"},locationPathName="Build/bench",target=UnityEditor.BuildTarget.StandaloneLinux64,
            subtarget=(int)UnityEditor.StandaloneBuildSubtarget.Server
        });
        UnityEditor.EditorApplication.Exit(r.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded?0:1);
    }
}
#endif
