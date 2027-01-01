// Builds the release players: -executeMethod Build.Player -out <folder> [-speedServer|-speedGame]
// The settings are the ones a Unity developer would ship with on Linux.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class Build {
    public static void Player() {
        var server = System.Environment.GetCommandLineArgs().Contains("-speedServer");
        Assets();
        if (System.Environment.GetCommandLineArgs().Contains("-speedGame")) Game();
        var target = NamedBuildTarget.Standalone;
        // IL2CPP when its player is installed. The server player can have it when the desktop player does not.
        var variations = EditorApplication.applicationContentsPath + "/PlaybackEngines/LinuxStandaloneSupport/Variations/";
        var il2cpp = Directory.Exists(variations + (server ? "linux64_server_nondevelopment_il2cpp" : "linux64_player_nondevelopment_il2cpp"));
        if (server) target = NamedBuildTarget.Server;
        PlayerSettings.SetScriptingBackend(target, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
        PlayerSettings.SetIl2CppCompilerConfiguration(target, Il2CppCompilerConfiguration.Master);
        var linker = System.Environment.GetEnvironmentVariable("SPEED_LINKER");
        PlayerSettings.SetAdditionalIl2CppArgs(linker == null ? "" : "--linker-flags=-fuse-ld=" + linker);
        PlayerSettings.companyName = "local";
        PlayerSettings.productName = "Speed gate";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.gpuSkinning = true;
        PlayerSettings.MTRendering = true;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;
        Quality();
        var scene = "Assets/Empty.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), scene);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { scene },
            locationPathName = Bench.Arg("-out") + "/Speed.x86_64",
            target = BuildTarget.StandaloneLinux64,
            subtarget = (int)(server ? StandaloneBuildSubtarget.Server : StandaloneBuildSubtarget.Player),
        });
        Debug.Log($"Build {report.summary.result}, {(il2cpp ? "IL2CPP" : "Mono")}, server {server}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 3);
    }

    // One sun, four shadow cascades of 2048 to 160 m, 4x MSAA, forward rendering.
    static void Quality() {
        for (var i = 0; i < QualitySettings.names.Length; i++) {
            QualitySettings.SetQualityLevel(i);
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowCascade4Split = new Vector3(16f / 160, 48f / 160, 96f / 160);
            QualitySettings.shadowDistance = 160;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.pixelLightCount = 4;
        }
    }

    // The rig of the sample game, where the game loads it: Resources/models/warden, with a state for each clip.
    static void Game() {
        const string model = "Assets/Game/warden.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips) {
            clip.name = clip.name.Substring(clip.name.IndexOf('|') + 1);
            clip.loopTime = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        Directory.CreateDirectory("Assets/Game/Resources/models");
        var controller = AnimatorController.CreateAnimatorControllerAtPath("Assets/Game/warden.controller");
        var states = controller.layers[0].stateMachine;
        foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__"))) {
            var state = states.AddState(clip.name);
            state.motion = clip;
            if (state.name == "Idle") states.defaultState = state;
        }
        var body = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        body.GetComponent<Animator>().runtimeAnimatorController = controller;
        PrefabUtility.SaveAsPrefabAsset(body, "Assets/Game/Resources/models/warden.prefab");
        Object.DestroyImmediate(body);
        AssetDatabase.SaveAssets();
    }

    // The materials and the walking character. They are in Resources, so their shader variants are in the build.
    static void Assets() {
        Directory.CreateDirectory("Assets/Resources");
        Material Make(string name, string shader) {
            var material = new Material(Shader.Find(shader)) { enableInstancing = true };
            AssetDatabase.CreateAsset(material, "Assets/Resources/" + name + ".mat");
            return material;
        }
        Make("cube", "Standard");
        Make("particle", "Particles/Standard Unlit");
        // The panel of the interface with the default theme, as the Editor creates it.
        File.WriteAllText("Assets/Resources/theme.tss", "@import url(\"unity-theme://default\");\n");
        AssetDatabase.ImportAsset("Assets/Resources/theme.tss");
        var panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Resources/theme.tss");
        AssetDatabase.CreateAsset(panel, "Assets/Resources/panel.asset");
        // The character as a developer would import it: a generic avatar, a looping clip and no Transform for each bone.
        const string model = "Assets/Resources/mannequin.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.optimizeGameObjects = true;
        var clips = importer.defaultClipAnimations;
        clips[0].name = "Walk_Loop";
        clips[0].loopTime = true;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().First(c => c.name == "Walk_Loop");
        var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip("Assets/Resources/walk.controller", clip);
        var body = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        body.GetComponent<Animator>().runtimeAnimatorController = controller;
        PrefabUtility.SaveAsPrefabAsset(body, "Assets/Resources/walker.prefab");
        Object.DestroyImmediate(body);
        AssetDatabase.SaveAssets();
    }
}
