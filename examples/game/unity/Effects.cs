using UnityEngine;

public class Effects : MonoBehaviour {
    public static Effects instance;

    Material paint;
    public AudioClip coin;
    public AudioClip shot;
    public AudioClip hit;
    public AudioClip win;
    public AudioClip lose;
    AudioSource source;

    void Awake() {
        Effects.instance = this;
        paint = new Material(Shader.Find("Sprites/Default"));
        source = gameObject.AddComponent<AudioSource>();
        coin = Tone("coin", 880.0f, 1320.0f, 0.15f);
        shot = Tone("shot", 500.0f, 200.0f, 0.12f);
        hit = Tone("hit", 180.0f, 90.0f, 0.2f);
        win = Tone("win", 440.0f, 1760.0f, 0.8f);
        lose = Tone("lose", 440.0f, 55.0f, 0.9f);
    }

    // A sine tone that slides from one pitch to another and fades out.
    AudioClip Tone(string name, float from, float to, float seconds) {
        int rate = 44100;
        var samples = Mathf.FloorToInt(rate * seconds);
        var data = new float[samples];
        var phase = 0.0f;
        for (int i = 0; i < samples; i++) {
            var t = i / (samples * 1.0f);
            phase += Mathf.Lerp(from, to, t) / rate * 2.0f * Mathf.PI;
            data[i] = Mathf.Sin(phase) * (1.0f - t) * 0.4f;
        }
        var clip = AudioClip.Create(name, samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void Play(AudioClip clip) {
        source.PlayOneShot(clip);
    }

    public void Burst(Vector3 at, Color color, int count) {
        var burst = new GameObject("Burst");
        burst.transform.position = at;
        var particles = burst.AddComponent<ParticleSystem>();
        particles.Stop();
        var main = particles.main;
        main.startColor = color;
        main.startLifetime = 0.8f;
        main.startSpeed = 5.0f;
        main.startSize = 0.25f;
        main.gravityModifier = 1.0f;
        var emission = particles.emission;
        emission.enabled = false;
        burst.GetComponent<ParticleSystemRenderer>().material = paint;
        particles.Emit(count);
        particles.Play();
        Destroy(burst, 2.0f);
    }
}
