using UnityEngine;

public class Ball : MonoBehaviour {
    void OnCollisionEnter(Collision collision) {
        var enemy = collision.gameObject.GetComponent<Enemy>();
        if (enemy == null) return;
        enemy.Stun();
        Effects.instance.Burst(transform.position, Color.yellow, 25);
        Effects.instance.Play(Effects.instance.hit);
        Debug.Log("stun");
        Destroy(gameObject);
    }
}
