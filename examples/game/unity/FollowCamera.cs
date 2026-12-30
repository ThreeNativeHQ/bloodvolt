using UnityEngine;

public class FollowCamera : MonoBehaviour {
    public Vector3 offset = new Vector3(0.0f, 8.0f, -7.0f);

    void LateUpdate() {
        var target = GameManager.instance.player.transform.position;
        transform.position = Vector3.Lerp(transform.position, target + offset, 6.0f * Time.deltaTime);
        transform.LookAt(target + Vector3.up);
    }
}
