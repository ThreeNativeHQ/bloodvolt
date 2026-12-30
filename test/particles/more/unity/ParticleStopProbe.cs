using UnityEngine;

public class ParticleStopProbe : MonoBehaviour {
    public int stops;
    void OnParticleSystemStopped() { stops++; }
}
