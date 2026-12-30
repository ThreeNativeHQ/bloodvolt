using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GameManager : MonoBehaviour {
    public static GameManager instance;

    public int score;
    public bool over;
    GameObject level;
    Transform hud;
    public PlayerController player;
    public List<Enemy> enemies = new List<Enemy>();
    List<Renderer> dots = new List<Renderer>();

    void Awake() {
        GameManager.instance = this;
        gameObject.AddComponent<Effects>();

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.transform.eulerAngles = new Vector3(50, -30, 0);

        var eye = new GameObject("Main Camera");
        eye.tag = "MainCamera";
        eye.AddComponent<Camera>();
        eye.AddComponent<AudioListener>();
        eye.AddComponent<FollowCamera>();
        eye.transform.position = new Vector3(0, 8, -15);
    }

    void Start() { Build(); }

    void Update() {
        if (over && Input.GetKeyDown(KeyCode.R)) Restart();
    }

    GameObject Box(string name, Vector3 at, Vector3 size, Color color) {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(level.transform, false);
        box.transform.position = at;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().material.color = color;
        return box;
    }

    // The floor and the walls first: they are the ground of the NavMesh. The crates come after it, so that enemies
    // walk into them.
    void Build() {
        score = 0;
        over = false;
        level = new GameObject("Level");

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.SetParent(level.transform, false);
        floor.transform.localScale = new Vector3(3, 1, 3);
        floor.GetComponent<Renderer>().material.color = new Color(0.35f, 0.55f, 0.3f);

        var stone = new Color(0.45f, 0.45f, 0.5f);
        Box("Wall", new Vector3(0, 0.75f, 15.5f), new Vector3(32, 1.5f, 1), stone);
        Box("Wall", new Vector3(0, 0.75f, -15.5f), new Vector3(32, 1.5f, 1), stone);
        Box("Wall", new Vector3(15.5f, 0.75f, 0), new Vector3(1, 1.5f, 30), stone);
        Box("Wall", new Vector3(-15.5f, 0.75f, 0), new Vector3(1, 1.5f, 30), stone);
        foreach (var at in new[] { new Vector3(-6, 1, -4), new Vector3(6, 1, -4), new Vector3(-6, 1, 6), new Vector3(6, 1, 6) }) {
            Box("Pillar", at, new Vector3(2, 2, 2), stone);
        }

        BuildNavMesh();

        foreach (var at in new[] { new Vector3(-2, 0.5f, 2), new Vector3(-0.9f, 0.5f, 2), new Vector3(0.2f, 0.5f, 2), new Vector3(1.3f, 0.5f, 2), new Vector3(-0.4f, 1.55f, 2), new Vector3(0.7f, 1.55f, 2) }) {
            var crate = Box("Crate", at, Vector3.one, new Color(0.65f, 0.45f, 0.2f));
            crate.AddComponent<Rigidbody>();
        }

        foreach (var at in new[] { new Vector3(-11, 0.8f, -11), new Vector3(11, 0.8f, -11), new Vector3(11, 0.8f, 11), new Vector3(-11, 0.8f, 11), new Vector3(0, 0.8f, 9) }) {
            var gem = Box("Gem", at, new Vector3(0.6f, 0.6f, 0.6f), new Color(0.1f, 0.9f, 1.0f));
            gem.GetComponent<BoxCollider>().isTrigger = true;
            gem.AddComponent<Gem>();
        }

        player = SpawnPlayer(new Vector3(0, 0, -8));
        enemies.Clear();
        foreach (var at in new[] { new Vector3(-12, 0, 13), new Vector3(12, 0, 13), new Vector3(0, 0, 13) }) {
            enemies.Add(SpawnEnemy(at));
        }
        BuildHud();
    }

    void BuildNavMesh() {
        var bounds = new Bounds(Vector3.zero, new Vector3(40, 10, 40));
        var sources = new List<NavMeshBuildSource>();
        var markups = new List<NavMeshBuildMarkup>();
        NavMeshBuilder.CollectSources(bounds, -1, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
        var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, bounds, Vector3.zero, Quaternion.identity);
        NavMesh.AddNavMeshData(data);
    }

    // A warden: the rig of Resources under a GameObject that walks.
    GameObject SpawnWarden(string name, Vector3 at, Color tint) {
        var body = new GameObject(name);
        body.transform.SetParent(level.transform, false);
        body.transform.position = at;
        var rig = Instantiate(Resources.Load<GameObject>("models/warden"), body.transform);
        rig.name = "Rig";
        rig.transform.localScale = Vector3.one * 0.8f;
        foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>()) {
            skin.material.color = tint;
        }
        return body;
    }

    PlayerController SpawnPlayer(Vector3 at) {
        var body = SpawnWarden("Player", at, Color.white);
        var controller = body.AddComponent<CharacterController>();
        controller.center = new Vector3(0, 0.9f, 0);
        controller.height = 1.8f;
        controller.radius = 0.4f;
        return body.AddComponent<PlayerController>();
    }

    Enemy SpawnEnemy(Vector3 at) {
        var body = SpawnWarden("Enemy", at, new Color(1.0f, 0.35f, 0.3f));
        var shape = body.AddComponent<CapsuleCollider>();
        shape.center = new Vector3(0, 0.9f, 0);
        shape.height = 1.8f;
        shape.radius = 0.5f;
        body.AddComponent<Rigidbody>().isKinematic = true;
        var agent = body.AddComponent<NavMeshAgent>();
        agent.speed = 2.5f;
        agent.angularSpeed = 360.0f;
        agent.radius = 0.5f;
        return body.AddComponent<Enemy>();
    }

    // The score is five balls over the view: dark until a gem lights one.
    void BuildHud() {
        hud = new GameObject("Hud").transform;
        hud.SetParent(Camera.main.transform, false);
        dots.Clear();
        for (int i = 0; i < 5; i++) {
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dot.GetComponent<SphereCollider>());
            dot.transform.SetParent(hud, false);
            dot.transform.localPosition = new Vector3((i - 2) * 0.45f, 2.4f, 5.0f);
            dot.transform.localScale = Vector3.one * 0.3f;
            var paint = dot.GetComponent<Renderer>();
            paint.material.color = new Color(0.15f, 0.15f, 0.2f);
            dots.Add(paint);
        }
    }

    public void Collect(Vector3 at) {
        if (over) return;
        dots[score].material.color = new Color(1.0f, 0.8f, 0.1f);
        score += 1;
        Effects.instance.Burst(at, new Color(0.3f, 0.9f, 1.0f), 30);
        Effects.instance.Play(Effects.instance.coin);
        Debug.Log($"gem {score}");
        if (score == 5) Win();
    }

    void Win() {
        over = true;
        foreach (var enemy in enemies) enemy.Stop();
        var gold = new Color(1.0f, 0.8f, 0.1f);
        var trophy = new GameObject("Trophy");
        trophy.transform.SetParent(level.transform, false);
        trophy.transform.position = player.transform.position + Vector3.up * 3.2f;
        var stem = Box("Stem", trophy.transform.position, new Vector3(0.25f, 0.6f, 0.25f), gold);
        var cup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cup.transform.position = trophy.transform.position + Vector3.up * 0.55f;
        cup.transform.localScale = new Vector3(0.9f, 0.7f, 0.9f);
        cup.GetComponent<Renderer>().material.color = gold;
        Destroy(cup.GetComponent<SphereCollider>());
        Destroy(stem.GetComponent<BoxCollider>());
        stem.transform.SetParent(trophy.transform, true);
        cup.transform.SetParent(trophy.transform, true);
        trophy.AddComponent<Gem>().prize = true;
        for (int i = 0; i < 6; i++) {
            var around = Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 2.0f;
            Effects.instance.Burst(player.transform.position + around + Vector3.up, new Color((i % 3) * 0.5f, 0.8f, ((i + 1) % 3) * 0.5f), 40);
        }
        Effects.instance.Play(Effects.instance.win);
        Debug.Log("win");
    }

    public void Lose() {
        if (over) return;
        over = true;
        foreach (var enemy in enemies) enemy.Stop();
        // A red cross over the view.
        foreach (var angle in new[] { 45.0f, -45.0f }) {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<BoxCollider>());
            bar.transform.SetParent(hud, false);
            bar.transform.localPosition = new Vector3(0, 0, 4);
            bar.transform.localEulerAngles = new Vector3(0, 0, angle);
            bar.transform.localScale = new Vector3(2.4f, 0.3f, 0.1f);
            bar.GetComponent<Renderer>().material.color = Color.red;
        }
        Effects.instance.Burst(player.transform.position + Vector3.up, Color.red, 80);
        Effects.instance.Play(Effects.instance.lose);
        Debug.Log("lose");
    }

    void Restart() {
        Destroy(level);
        Destroy(hud.gameObject);
        NavMesh.RemoveAllNavMeshData();
        Build();
        Debug.Log("restart");
    }
}
