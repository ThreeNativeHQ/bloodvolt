using UnityEngine;
public class Turn : MonoBehaviour {
    void LateUpdate() { transform.localRotation=Quaternion.Euler(0,0,32); }
}
