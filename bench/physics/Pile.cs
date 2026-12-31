using UnityEngine;
using System.Diagnostics;
using System.Globalization;

public class Pile : MonoBehaviour {
#if UNITY_EDITOR
    public static void Build() {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        new GameObject().AddComponent<Pile>();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, "Assets/Pile.unity");
        UnityEditor.PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Server, UnityEditor.ScriptingImplementation.IL2CPP);
        var linker = System.Environment.GetEnvironmentVariable("SPEED_LINKER");
        if (linker != null) UnityEditor.PlayerSettings.SetAdditionalIl2CppArgs("--linker-flags=-fuse-ld=" + linker);
        var report = UnityEditor.BuildPipeline.BuildPlayer(new UnityEditor.BuildPlayerOptions {
            scenes = new[] {"Assets/Pile.unity"}, locationPathName = "out/Pile",
            target = UnityEditor.BuildTarget.StandaloneLinux64,
            subtarget = (int)UnityEditor.StandaloneBuildSubtarget.Server
        });
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Player build failed");
    }
#endif
    void Start() {
        Physics.simulationMode = SimulationMode.Script;
        var floor = new GameObject().AddComponent<BoxCollider>();
        floor.size = new Vector3(200,1,200);
        floor.center = Vector3.down * .5f;
        var bodies = new Rigidbody[5000];
        for (int i=0;i<bodies.Length;i++) {
            int x=i%10, y=i%1000/100, z=i/10%10;
            var g = new GameObject();
            g.transform.position = new Vector3((x-4.5f)*1.2f+(y%3)*.3f+30*(i/1000),1+y*1.4f,(z-4.5f)*1.2f+(y%2)*.3f);
            g.AddComponent<BoxCollider>();
            bodies[i] = g.AddComponent<Rigidbody>();
        }
        Physics.SyncTransforms();
        var ms = new double[500];
        for (int i=0;i<ms.Length;i++) {
            long start = Stopwatch.GetTimestamp();
            Physics.Simulate(.02f);
            ms[i] = (Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
        }
        float top=0;
        foreach (var b in bodies) top=Mathf.Max(top,b.position.y);
        System.Array.Sort(ms);
        UnityEngine.Debug.Log(string.Format(CultureInfo.InvariantCulture,"PILE {0} {1} {2}",ms[250],ms[475],top));
        Application.Quit();
    }
}
