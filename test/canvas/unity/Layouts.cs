// Forty layouts of two nested rects under a Screen Space Camera canvas at three target sizes (AC-2).
using System.Collections;
using System.Globalization;
using UnityEngine;

public static class Layouts {
    const string Table = "0,0,1,1,0.5,0.5,0,0,0,0,0,0,0,0,0,0,100,50,0,0|0,0,1,1,0.5,0.5,0,0,0,0,0.5,0.5,0.5,0.5,0.25,0.75,0,80,25,25|0,0,1,1,0.5,0.5,0,0,0,0,1,1,1,1,0.5,0,-20,10,-12.5,7.5|0,0,1,1,0.5,0.5,0,0,0,0,0,0,1,1,0.5,0.5,40,40,0,-50|0,0,1,1,0.5,0.5,0,0,0,0,0,0.5,1,0.5,0,1,-60,-40,100,0|0,0,1,1,0.5,0.5,0,0,0,0,0.5,0,0.5,1,0,0.5,0,0,5,-7|0,0,1,1,0.5,0.5,0,0,0,0,0.25,0.25,0.75,0.75,1,1,80,0,-30,15|0,0,1,1,0.5,0.5,0,0,0,0,0.1,0.2,0.9,0.8,1,0,200,120,10,20|0,0,1,1,0.5,0.5,0,0,0,0,0,0,0.5,0.5,0,0,100,50,0,0|0,0,1,1,0.5,0.5,0,0,0,0,0.5,0.5,1,1,0.25,0.75,0,80,25,25|0,0,1,1,0.5,0.5,0,0,0,0,0,0.25,0.5,0.75,0.5,0,-20,10,-12.5,7.5|0,0,1,1,0.5,0.5,0,0,0,0,0.2,0.3,0.6,0.8,0.5,0.5,40,40,0,-50|0,0,1,1,0.5,0.5,0,0,0,0,0.3,0.1,0.7,0.4,0,1,-60,-40,100,0|0,0,1,1,0.5,0.5,0,0,0,0,0,1,0,1,0,0.5,0,0,5,-7|0,0,1,1,0.5,0.5,0,0,0,0,1,0,1,0,1,1,80,0,-30,15|0,0,1,1,0.5,0.5,0,0,0,0,0,0.5,0,0.5,1,0,200,120,10,20|0,0,0,0,0,0,100,50,0,0,0,0,0,0,0,0,100,50,0,0|0,0,1,1,1,0,200,120,0,-50,0.5,0.5,0.5,0.5,0.25,0.75,0,80,25,25|0.25,0.25,0.75,0.75,1,1,80,0,-30,15,1,1,1,1,0.5,0,-20,10,-12.5,7.5|0.5,0.5,1,1,0,0.5,0,0,25,25,0,0,1,1,0.5,0.5,40,40,0,-50|0.3,0.1,0.7,0.4,0,1,-60,-40,100,0,0,0.5,1,0.5,0,1,-60,-40,100,0|0,0.5,0,0.5,0.5,0.5,40,40,10,20,0.5,0,0.5,1,0,0.5,0,0,5,-7|1,1,1,1,0.5,0,-20,10,-12.5,7.5,0.25,0.25,0.75,0.75,1,1,80,0,-30,15|0.5,0,0.5,1,0.25,0.75,0,80,5,-7,0.1,0.2,0.9,0.8,1,0,200,120,10,20|0,0,0.5,0.5,0,0,100,50,0,0,0,0,0.5,0.5,0,0,100,50,0,0|0.2,0.3,0.6,0.8,1,0,200,120,0,-50,0.5,0.5,1,1,0.25,0.75,0,80,25,25|1,0,1,0,1,1,80,0,-30,15,0,0.25,0.5,0.75,0.5,0,-20,10,-12.5,7.5|0.5,0.5,0.5,0.5,0,0.5,0,0,25,25,0.2,0.3,0.6,0.8,0.5,0.5,40,40,0,-50|0.3,0.1,0.7,0.4,0,1,-60,-40,100,0,0.3,0.1,0.7,0.4,0,1,-60,-40,100,0|0.5,0.5,0.5,0.5,0.25,0.75,200,120,25,25,0,1,0,1,0,0.5,0,0,5,-7|0.25,0.25,0.75,0.75,1,1,-20,10,-30,15,1,0,1,0,1,1,80,0,-30,15|0.2,0.3,0.6,0.8,0.5,0.5,0,0,0,-50,0,0.5,0,0.5,1,0,200,120,10,20|0,0,0,0,0,0,100,50,0,0,0,0,0,0,0,0,100,50,0,0|0.5,0,0.5,1,0,0.5,40,40,5,-7,0.5,0.5,0.5,0.5,0.25,0.75,0,80,25,25|0,0.25,0.5,0.75,0.5,0,80,0,-12.5,7.5,1,1,1,1,0.5,0,-20,10,-12.5,7.5|0,0.5,0,0.5,1,0,0,80,10,20,0,0,1,1,0.5,0.5,40,40,0,-50|0,0.5,1,0.5,0,1,-60,-40,100,0,0,0.5,1,0.5,0,1,-60,-40,100,0|0.5,0.5,1,1,0.25,0.75,200,120,25,25,0.5,0,0.5,1,0,0.5,0,0,5,-7|1,0,1,0,1,1,-20,10,-30,15,0.25,0.25,0.75,0.75,1,1,80,0,-30,15|0,0,1,1,0.5,0.5,0,0,0,-50,0.1,0.2,0.9,0.8,1,0,200,120,10,20";
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static GameObject Node(string name, Transform parent) {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        return g;
    }
    public static IEnumerator Run(Oracle o) {
        o.Write("#layouts", 0);
        int[][] sizes = { new[] { 640, 360 }, new[] { 1280, 720 }, new[] { 1920, 1080 } };
        var rows = Table.Split('|');
        foreach (var size in sizes) {
            var camGo = new GameObject("lacam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 5; cam.transform.position = new Vector3(0, 0, -10);
            var target = new RenderTexture(size[0], size[1], 24);
            cam.targetTexture = target;
            for (int i = 0; i < rows.Length; i++) {
                var parts = rows[i].Split(',');
                var canvasGo = new GameObject("canvas", typeof(RectTransform));
                var canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5;
                var p = Node("p", canvasGo.transform);
                var pr = p.GetComponent<RectTransform>();
                pr.anchorMin = new Vector2(F(parts[0]), F(parts[1])); pr.anchorMax = new Vector2(F(parts[2]), F(parts[3]));
                pr.pivot = new Vector2(F(parts[4]), F(parts[5])); pr.sizeDelta = new Vector2(F(parts[6]), F(parts[7]));
                pr.anchoredPosition = new Vector2(F(parts[8]), F(parts[9]));
                var c = Node("c", p.transform);
                var cr = c.GetComponent<RectTransform>();
                cr.anchorMin = new Vector2(F(parts[10]), F(parts[11])); cr.anchorMax = new Vector2(F(parts[12]), F(parts[13]));
                cr.pivot = new Vector2(F(parts[14]), F(parts[15])); cr.sizeDelta = new Vector2(F(parts[16]), F(parts[17]));
                cr.anchoredPosition = new Vector2(F(parts[18]), F(parts[19]));
                yield return null;
                Canvas.ForceUpdateCanvases();
                var w = new Vector3[4];
                cr.GetWorldCorners(w);
                var q = cr.rect;
                o.Write("s" + size[0] + "x" + size[1] + ".l" + i, w[0], w[1], w[2], w[3], q.x, q.y, q.width, q.height);
                Object.Destroy(canvasGo);
            }
            Object.Destroy(camGo);
            yield return null;
        }
    }
}
