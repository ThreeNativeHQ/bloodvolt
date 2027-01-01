// The Unity twin of the ac2 phase of test/frameTiming/app/main.blood: the number of results of
// FrameTimingManager.GetLatestTimings, their order, the limit of numFrames and the result before the first capture.
using System.Collections;
using UnityEngine;

public static class FrameTimingCase {
    static void Fill(FrameTiming[] a, double value) { for (int i = 0; i < a.Length; i++) a[i].cpuFrameTime = value; }
    static int Changed(FrameTiming[] a, double sentinel) { int n = 0; for (int i = 0; i < a.Length; i++) if (a[i].cpuFrameTime != sentinel) n++; return n; }

    public static IEnumerator Run(Oracle o) {
        o.Write("ac2enabled", FrameTimingManager.IsFeatureEnabled());
        var before = new FrameTiming[4];
        Fill(before, -1);
        o.Write("ac2before", FrameTimingManager.GetLatestTimings(4, before));
        o.Write("ac2beforewritten", Changed(before, -1));
        var zero = new FrameTiming[3];
        Fill(zero, -1);
        o.Write("ac2zero", FrameTimingManager.GetLatestTimings(0, zero));
        // 60 frames capture, then 10 frames without a capture.
        for (int f = 0; f < 60; f++) { FrameTimingManager.CaptureFrameTimings(); yield return null; }
        for (int f = 0; f < 10; f++) yield return null;
        var big = new FrameTiming[1000];
        Fill(big, -1);
        o.Write("ac2capacity", FrameTimingManager.GetLatestTimings(1000, big));
        o.Write("ac2written", Changed(big, -1));
        var limits = new uint[8];
        int[] sizes = { 1, 2, 3, 4, 31, 32, 33, 64 };
        for (int k = 0; k < sizes.Length; k++) {
            var a = new FrameTiming[sizes[k]];
            limits[k] = FrameTimingManager.GetLatestTimings((uint)sizes[k], a);
        }
        o.Write("ac2limits", limits);
        var four = new FrameTiming[4];
        Fill(four, -1);
        uint c4 = FrameTimingManager.GetLatestTimings(4, four);
        o.Write("ac2order", c4, four[0].frameStartTimestamp > four[1].frameStartTimestamp, four[1].frameStartTimestamp > four[2].frameStartTimestamp, four[2].frameStartTimestamp > four[3].frameStartTimestamp);
        var one = new FrameTiming[4];
        Fill(one, -1);
        uint c1 = FrameTimingManager.GetLatestTimings(1, one);
        o.Write("ac2one", c1, one[1].cpuFrameTime == -1);
        var again = new FrameTiming[64];
        uint g1 = FrameTimingManager.GetLatestTimings(64, again);
        uint g2 = FrameTimingManager.GetLatestTimings(64, again);
        o.Write("ac2again", g1, g2);
        // The fields of the newest frame: the scales, the sync interval, and the cpu times of a frame.
        var latest = new FrameTiming[1];
        FrameTimingManager.GetLatestTimings(1, latest);
        FrameTiming last = latest[0];
        o.Write("ac2fieldcpu", last.cpuFrameTime > 0.0);
        o.Write("ac2fieldmain", last.cpuMainThreadFrameTime >= 0.0 && last.cpuMainThreadFrameTime <= last.cpuFrameTime + 1e-6);
        o.Write("ac2fieldwait", last.cpuMainThreadPresentWaitTime);
        o.Write("ac2fieldrender", last.cpuRenderThreadFrameTime);
        o.Write("ac2fieldwidth", last.widthScale);
        o.Write("ac2fieldheight", last.heightScale);
        o.Write("ac2fieldsync", last.syncInterval);
        o.Write("ac2fieldstart", last.frameStartTimestamp > 0);
    }
}
