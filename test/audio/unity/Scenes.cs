// Five scenes whose mixed level the browser and Linux must reach within 1 dB. All sources stand in the middle.
using System.Collections;
using UnityEngine;

public static class Scenes {
    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        for (int scene = 0; scene < 5; scene++) {
            var listener = Rig.Listener();
            if (scene == 0) {
                var a = Rig.Source(Rig.Sine(440)); a.volume = 0.8f; a.Play();
                var b = Rig.Source(Rig.Sine(1000)); b.volume = 0.3f; b.Play();
            } else if (scene == 1) {
                var a = Rig.Source(Rig.Sine(440)); a.spatialBlend = 1; a.transform.position = new Vector3(0, 0, 4); a.Play();
                AudioListener.volume = 0.8f;
            } else if (scene == 2) {
                var a = Rig.Source(Rig.Sine(440, 0.9f)); a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 2; a.maxDistance = 20;
                listener.transform.position = new Vector3(0, 0, -3); a.transform.position = new Vector3(0, 0, 8); a.Play();
            } else if (scene == 3) {
                var a = Rig.Source(Rig.Sine(2000, 0.8f)); a.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1000; a.Play();
                var b = Rig.Source(Rig.Sine(200, 0.4f)); var h = b.gameObject.AddComponent<AudioHighPassFilter>(); h.cutoffFrequency = 300; h.highpassResonanceQ = 2; b.Play();
            } else {
                var a = Rig.Source(null); a.volume = 0.5f; var shot = Rig.Sine(500); a.PlayOneShot(shot, 0.6f); a.PlayOneShot(shot);
                var m = Rig.Source(Rig.Sine(800)); m.mute = true; m.Play();
                var p = Rig.Source(Rig.Sine(900)); p.Play(); p.Pause();
                var f = Rig.Source(Rig.Sine(330, 0.3f)); f.pitch = 2; f.Play();
            }
            yield return Rig.Frames(30);
            o.Write("scene" + scene, Rig.Level(12288));
        }
        AudioRenderer.Stop();
    }
}
