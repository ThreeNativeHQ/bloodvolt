using UnityEngine;

public class PlayerController : MonoBehaviour {
    public float speed = 5.0f;
    public float pushPower = 3.0f;
    CharacterController controller;
    Animator animator;
    bool walking;

    void Start() {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        animator.Play("Idle");
    }

    void Update() {
        if (GameManager.instance.over) {
            Walk(false);
            return;
        }
        var motion = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
        if (motion.sqrMagnitude > 1.0f) motion.Normalize();
        controller.Move((motion * speed + Vector3.down * 5.0f) * Time.deltaTime);
        if (motion != Vector3.zero) {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(motion), 12.0f * Time.deltaTime);
        }
        Walk(motion != Vector3.zero);
        if (Input.GetKeyDown(KeyCode.Space)) Throw();
    }

    void Walk(bool now) {
        if (now == walking) return;
        walking = now;
        animator.CrossFade(now ? "Run" : "Idle", 0.15f);
    }

    public void Throw() {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.position = transform.position + Vector3.up * 1.0f + transform.forward * 0.9f;
        ball.transform.localScale = Vector3.one * 0.45f;
        ball.GetComponent<Renderer>().material.color = Color.yellow;
        var body = ball.AddComponent<Rigidbody>();
        body.linearVelocity = transform.forward * 14.0f + Vector3.up * 1.5f;
        ball.AddComponent<Ball>();
        Destroy(ball, 3.0f);
        Effects.instance.Play(Effects.instance.shot);
    }

    // The player pushes the crates that it walks into, as in the CharacterController example of Unity.
    void OnControllerColliderHit(ControllerColliderHit hit) {
        var body = hit.rigidbody;
        if (body == null || body.isKinematic || hit.moveDirection.y < -0.3f) return;
        body.linearVelocity = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z) * pushPower;
    }
}
