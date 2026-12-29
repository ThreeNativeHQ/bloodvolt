using UnityEngine;
using System.Runtime.InteropServices;
using System.IO;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class Moving : MonoBehaviour {
#if UNITY_EDITOR
    public static void Build() {
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Vulkan});
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.allowHDR=false;
        c.allowMSAA=false;
        var runner=c.gameObject.AddComponent<Moving>();
        runner.mat=new Material(Shader.Find("Unlit/Color")) {enableInstancing=true};
        AssetDatabase.CreateAsset(runner.mat,"Assets/Cubes.mat");
        EditorSceneManager.SaveScene(scene,"Assets/Test.unity");
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Test.unity"},"out/cubes",BuildTarget.StandaloneLinux64,BuildOptions.None);
        if(report.summary.totalErrors!=0) throw new System.Exception("Build failed");
    }
#endif
    public Material mat;
    Transform[] items=new Transform[10000];
    [DllImport("libc")] static extern int clock_gettime(int clock,out Stamp stamp);
    struct Stamp {public long s,ns;}
    long before;
    int frame;
    double[] samples=new double[300];
    void Start(){
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        for(int i=0;i<items.Length;i++){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            items[i]=go.transform;
        }
    }
    void Update(){
        if(clock_gettime(3,out var t)!=0) throw new System.Exception();
        long now=t.s*1000000000+t.ns;
        if(frame>=120) samples[frame-120]=(now-before)*1e-6;
        before=now;
        if(frame==419){
            File.WriteAllLines(System.Environment.GetEnvironmentVariable("UA006_OUT"),System.Array.ConvertAll(samples,x=>x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
            Application.Quit();
        }
        for(int i=0;i<items.Length;i++)
            items[i].position=new Vector3(i%100-49.5f+(frame%2)*.125f,i/100-49.5f,100);
        frame++;
    }
}
