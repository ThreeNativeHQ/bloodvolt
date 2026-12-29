using UnityEngine;
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;

class Mover : MonoBehaviour {
    public float speed = 2;
    void Update() { transform.position += Vector3.up * speed * Time.deltaTime; }
}
class Health : MonoBehaviour {
    public float hp = 100;
    public void TakeDamage(float amount) { hp -= amount; }
}
class Chaser : MonoBehaviour {
    public Transform target;
    public float speed = 3, cooldown;
    Health health;
    void Start() { health = GetComponent<Health>(); }
    void Update() {
        if (health.hp <= 0 || target == null) return;
        var to = target.position - transform.position;
        if (to.sqrMagnitude > 4) transform.position += to.normalized * speed * Time.deltaTime;
        cooldown -= Time.deltaTime;
        if (cooldown <= 0) { cooldown = 1; health.TakeDamage(0.01f); }
    }
}
class Spinner : MonoBehaviour {
    public float speed = 45;
    void Update() { transform.Rotate(Vector3.up * speed * Time.deltaTime); }
}
class Bullet : MonoBehaviour {
    public int life, slot;
    void Update() {
        transform.position += Vector3.up * Time.deltaTime;
        if (--life == 0) {
            var next = new GameObject().AddComponent<Bullet>();
            next.slot = slot;
            next.life = 120;
            Driver.objects[slot] = next.transform;
            Destroy(gameObject);
        }
    }
}
class PathSum : MonoBehaviour {
    public List<float> weights = new List<float>();
    void Update() {
        float sum = 0;
        for (int i = 0; i < weights.Count; i++) sum += weights[i];
        transform.position += Vector3.up * sum * Time.deltaTime;
    }
}
enum Motion { Idle, Running }
static class ScoreManager {
    public static int score;
    public static void Record() { score++; }
}
class Runner : MonoBehaviour {
    public Motion state;
    void Update() {
        if (state == Motion.Running && gameObject.CompareTag("Player")) {
            transform.position += Vector3.right * Time.deltaTime;
            ScoreManager.Record();
        }
    }
}
class Carousel : MonoBehaviour {
    void Update() {
        for (int i = 0; i < transform.childCount; i++)
            transform.GetChild(i).Rotate(Vector3.up * (30f + i) * Time.deltaTime);
    }
}
[DefaultExecutionOrder(-1000)]
class Before : MonoBehaviour {
    public static long begin;
    void Update() { begin = Stopwatch.GetTimestamp(); }
}
[DefaultExecutionOrder(1000)]
public class Driver : MonoBehaviour {
    public static Transform[] objects = new Transform[10000];
    long[] times = new long[400];
    int frame;
    [RuntimeInitializeOnLoadMethod]
    static void Setup() {
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        Time.captureDeltaTime = 0.016f;
        var root = new GameObject();
        root.AddComponent<Before>();
        var target = new GameObject().transform;
        target.position = new Vector3(500,0,500);
        int kind = int.Parse(Environment.GetEnvironmentVariable("SCRIPT_KIND"));
        if (kind == 6) objects = new Transform[30000];
        for (int i = 0; i < 10000; i++) {
            var go = new GameObject();
            objects[i] = go.transform;
            go.transform.position = new Vector3(i * 0.01f,0,0);
            switch (kind) {
                case 0: go.AddComponent<Mover>(); break;
                case 1: go.AddComponent<Health>(); go.AddComponent<Chaser>().target = target; break;
                case 2: go.AddComponent<Spinner>(); break;
                case 3: var b = go.AddComponent<Bullet>(); b.slot = i; b.life = i%120+1; break;
                case 4: var p = go.AddComponent<PathSum>(); for (int j=1;j<=8;j++) p.weights.Add(j); break;
                case 5:
                    go.tag = i%3 == 0 ? "Untagged" : "Player";
                    go.AddComponent<Runner>().state = i%2 == 0 ? Motion.Idle : Motion.Running;
                    break;
                case 6:
                    go.AddComponent<Carousel>();
                    for (int j=1;j<=2;j++) {
                        var child = new GameObject().transform;
                        child.SetParent(go.transform,false);
                        objects[i+j*10000] = child;
                    }
                    break;
            }
        }
        root.AddComponent<Driver>();
    }
    void Update() {
        long elapsed = Stopwatch.GetTimestamp() - Before.begin;
        if (frame >= 200) times[frame-200] = elapsed;
        if (++frame != 600) return;
        Array.Sort(times);
        using (var w = new BinaryWriter(File.Create(Environment.GetEnvironmentVariable("SCRIPT_OUT")))) {
            w.Write(times[200]*1000.0/Stopwatch.Frequency);
            w.Write(times[380]*1000.0/Stopwatch.Frequency);
            w.Write(ScoreManager.score);
            foreach (var t in objects) {
                var v = t.position;
                w.Write(v.x); w.Write(v.y); w.Write(v.z); w.Write(t.forward.x);
            }
        }
        Application.Quit();
    }
}
