// The micro cases. Another engine that compares with a row builds the same scene and does the same work.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public class Counter : MonoBehaviour {
    public static int calls;
    void Update() { calls++; }
}

public static class Cases {
    public static Camera Cam(Vector3 at, Vector3 look) {
        var camera = new GameObject("Camera").AddComponent<Camera>();
        camera.transform.position = at;
        camera.transform.LookAt(look);
        camera.fieldOfView = 60;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 600;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(0x8f, 0xb4, 0xd9, 255);
        return camera;
    }

    public static Light Sun(LightShadows shadows) {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);
        sun.shadows = shadows;
        return sun;
    }

    static Material Mat(string name) => Resources.Load<Material>(name);

    public static Case Build(string name) {
        switch (name) {
            case "empty": Cam(new Vector3(0, 10, -30), Vector3.zero); return new Case();
            case "transforms1": return Transforms(1);
            case "transforms8": return Transforms(8);
            case "updates": return Updates();
            case "cubes": return Cubes();
            case "boxes": return Boxes();
            case "characters": return Characters();
            case "particles": return Particles();
            case "agents": return Agents();
            case "ui": return Interface();
        }
        throw new ArgumentException("No case " + name);
    }

    // 10,000 transforms in chains of `depth`. Each frame all of them get a new local position, then all world positions are read.
    static Case Transforms(int depth) {
        Cam(new Vector3(0, 10, -30), Vector3.zero);
        var all = new Transform[10000];
        for (var i = 0; i < all.Length; i++) {
            all[i] = new GameObject("t").transform;
            if (i % depth != 0) all[i].SetParent(all[i - 1], false);
        }
        var sum = Vector3.zero;
        return new Case {
            step = frame => {
                var y = (frame % 60) * 0.01f;
                for (var i = 0; i < all.Length; i++) all[i].localPosition = new Vector3(i % depth == 0 ? i % 100 : 0.1f, y, 0.01f * (i % 97));
                for (var i = 0; i < all.Length; i++) sum += all[i].position;
            },
            built = () => "{\"transforms\":" + all.Length + ",\"depth\":" + depth + ",\"sum\":" + (sum.sqrMagnitude > 0 ? 1 : 0) + "}"
        };
    }

    // 200 elements: 100 cards with one label each. The text of the first label changes in each frame.
    static Case Interface() {
        Cam(new Vector3(0, 10, -30), Vector3.zero);
        var document = new GameObject("ui").AddComponent<UIDocument>();
        document.panelSettings = Resources.Load<PanelSettings>("panel");
        var root = document.rootVisualElement;
        root.style.flexDirection = FlexDirection.Row;
        root.style.flexWrap = Wrap.Wrap;
        Label first = null;
        for (var i = 0; i < 100; i++) {
            var card = new VisualElement();
            card.style.width = 112;
            card.style.height = 56;
            card.style.marginLeft = card.style.marginRight = card.style.marginTop = card.style.marginBottom = 4;
            card.style.borderTopLeftRadius = card.style.borderTopRightRadius = card.style.borderBottomLeftRadius = card.style.borderBottomRightRadius = 8;
            card.style.backgroundColor = (Color)new Color32(0x1e, 0x29, 0x3b, 255);
            card.style.alignItems = Align.Center;
            card.style.justifyContent = Justify.Center;
            var label = new Label("Item " + i);
            label.style.fontSize = 20;
            label.style.color = Color.white;
            card.Add(label);
            root.Add(card);
            first ??= label;
        }
        return new Case {
            step = frame => first.text = "Score " + frame,
            built = () => "{\"elements\":" + root.Query<VisualElement>().Where(e => e != root).ToList().Count + ",\"wide\":" + (first.resolvedStyle.width > 10 ? 1 : 0) + "}"
        };
    }

    // 10,000 scripts, each on its own object, each with an Update that adds one to a counter.
    static Case Updates() {
        Cam(new Vector3(0, 10, -30), Vector3.zero);
        for (var i = 0; i < 10000; i++) new GameObject("s").AddComponent<Counter>();
        return new Case { built = () => "{\"scripts\":10000,\"called\":" + (Counter.calls >= 10000 ? 1 : 0) + "}" };
    }

    // 10,000 cubes with one instanced material, all moving. One sun without shadows.
    static Case Cubes() {
        Cam(new Vector3(0, 60, -110), Vector3.zero);
        Sun(LightShadows.None);
        var material = Mat("cube");
        var mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var all = new Transform[10000];
        for (var i = 0; i < all.Length; i++) {
            var cube = new GameObject("c");
            cube.AddComponent<MeshFilter>().sharedMesh = mesh;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            all[i] = cube.transform;
        }
        Action<float> move = time => {
            for (var i = 0; i < all.Length; i++) {
                int x = i % 100, z = i / 100;
                all[i].localPosition = new Vector3(x * 1.5f - 74, Mathf.Sin(time + (x + z) * 0.2f) * 2, z * 1.5f - 74);
            }
        };
        move(0);
        return new Case { step = frame => move(frame / 60f), freeze = move, built = () => "{\"cubes\":" + all.Length + "}" };
    }

    // 1,000 boxes of 1 m and 1 kg fall on a plane. 500 fixed steps of 0.02 s, each one timed.
    static Case Boxes() {
        Cam(new Vector3(0, 25, -40), new Vector3(0, 5, 0));
        Sun(LightShadows.None);
        Physics.simulationMode = SimulationMode.Script;
        var floor = new GameObject("floor").AddComponent<BoxCollider>();
        floor.size = new Vector3(200, 1, 200);
        floor.center = new Vector3(0, -0.5f, 0);
        var bodies = new List<Rigidbody>();
        var mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        for (var i = 0; i < 1000; i++) {
            int x = i % 10, y = i / 100, z = i / 10 % 10;
            var box = new GameObject("box");
            // Each layer is shifted, so the stacks fall over.
            box.transform.position = new Vector3((x - 4.5f) * 1.2f + (y % 3) * 0.3f, 1 + y * 1.4f, (z - 4.5f) * 1.2f + (y % 2) * 0.3f);
            box.AddComponent<MeshFilter>().sharedMesh = mesh;
            box.AddComponent<MeshRenderer>().sharedMaterial = Mat("cube");
            box.AddComponent<BoxCollider>();
            var body = box.AddComponent<Rigidbody>();
            body.sleepThreshold = 0;
            bodies.Add(body);
        }
        return new Case {
            frames = 500,
            step = frame => Physics.Simulate(0.02f),
            built = () => {
                float top = 0;
                int awake = 0;
                foreach (var body in bodies) {
                    top = Mathf.Max(top, body.position.y);
                    if (!body.IsSleeping()) awake++;
                }
                return "{\"bodies\":" + bodies.Count + ",\"awake\":" + awake + ",\"top\":" + top.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}";
            }
        };
    }

    // The walking mannequin of the stress scene, ready to instantiate. Each one starts at its own time of the clip.
    public static Animator Walker(float offset) {
        var body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("walker"));
        var animator = body.GetComponent<Animator>();
        animator.Play("Walk_Loop", 0, offset);
        return animator;
    }

    // 120 animated characters in a grid. One sun without shadows.
    static Case Characters() {
        Cam(new Vector3(0, 7, -15), new Vector3(0, 0, -1));
        Sun(LightShadows.None);
        var all = new List<Animator>();
        for (var i = 0; i < 120; i++) {
            var animator = Walker((i * 0.137f) % 1);
            animator.transform.position = new Vector3((i % 12 - 5.5f) * 1.5f, 0, (i / 12 - 4.5f) * 1.5f);
            all.Add(animator);
        }
        return new Case {
            freeze = time => { for (var i = 0; i < all.Count; i++) { all[i].speed = 0; all[i].Play("Walk_Loop", 0, (i * 0.137f + time / all[i].runtimeAnimatorController.animationClips[0].length) % 1); } },
            built = () => "{\"characters\":" + all.Count + "}"
        };
    }

    // 100,000 live particles: main, emission, shape, velocity, color and size over lifetime.
    static Case Particles() {
        Cam(new Vector3(0, 10, -40), new Vector3(0, 5, 0));
        var system = new GameObject("particles").AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        system.useAutoRandomSeed = false;
        system.randomSeed = 4242;
        var main = system.main;
        main.maxParticles = 100000;
        main.duration = 5;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = 5;
        main.startSpeed = 1;
        main.startSize = 0.1f;
        var emission = system.emission;
        emission.rateOverTime = 20000;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(20, 1, 20);
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.x = 0; velocity.y = 2; velocity.z = 0;
        var color = system.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.yellow, 0), new GradientColorKey(Color.red, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        color.color = gradient;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        system.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat("particle");
        system.Play();
        return new Case { built = () => "{\"particles\":" + system.particleCount + "}" };
    }

    // 300 agents walk between random points of a 100 m square with 100 obstacles. A new point when one arrives.
    static Case Agents() {
        Cam(new Vector3(0, 80, -70), Vector3.zero);
        Sun(LightShadows.None);
        var random = new System.Random(4242);
        Func<float, float> spread = half => ((float)random.NextDouble() * 2 - 1) * half;
        var material = Mat("cube");
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = new Vector3(0, -0.5f, 0);
        ground.transform.localScale = new Vector3(100, 1, 100);
        ground.GetComponent<Renderer>().sharedMaterial = material;
        for (var i = 0; i < 100; i++) {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = new Vector3((i % 10 - 4.5f) * 9 + spread(2), 1, (i / 10 - 4.5f) * 9 + spread(2));
            box.transform.localScale = new Vector3(3, 2, 3);
            box.GetComponent<Renderer>().sharedMaterial = material;
        }
        var sources = new List<NavMeshBuildSource>();
        var bounds = new Bounds(Vector3.zero, new Vector3(100, 20, 100));
        NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, bounds, Vector3.zero, Quaternion.identity));
        var capsule = Resources.GetBuiltinResource<Mesh>("Capsule.fbx");
        var agents = new List<NavMeshAgent>();
        Func<Vector3> point = () => {
            NavMesh.SamplePosition(new Vector3(spread(48), 0, spread(48)), out var hit, 10, NavMesh.AllAreas);
            return hit.position;
        };
        for (var i = 0; i < 300; i++) {
            var body = new GameObject("agent");
            body.transform.position = point();
            var shape = new GameObject("shape");
            shape.transform.SetParent(body.transform, false);
            shape.transform.localPosition = new Vector3(0, 1, 0);
            shape.AddComponent<MeshFilter>().sharedMesh = capsule;
            shape.AddComponent<MeshRenderer>().sharedMaterial = material;
            var agent = body.AddComponent<NavMeshAgent>();
            agent.SetDestination(point());
            agents.Add(agent);
        }
        return new Case {
            step = frame => {
                for (var i = 0; i < agents.Count; i++) {
                    var agent = agents[i];
                    if (!agent.pathPending && agent.remainingDistance < 1) agent.SetDestination(point());
                }
            },
            built = () => {
                var moving = 0;
                foreach (var agent in agents) if (agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.01f) moving++;
                return "{\"agents\":" + agents.Count + ",\"moving\":" + moving + "}";
            }
        };
    }
}
