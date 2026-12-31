// PRD-030: the smoke scene of the CI picture check, drawn by Unity at 1280 x 720.
// test/smoke/app/main.blood is the Blood twin: the same features, the same numbers, in the same order.
// One number at the start of the scene removes features: 0 draws them all, bit k removes feature k.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
#endif

// The warden of the sample game comes in as FBX: its clips get the names of the Blood model and an avatar.
class SmokeClips : AssetPostprocessor {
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

public static class Smoke {
    // The features of the scene: one bit each.
    const int Floor = 0, MetalBall = 1, GlassBox = 2, Board = 3, Line = 4, Sun = 5, PointLamp = 6, SpotLamp = 7, Sky = 8, Warden = 9, Boxes = 10, Particles = 11;
    const int Features = 12;
    const int Width = 1280, Height = 720;

    static bool on(int mask, int feature) { return (mask & (1 << feature)) == 0; }
    static readonly List<GameObject> made = new List<GameObject>();
    static GameObject Make(string name) { var g = new GameObject(name); made.Add(g); return g; }

#if UNITY_EDITOR
    // A controller with the clips of the warden, as the sample game plays them.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Rig() {
        var controller = new AnimatorController();
        controller.AddLayer("Base");
        var states = controller.layers[0].stateMachine;
        foreach (var clip in Resources.LoadAll<AnimationClip>("models/warden")) {
            var state = states.AddState(clip.name);
            state.motion = clip;
            if (state.name == "Idle") states.defaultState = state;
        }
        Resources.Load<GameObject>("models/warden").GetComponent<Animator>().runtimeAnimatorController = controller;
    }
#endif

    // The pixels of the camera, as the picture o.Picture writes.
    static Color32[] Pixels(Camera camera) {
        var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var before = camera.targetTexture;
        camera.targetTexture = target;
        camera.Render();
        camera.targetTexture = before;
        var active = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        image.Apply();
        RenderTexture.active = active;
        var pixels = image.GetPixels32();
        target.Release();
        Object.Destroy(image);
        return pixels;
    }

    public static IEnumerator Run(Oracle o) {
        var masks = new List<int> { 0 };
        if (System.Environment.GetEnvironmentVariable("SMOKE_WITHOUT") == "1")
            for (int f = 0; f < Features; f++) masks.Add(1 << f);
        Color32[] whole = null;
        var fractions = new List<KeyValuePair<int, double>>();
        foreach (int mask in masks) {
            var camera = Build(mask);
            yield return null;
            o.Picture(mask == 0 ? "smoke" : "without" + mask, camera, Width, Height);
            var pixels = Pixels(camera);
            if (mask == 0) whole = pixels;
            else {
                int same = 0;
                for (int i = 0; i < pixels.Length; i++)
                    if (System.Math.Abs(pixels[i].r - whole[i].r) <= 8 && System.Math.Abs(pixels[i].g - whole[i].g) <= 8 && System.Math.Abs(pixels[i].b - whole[i].b) <= 8) same++;
                fractions.Add(new KeyValuePair<int, double>(mask, (double)same / pixels.Length));
            }
            foreach (var g in made) Object.Destroy(g);
            made.Clear();
            yield return null;
        }
        // The fraction of the pixels of each picture without a feature that still match the whole scene.
        foreach (var f in fractions) o.Write("without" + f.Key, f.Value);
    }

    // 8 by 8 tiles of a 512 pixel texture: 64 tiles of 64 pixels, 25 units each on the 200 unit floor.
    static Texture2D Tiles() {
        var t = new Texture2D(512, 512, TextureFormat.RGBA32, true);
        var c = new Color32[512 * 512];
        for (int y = 0; y < 512; y++)
            for (int x = 0; x < 512; x++)
                c[y * 512 + x] = ((x / 64) + (y / 64)) % 2 == 0 ? new Color32(150, 156, 164, 255) : new Color32(86, 94, 108, 255);
        t.SetPixels32(c);
        t.Apply();
        t.filterMode = FilterMode.Trilinear;
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }

