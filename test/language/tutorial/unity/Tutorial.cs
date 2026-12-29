using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Tutorial {
    public class PlayerController : MonoBehaviour {
        public CharacterController character;
        public const float Speed = 5;
        public void Step(float axis, bool jump, float dt) {
            var motion = new Vector3(axis * Speed, 0, 0);
            if (jump) motion += Vector3.up * 8;
            character.Move(motion * dt);
        }
        void Update() { Step(Input.GetAxis("Horizontal"), Input.GetButtonDown("Jump"), Time.deltaTime); }
    }
    public class Health : MonoBehaviour {
        public float hp = 100;
        public void TakeDamage(float amount) { hp -= amount; }
    }
    public class Enemy : MonoBehaviour {
        public Transform target;
        public Health health;
        public void Step(float dt) {
            if (health != null && health.hp > 0 && target != null)
                transform.position = Vector3.Lerp(transform.position, target.position, dt);
        }
        void Update() { Step(Time.deltaTime); }
    }
    public class Coin : MonoBehaviour {
        public void OnTriggerEnter(Collider other) {
            if (other.gameObject.name == "Player") GameManager.instance.AddScore(10);
        }
    }
    public class Spawner : MonoBehaviour {
        public GameObject prefab;
        public List<GameObject> items = new List<GameObject>();
        public List<Vector3> path = new List<Vector3>();
        public void Spawn(Vector3 point) {
            path.Add(point);
            items.Add(Instantiate(prefab, point, Quaternion.identity));
        }
        public float Total() {
            float sum = 0;
            foreach (var item in items) sum += item.transform.position.x;
            return sum;
        }
    }
    public struct Label { public string text; }
    public class GameManager : MonoBehaviour {
        public static GameManager instance;
        public static int score;
        public string title = "Score";
        public string scoreText = "";
        public Label label;
        public int? last;
        void Awake() { instance = this; }
        public void AddScore(int points) {
            GameManager.score += points;
            last = points;
            scoreText = $"{title} {GameManager.score}";
            label = new Label { text = scoreText };
        }
    }
    public class FollowCamera : MonoBehaviour {
        public Transform target;
        public void LateUpdate() {
            if (target != null) transform.position = Vector3.Lerp(transform.position, target.position, 0.5f);
        }
    }
    public static IEnumerator Run(Oracle o) {
        var player = new GameObject("Player");
        var controller = player.AddComponent<PlayerController>();
        controller.character = player.AddComponent<CharacterController>();
        controller.Step(1, true, 0.5f);
        o.Write("jump", player.transform.position.y);
        var enemy = new GameObject().AddComponent<Enemy>();
        o.Write("defaults", enemy.target == null && enemy.health == null);
        enemy.target = player.transform;
        enemy.health = enemy.gameObject.AddComponent<Health>();
        enemy.GetComponent<Health>().TakeDamage(10);
        enemy.Step(0.25f);
        o.Write("hp", enemy.health.hp);
        o.Write("chase", enemy.transform.position.x);
        var camera = new GameObject().AddComponent<FollowCamera>();
        camera.target = enemy.transform;
        camera.LateUpdate();
        o.Write("follow", camera.transform.position.x);
        var manager = new GameObject().AddComponent<GameManager>();
        GameManager.score = 0;
        GameManager.score += 1;
        manager.title = "Coins";
        var coin = new GameObject().AddComponent<Coin>();
        coin.OnTriggerEnter(controller.character);
        o.Write("score", GameManager.score);
        o.Write("text", manager.label.text == "Coins 11");
        o.Write("last", manager.last.Value);
        var spawner = new GameObject().AddComponent<Spawner>();
        spawner.prefab = new GameObject("Gem");
        spawner.Spawn(new Vector3(3,0,0));
        spawner.Spawn(new Vector3(7,0,0));
        o.Write("count", spawner.items.Count);
        o.Write("first", spawner.items[0].transform.position.x);
        o.Write("path", spawner.path[1].x);
        o.Write("total", spawner.Total());
        Object.DestroyImmediate(spawner.gameObject);
        Object.DestroyImmediate(manager.gameObject);
        yield break;
    }
}
