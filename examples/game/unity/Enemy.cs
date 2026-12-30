using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour {
    NavMeshAgent agent;
    Animator animator;
    float stunned;
    bool stopped;

    void Start() {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        animator.Play("Run");
    }

    void Update() {
        if (stopped) return;
        if (stunned > 0.0f) {
            stunned -= Time.deltaTime;
            if (stunned <= 0.0f) {
                agent.isStopped = false;
                animator.CrossFade("Run", 0.2f);
            }
            return;
        }
        var prey = GameManager.instance.player.transform.position;
        agent.SetDestination(prey);
        if (Vector3.Distance(transform.position, prey) < 1.1f) {
            animator.Play("Attack");
            GameManager.instance.Lose();
        }
    }

    // A ball hit this warden: it stands for a moment.
    public void Stun() {
        if (stopped) return;
        stunned = 3.0f;
        agent.isStopped = true;
        animator.CrossFade("Idle", 0.2f);
    }

    public void Stop() {
        stopped = true;
        agent.isStopped = true;
    }
}