    // A yellow disc of 52 pixels in the 64 pixel square of a sprite.
    static Texture2D Disc() {
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var c = new Color32[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++) {
                float dx = x - 31.5f, dy = y - 31.5f;
                c[y * 64 + x] = Mathf.Sqrt(dx * dx + dy * dy) <= 26 ? new Color32(242, 198, 60, 255) : new Color32(0, 0, 0, 0);
            }
        t.SetPixels32(c);
        t.Apply();
        return t;
    }

    static Material Paint(float r, float g, float b, float gloss = 0.15f, float metal = 0) {
        var m = new Material(Shader.Find("Standard"));
        m.color = new Color(r, g, b, 1);
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Metallic", metal);
        return m;
    }

    static Camera Build(int mask) {
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 20;
        QualitySettings.shadowCascades = 0;
        QualitySettings.pixelLightCount = 4;
        var ambient = new SphericalHarmonicsL2();
        ambient.AddAmbientLight(new Color(0.3f, 0.32f, 0.38f));
        RenderSettings.ambientMode = AmbientMode.Custom;
        RenderSettings.ambientProbe = ambient;
        RenderSettings.fog = false;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        // The reflection comes from the sky: without the sky there is none. Unity keeps the old probe when the
        // skybox is set to null, the engine drops the reflection, so the scene turns the reflection off.
        RenderSettings.reflectionIntensity = on(mask, Sky) ? 1 : 0;
        RenderSettings.skybox = null;
        if (on(mask, Sky)) {
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunDisk", 0);
            RenderSettings.skybox = sky;
        }
        DynamicGI.UpdateEnvironment();
        Physics.simulationMode = SimulationMode.Script;

        var camera = Make("Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0, 2.3f, -8);
        camera.transform.rotation = Quaternion.Euler(11, 0, 0);
        camera.fieldOfView = 45;
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 60;
        camera.allowHDR = false;
        camera.allowMSAA = false;
        camera.clearFlags = on(mask, Sky) ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.04f, 0.05f, 0.09f);

        if (on(mask, Floor)) {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            made.Add(q);
            q.name = "Floor";
            q.transform.position = new Vector3(0, 0, 48);
            q.transform.rotation = Quaternion.Euler(90, 0, 0);
            q.transform.localScale = new Vector3(200, 200, 1);
            var m = Paint(1, 1, 1);
            m.mainTexture = Tiles();
            q.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        if (on(mask, MetalBall)) {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            made.Add(ball);
            ball.name = "MetalBall";
            ball.transform.position = new Vector3(2.35f, 0.85f, 0.8f);
            ball.transform.localScale = Vector3.one * 1.7f;
            ball.GetComponent<MeshRenderer>().sharedMaterial = Paint(0.95f, 0.93f, 0.88f, 0.3f, 0.75f);
        }

        if (on(mask, GlassBox)) {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            made.Add(box);
            box.name = "GlassBox";
            box.transform.position = new Vector3(-2.55f, 0.85f, 1.7f);
            box.transform.rotation = Quaternion.Euler(0, 24, 0);
            box.transform.localScale = Vector3.one * 1.7f;
            var m = Paint(0.35f, 0.72f, 0.95f, 0.5f, 0.25f);
            m.color = new Color(0.35f, 0.72f, 0.95f, 0.375f);
            m.SetFloat("_Mode", 2);
            m.SetInt("_SrcBlend", 5);
            m.SetInt("_DstBlend", 10);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
            var r = box.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        if (on(mask, Board)) {
            var g = Make("Board");
            g.transform.position = new Vector3(-4.0f, 2.5f, 1.2f);
            g.transform.localScale = Vector3.one * 1.3f;
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = Sprite.Create(Disc(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 32);
        }

        if (on(mask, Line)) {
            var g = Make("Line");
            var l = g.AddComponent<LineRenderer>();
            l.useWorldSpace = true;
            l.positionCount = 2;
            l.SetPositions(new[] { new Vector3(-3.4f, 0.15f, -2.5f), new Vector3(-3.4f, 3.15f, 0.5f) });
            l.startWidth = 0.4f;
            l.endWidth = 0.4f;
            var m = new Material(Shader.Find("Unlit/Color"));
            m.color = new Color(0.95f, 0.32f, 0.26f, 1);
            l.sharedMaterial = m;
        }

        if (on(mask, Sun)) {
            var g = Make("Sun");
            var l = g.AddComponent<Light>();
            l.type = LightType.Directional;
            g.transform.rotation = Quaternion.Euler(48, -35, 0);
            l.color = Color.white;
            l.intensity = 1.25f;
            l.shadows = LightShadows.Hard;
        }

        if (on(mask, PointLamp)) {
            var g = Make("PointLamp");
            g.transform.position = new Vector3(2.2f, 1.3f, -1.6f);
            var l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.55f, 0.2f, 1);
            l.intensity = 2.2f;
            l.range = 6;
            l.shadows = LightShadows.None;
        }

        if (on(mask, SpotLamp)) {
            var g = Make("SpotLamp");
            g.transform.position = new Vector3(-1.0f, 4.5f, -3.0f);
            g.transform.rotation = Quaternion.Euler(65, -14, 0);
            var l = g.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = new Color(0.3f, 0.75f, 1.0f, 1);
            l.intensity = 3.0f;
            l.range = 9;
            l.spotAngle = 42;
            l.shadows = LightShadows.None;
        }

        if (on(mask, Warden)) {
            var warden = Object.Instantiate(Resources.Load<GameObject>("models/warden"));
            made.Add(warden);
            warden.name = "Warden";
            warden.transform.position = new Vector3(0.3f, 0, 0.3f);
            warden.transform.rotation = Quaternion.Euler(0, 165, 0);
            warden.transform.localScale = Vector3.one * 1.5f;
            var cloth = Paint(0.85f, 0.7f, 0.5f, 0.2f, 0);
            foreach (var skin in warden.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.sharedMaterial = cloth;
            var anim = warden.GetComponent<Animator>();
            // Unity applies the fixed time at its next update; the engine applies it in the call.
            anim.PlayInFixedTime("Run", 0, 0.45f);
            anim.Update(0);
            anim.speed = 0;
        }

        if (on(mask, Boxes)) {
            var wood = Paint(0.78f, 0.45f, 0.24f, 0.2f, 0);
            Box(new Vector3(4.4f, 0.75f, -0.8f), 1.1f, wood);
            Box(new Vector3(4.35f, 1.65f, -0.8f), 0.65f, wood);
            Box(new Vector3(3.2f, 0.65f, -1.0f), 0.9f, wood);
            for (int i = 0; i < 90; i++) Physics.Simulate(1f / 60f);
        }

        if (on(mask, Particles)) {
            var g = Make("Particles");
            var p = g.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 10;
            main.startSpeed = 0;
            main.startSize = 0.55f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = p.emission; emission.enabled = false;
            var shape = p.shape; shape.enabled = false;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            var m = new Material(Shader.Find("Unlit/Color"));
            m.color = new Color(1.0f, 0.85f, 0.2f, 1);
            r.sharedMaterial = m;
            var a = new ParticleSystem.Particle[8];
            Vector3[] at = {
                new Vector3(-1.5f, 2.9f, 0.4f), new Vector3(-0.9f, 3.4f, 1.0f), new Vector3(-0.2f, 2.8f, 0.2f), new Vector3(0.5f, 3.3f, 0.9f),
                new Vector3(1.2f, 2.8f, 0.1f), new Vector3(1.8f, 3.2f, 0.7f), new Vector3(-1.2f, 2.2f, 1.4f), new Vector3(1.0f, 2.4f, 1.5f) };
            for (int k = 0; k < 8; k++) {
                a[k] = new ParticleSystem.Particle {
                    position = at[k], velocity = Vector3.zero, startColor = new Color32(255, 255, 255, 255),
                    startSize = 0.55f, startLifetime = 10, remainingLifetime = 10 };
            }
            p.SetParticles(a, 8);
        }

        return camera;
    }

    static void Box(Vector3 at, float side, Material paint) {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        made.Add(b);
        b.name = "Box";
        b.transform.position = at;
        b.transform.localScale = Vector3.one * side;
        b.GetComponent<MeshRenderer>().sharedMaterial = paint;
        b.AddComponent<Rigidbody>();
    }
}
