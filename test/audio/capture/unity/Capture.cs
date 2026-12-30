using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Capture {
    public static IEnumerator Run(Oracle o) {
        const string device = "ua013c";
        bool listed = System.Array.IndexOf(Microphone.devices, device) >= 0;
        o.Write("listed", listed);
        if (listed) {
            Microphone.GetDeviceCaps(device, out int min, out int max);
            o.Write("limits", min, max);
            foreach (var pair in new[] { (0,48000), (1,0), (3601,48000) }) {
                try { o.Write("invalid" + pair.Item1, Microphone.Start(device,false,pair.Item1,pair.Item2) == null); }
                catch (System.Exception e) { o.Write("invalid" + pair.Item1, e.GetType().Name); }
            }
            const string missing = "ua013c-unknown";
            o.Write("missing", Microphone.GetPosition(missing), Microphone.IsRecording(missing));
            var clip = Microphone.Start(device, true, 1, 48000);
            if (clip != null) {
                o.Write("clip", clip.samples, clip.frequency, clip.channels, Microphone.IsRecording(device));
                var again = Microphone.Start(device, true, 1, 48000);
                o.Write("again", again == null, again == clip);
                Microphone.End(device);
                o.Write("end", Microphone.GetPosition(device), Microphone.IsRecording(device));
                Microphone.Start(device, false, 1, 48000);
                yield return new WaitForSecondsRealtime(1.6f);
                o.Write("finish", Microphone.GetPosition(device), Microphone.IsRecording(device));
                Microphone.End(device);
            }
        }
        AudioRenderer.Start();
        var listener = Rig.Listener();
        var source = Rig.Source(Rig.Sine(440));
        source.spatialBlend = source.dopplerLevel = 1;
        source.Play();
        var old = Time.fixedDeltaTime;
        Time.fixedDeltaTime = 2;
        var rows = new List<float>();
        foreach (bool moveListener in new[] { false, true }) {
            foreach (var mode in new[] { AudioVelocityUpdateMode.Fixed, AudioVelocityUpdateMode.Dynamic }) {
                listener.velocityUpdateMode = moveListener ? mode : AudioVelocityUpdateMode.Dynamic;
                source.velocityUpdateMode = moveListener ? AudioVelocityUpdateMode.Dynamic : mode;
                listener.transform.position = Vector3.zero;
                source.transform.position = Vector3.forward * 30;
                yield return Rig.Frames(10);
                for (int i=1; i<=40; i++) {
                    if (moveListener) listener.transform.position = Vector3.forward * (i / 3f);
                    else source.transform.position = Vector3.forward * (30 - i / 3f);
                    yield return null;
                    Rig.Pull();
                }
                rows.Add((float)Rig.Frequency(14336));
            }
        }
        Time.fixedDeltaTime = old;
        o.Write("pitch", rows);
        AudioRenderer.Stop();
    }
}
