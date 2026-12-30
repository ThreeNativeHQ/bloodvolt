using UnityEngine;

public class Gem : MonoBehaviour {
    // The trophy of a win turns too, but nobody collects it.
    public bool prize;
    float phase;

    void Start() {
        if (!prize) transform.eulerAngles = new Vector3(45, 0, 45);
        phase = transform.position.x;
    }

    void Update() {
        transform.Rotate(Vector3.up * 90.0f * Time.deltaTime, Space.World);
        var at = transform.position;
        var height = prize ? at.y : 0.8f + Mathf.Sin(Time.time * 2.0f + phase) * 0.15f;
        transform.position = new Vector3(at.x, height, at.z);
    }

    void OnTriggerEnter(Collider other) {
        if (prize || other.GetComponent<PlayerController>() == null) return;
        GameManager.instance.Collect(transform.position);
        Destroy(gameObject);
    }
}
