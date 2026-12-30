// -executeMethod Build.Player -out <folder>: the player of Probe.cs with the default settings of a new project, but a
// small window.
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Build {
    public static void Player() {
        var args = System.Environment.GetCommandLineArgs();
        var output = args[System.Array.IndexOf(args, "-out") + 1];
        PlayerSettings.productName = "probe";
        PlayerSettings.defaultScreenWidth = 640;
        PlayerSettings.defaultScreenHeight = 360;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), "Assets/Empty.unity");
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Empty.unity" }, output + "/probe.x86_64", BuildTarget.StandaloneLinux64, BuildOptions.None);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 3);
    }
}
