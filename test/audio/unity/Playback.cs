// isPlaying, time and timeSamples after each call of a script, and after the frames between them.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Playback {
    static readonly List<object> rows = new List<object>();
    static AudioSource s;
    static double start;
    static void Log(string what) => rows.Add(new object[] { what, s.isPlaying ? 1 : 0, s.time, s.timeSamples, AudioSettings.dspTime - start });
    static IEnumerator Frames(int n, string what) { for (int f = 0; f < n; f++) { yield return null; Rig.Pull(); Log(what + "+" + (f + 1)); } }

    public static IEnumerator Run(Oracle o) {
        AudioRenderer.Start();
        Rig.Listener();
        s = Rig.Source(Rig.Sine(440, 0.5f, 24000), false);
        yield return Rig.Frames(3);
        start = AudioSettings.dspTime;
        Log("new");
        s.Play(); Log("Play"); yield return Frames(5, "Play");
        s.Pause(); Log("Pause"); yield return Frames(3, "Pause");
        s.UnPause(); Log("UnPause"); yield return Frames(4, "UnPause");
        s.time = 0.2f; Log("time=0.2"); yield return Frames(3, "time");
        s.timeSamples = 20000; Log("timeSamples=20000"); yield return Frames(8, "end");
        s.Play(); Log("Play2"); yield return Frames(3, "Play2");
        s.Play(); Log("Play3"); yield return Frames(3, "Play3");
        s.Stop(); Log("Stop"); yield return Frames(2, "Stop");
        s.UnPause(); Log("UnPauseStopped"); yield return Frames(2, "UnPauseStopped");
        s.time = 0.1f; Log("timeStopped"); s.Play(); Log("PlayAt"); yield return Frames(3, "PlayAt");
        s.Stop(); s.PlayDelayed(0.1f); Log("PlayDelayed"); yield return Frames(10, "PlayDelayed");
        s.Stop(); s.PlayScheduled(AudioSettings.dspTime + 0.1); Log("PlayScheduled"); yield return Frames(10, "PlayScheduled");
        s.SetScheduledEndTime(AudioSettings.dspTime + 0.05); Log("SetScheduledEndTime"); yield return Frames(8, "Scheduled");
        s.loop = true; s.pitch = 2; s.Play(); Log("loop2x"); yield return Frames(20, "loop2x");
        s.loop = false; s.pitch = 0.5f; Log("half"); yield return Frames(4, "half");
        s.pitch = 0; Log("zero"); yield return Frames(3, "zero");
        s.pitch = -1; s.timeSamples = 3000; Log("back"); yield return Frames(6, "back");
        s.pitch = 1; s.Stop(); s.mute = true; s.Play(); Log("mute"); yield return Frames(3, "mute");
        s.mute = false; AudioListener.pause = true; Log("listenerPause"); yield return Frames(3, "listenerPause");
        AudioListener.pause = false; Log("listenerResume"); yield return Frames(3, "listenerResume");
        s.enabled = false; Log("disabled"); yield return Frames(2, "disabled");
        s.enabled = true; Log("enabled"); yield return Frames(2, "enabled");
        s.gameObject.SetActive(false); Log("inactive"); s.gameObject.SetActive(true); Log("active"); yield return Frames(2, "active");
        s.Stop(); Time.timeScale = 0; s.Play(); Log("timeScale0"); yield return Frames(4, "timeScale0"); Time.timeScale = 1;
        s.Stop(); s.PlayOneShot(s.clip, 0.5f); Log("OneShot"); yield return Frames(3, "OneShot");
        o.Write("script", rows);

        // When a source starts on its own, and what PlayOneShot and the ends of clips report.
        rows.Clear();
        Rig.Listener();
        var shortClip = Rig.Sine(440, 0.5f, 4800);
        var a = new GameObject("awake").AddComponent<AudioSource>();
        a.clip = shortClip; a.loop = true; s = a; start = AudioSettings.dspTime;
        Log("added"); yield return Frames(2, "added");
        a.enabled = false; a.enabled = true; Log("reenabled"); yield return Frames(3, "reenabled");
        a.gameObject.SetActive(false); Log("off"); a.gameObject.SetActive(true); Log("on"); yield return Frames(3, "on");
        var copy = Object.Instantiate(a.gameObject).GetComponent<AudioSource>(); s = copy; Log("copy"); yield return Frames(3, "copy");
        a.Stop(); copy.Stop(); s = a; a.loop = false; a.PlayOneShot(shortClip); Log("shot"); yield return Frames(10, "shot");
        a.Play(); Log("short"); yield return Frames(10, "short");
        a.Play(); yield return Frames(2, "again"); a.clip = Rig.Sine(880, 0.5f, 9600); Log("newClip"); yield return Frames(3, "newClip");
        a.clip = null; Log("nullClip"); a.Play(); Log("playNull"); yield return Frames(2, "playNull");
        a.clip = shortClip; a.Play(48000); Log("playDelayedSamples"); yield return Frames(3, "delayedSamples");
        a.Stop(); a.loop = true; a.pitch = -1; a.Play(); Log("playBack"); yield return Frames(8, "playBack");
        o.Write("awake", rows);
        AudioRenderer.Stop();
    }
}
