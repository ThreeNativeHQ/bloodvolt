using System;
using System.IO;
using System.Diagnostics;
using UnityEngine;

public static class ParticleSpeed {
#if UNITY_EDITOR
    public static void Build() {
        const string scene = "Assets/Empty.unity";
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene),scene);
        var report = UnityEditor.BuildPipeline.BuildPlayer(new[]{scene},"player/Particles.x86_64",
            UnityEditor.BuildTarget.StandaloneLinux64,UnityEditor.BuildOptions.None);
        UnityEditor.EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
#endif
    [RuntimeInitializeOnLoadMethod]
    static void Measure() {
        var p=new GameObject().AddComponent<ParticleSystem>();
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=p.main;
        m.maxParticles=100000;
        m.startLifetime=10;
        m.startSpeed=2;
        m.startSize=2;
        m.startColor=Color.yellow;
        var shape=p.shape;
        shape.enabled=false;
        var em=p.emission;
        em.enabled=false;
        var velocity=p.velocityOverLifetime;
        velocity.enabled=true;
        velocity.x=1;
        var size=p.sizeOverLifetime;
        size.enabled=true;
        size.size=.5f;
        var color=p.colorOverLifetime;
        color.enabled=true;
        color.color=Color.red;
        var spin=p.rotationOverLifetime;
        spin.enabled=true;
        spin.z=1;
        var force=p.forceOverLifetime;
        force.enabled=true;
        force.y=2;
        p.Emit(100000);
        var times=new double[120];
        for(int i=-30;i<times.Length;i++) {
            long start=Stopwatch.GetTimestamp();
            p.Simulate(1f/60,false,false,false);
            if(p.particleCount!=100000) { Application.Quit(2); return; }
            if(i>=0) times[i]=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
        }
        File.WriteAllLines("unity-ms",Array.ConvertAll(times,t=>t.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Application.Quit();
    }
}
