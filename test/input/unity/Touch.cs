// tools/oracle/run test/input/unity test/golden/input   Touches through Input.SimulateTouch, which only the Editor has.
// The values hold the sent events too, so test/input.mjs sends the same ones. Each row is one frame.
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class Touches {
    public static IEnumerator Run(Oracle o) {
        var send = typeof(Input).GetMethod("SimulateTouch", BindingFlags.NonPublic | BindingFlags.Static);
        // frame, finger, TouchPhase, x, y. Moved 1, Began 0, Ended 3, Canceled 4.
        var events = new[] {
            new[] { 0, 0, 0, 100, 100 }, new[] { 3, 0, 1, 130, 90 }, new[] { 4, 0, 1, 140, 90 }, new[] { 4, 0, 1, 150, 95 },
            new[] { 5, 1, 0, 300, 200 }, new[] { 6, 0, 3, 150, 95 }, new[] { 8, 1, 4, 300, 200 },
            new[] { 10, 0, 0, 100, 100 }, new[] { 11, 0, 3, 100, 100 }, new[] { 12, 0, 0, 101, 100 }, new[] { 13, 0, 3, 101, 100 },
            new[] { 15, 0, 0, 50, 60 }, new[] { 15, 0, 3, 52, 60 },
        };
        var rows = new List<float[]>();
        for (var f = 0; f < 20; f++) {
            foreach (var e in events)
                if (e[0] == f) send.Invoke(null, new object[] { new Touch { fingerId = e[1], phase = (TouchPhase)e[2], position = new Vector2(e[3], e[4]) } });
            yield return null;
            var row = new List<float> { Input.touchCount };
            for (var i = 0; i < Input.touchCount; i++) {
                var t = Input.GetTouch(i);
                row.AddRange(new float[] { t.fingerId, (int)t.phase, t.position.x, t.position.y, t.deltaPosition.x, t.deltaPosition.y, (int)t.type });
            }
            row.AddRange(new float[] { Input.touches.Length, Input.GetMouseButton(0) ? 1 : 0, Input.GetMouseButtonDown(0) ? 1 : 0, Input.GetMouseButtonUp(0) ? 1 : 0,
                Input.mousePosition.x, Input.mousePosition.y, Input.anyKey ? 1 : 0, Input.anyKeyDown ? 1 : 0, Input.GetAxis("Mouse X") });
            rows.Add(row.ToArray());
        }
        o.Write("events", events);
        o.Write("rows", rows);
    }
}
