// `node test/game.mjs unity` runs the sample game in the Unity Editor with this case. The imported rig gets a
// controller with the clips of the model. The case moves the player to each gem, starts again, throws a ball at an
// enemy and then stands until it is caught.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;

class LoopClips : AssetPostprocessor {
    // Without an avatar the imported model has no Animator.
    void OnPreprocessModel() { ((ModelImporter)assetImporter).avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; }

    void OnPreprocessAnimation() {
        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips) {
            clip.name = clip.name.Substring(clip.name.IndexOf('|') + 1);
            clip.loopTime = true;
        }
        importer.clipAnimations = clips;
    }
}
#endif

public static class Probe {
#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Rig() {
        var controller = new AnimatorController();
        controller.AddLayer("Base");
        var states = controller.layers[0].stateMachine;
        foreach (var clip in Resources.LoadAll<AnimationClip>("models/warden").Where(c => !c.name.StartsWith("__"))) {
            var state = states.AddState(clip.name.Substring(clip.name.IndexOf('|') + 1));
            state.motion = clip;
            if (state.name == "Idle") states.defaultState = state;
        }
        Resources.Load<GameObject>("models/warden").GetComponent<Animator>().runtimeAnimatorController = controller;
    }
#endif

    static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

    public static IEnumerator Run(Oracle o) {
        var log = new List<string>();
        Application.logMessageReceived += (message, stack, type) => {
            if (message.StartsWith("gem ") || message == "win" || message == "lose" || message == "restart" || message == "stun") log.Add(message);
        };
        yield return Frames(60);
        o.Picture("unity-start", Camera.main, 1280, 720);

        // The player jumps from gem to gem: the enemies of this round do not catch it.
        foreach (var enemy in GameManager.instance.enemies) enemy.enabled = false;
        var places = new[] { new Vector3(-11, 0, -11), new Vector3(11, 0, -11), new Vector3(0, 0, 9), new Vector3(-11, 0, 11), new Vector3(11, 0, 11) };
        for (int i = 0; i < places.Length; i++) {
            var body = GameManager.instance.player.GetComponent<CharacterController>();
            body.enabled = false;
            body.transform.position = places[i];
            body.enabled = true;
            yield return Frames(6);
            if (i == 1) o.Picture("unity-play", Camera.main, 1280, 720);
        }
        yield return Frames(20);
        o.Picture("unity-win", Camera.main, 1280, 720);

        GameManager.instance.SendMessage("Restart");
        bool thrown = false;
        for (int frame = 0; frame < 900 && !log.Contains("lose"); frame++) {
            var player = GameManager.instance.player;
            var foe = GameManager.instance.enemies.OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).First();
            var to = foe.transform.position - player.transform.position;
            to.y = 0;
            if (!thrown && frame > 10 && to.magnitude < 5) {
                player.transform.rotation = Quaternion.LookRotation(to);
                player.Throw();
                thrown = true;
            }
            yield return null;
        }
        yield return Frames(20);
        o.Picture("unity-lose", Camera.main, 1280, 720);
        o.Write("game", log);
    }
}
