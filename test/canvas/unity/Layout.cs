// Canvas and RectTransform layout in the three canvas modes, and the RectTransform setters.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Layout {
    static void Corners(Oracle o, string key, RectTransform r) {
        var w = new Vector3[4];
        r.GetWorldCorners(w);
        var l = new Vector3[4];
        r.GetLocalCorners(l);
        var q = r.rect;
        o.Write(key, q.x, q.y, q.width, q.height, r.anchorMin, r.anchorMax, r.pivot, r.sizeDelta, r.anchoredPosition, r.anchoredPosition3D,
            r.offsetMin, r.offsetMax, r.localPosition, r.position, r.localScale, r.anchoredPosition3D.z,
            w[0], w[1], w[2], w[3], l[0], l[1], l[2], l[3]);
    }
    static GameObject Node(string name, Transform parent) {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        return g;
    }
    public static IEnumerator Run(Oracle o) {
        o.Write("#layout", 0);
        o.Write("screen", Screen.width, Screen.height);
        // Screen Space Overlay.
        var overlayGo = new GameObject("overlay", typeof(RectTransform));
        var canvas = overlayGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        yield return null;
        Canvas.ForceUpdateCanvases();
        var cr = overlayGo.GetComponent<RectTransform>();
        o.Write("overlay", canvas.renderMode == RenderMode.ScreenSpaceOverlay, canvas.scaleFactor, canvas.pixelRect.x, canvas.pixelRect.y, canvas.pixelRect.width, canvas.pixelRect.height);
        Corners(o, "overlay.rect", cr);
        o.Write("overlay.canvas", canvas.isRootCanvas, canvas.rootCanvas == canvas, canvas.renderOrder, canvas.sortingOrder, canvas.targetDisplay, canvas.planeDistance,
            canvas.referencePixelsPerUnit, canvas.pixelPerfect, canvas.normalizedSortingGridSize, canvas.overridePixelPerfect, canvas.overrideSorting, (int)canvas.additionalShaderChannels,
            canvas.vertexColorAlwaysGammaSpace, canvas.useReflectionProbes, (int)Canvas.batchingInterval, canvas.cachedSortingLayerValue, canvas.sortingLayerID, canvas.sortingLayerName,
            canvas.renderingDisplaySize, canvas.worldCamera == null);
        var child = Node("child", overlayGo.transform);
        var rt = child.GetComponent<RectTransform>();
        Corners(o, "child.def", rt);
        rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 0);
        rt.pivot = new Vector2(0, 0); rt.sizeDelta = new Vector2(100, 50); rt.anchoredPosition = new Vector2(10, 20);
        yield return null;
        Corners(o, "child.a", rt);
        rt.pivot = new Vector2(0.5f, 0.5f);
        yield return null;
        Corners(o, "child.b", rt);
        rt.anchorMin = new Vector2(0.25f, 0.5f); rt.anchorMax = new Vector2(0.75f, 0.75f);
        rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(-20, 10); rt.anchoredPosition = new Vector2(5, -7);
        yield return null;
        Corners(o, "child.c", rt);
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(80, 40); rt.anchoredPosition = new Vector2(0, 0);
        yield return null;
        Corners(o, "child.d", rt);
        // offsetMin and offsetMax.
        rt.offsetMin = new Vector2(3, 4); rt.offsetMax = new Vector2(-5, -6);
        yield return null;
        Corners(o, "child.e", rt);
        rt.offsetMin = new Vector2(1, 2);
        yield return null;
        Corners(o, "child.f", rt);
        rt.offsetMax = new Vector2(7, 8);
        yield return null;
        Corners(o, "child.g", rt);
        rt.anchoredPosition3D = new Vector3(2, 3, 4);
        yield return null;
        Corners(o, "child.h", rt);
        // Stretched anchors.
        rt.anchorMin = new Vector2(0.1f, 0.2f); rt.anchorMax = new Vector2(0.9f, 0.8f); rt.pivot = new Vector2(0.25f, 0.75f);
        rt.offsetMin = new Vector2(2, 3); rt.offsetMax = new Vector2(-4, -5);
        yield return null;
        Corners(o, "child.i", rt);
        // Rotation and scale of the rect and of the parent.
        child.transform.localRotation = Quaternion.Euler(0, 0, 30);
        child.transform.localScale = new Vector3(2, 1.5f, 1);
        yield return null;
        Corners(o, "child.rot", rt);
        overlayGo.transform.localRotation = Quaternion.Euler(0, 0, 10);
        yield return null;
        Corners(o, "child.rot2", rt);
        o.Write("child.worldrect", rt.GetWorldRect().x, rt.GetWorldRect().y, rt.GetWorldRect().width, rt.GetWorldRect().height);
        overlayGo.transform.localRotation = Quaternion.identity;
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one;
        // Nested child.
        var grand = Node("grand", child.transform);
        var gr = grand.GetComponent<RectTransform>();
        gr.anchorMin = new Vector2(0.2f, 0.3f); gr.anchorMax = new Vector2(0.6f, 0.7f); gr.pivot = new Vector2(0.5f, 0.5f);
        gr.sizeDelta = new Vector2(11, 13); gr.anchoredPosition = new Vector2(-3, 5);
        yield return null;
        Corners(o, "grand", gr);
        rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 0); rt.pivot = new Vector2(0, 0);
        rt.sizeDelta = new Vector2(200, 100); rt.anchoredPosition = new Vector2(30, 40);
        yield return null;
        Corners(o, "grand.moved", gr);
        // Parent with no RectTransform.
        var plain = new GameObject("plain");
        plain.transform.localPosition = new Vector3(5, 6, 0);
        var under = Node("under", plain.transform);
        var ur = under.GetComponent<RectTransform>();
        ur.anchorMin = new Vector2(0.25f, 0.5f); ur.anchorMax = new Vector2(0.75f, 0.5f); ur.pivot = new Vector2(0, 1);
        ur.sizeDelta = new Vector2(60, 30); ur.anchoredPosition = new Vector2(4, -8);
        yield return null;
        Corners(o, "underplain", ur);
        // SetSizeWithCurrentAnchors.
        var sets = Node("sets", overlayGo.transform);
        var sr = sets.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0.2f, 0.3f); sr.anchorMax = new Vector2(0.6f, 0.8f); sr.pivot = new Vector2(0.3f, 0.4f); sr.anchoredPosition = new Vector2(7, -9);
        sr.sizeDelta = new Vector2(12, 14);
        yield return null;
        sr.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 90);
        yield return null;
        Corners(o, "sets.h", sr);
        sr.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 70);
        yield return null;
        Corners(o, "sets.v", sr);
        // SetInsetAndSizeFromParentEdge.
        var ins = Node("ins", overlayGo.transform);
        var ir = ins.GetComponent<RectTransform>();
        ir.anchorMin = new Vector2(0.2f, 0.3f); ir.anchorMax = new Vector2(0.6f, 0.8f); ir.pivot = new Vector2(0.3f, 0.4f); ir.anchoredPosition = new Vector2(7, -9);
        ir.sizeDelta = new Vector2(12, 14);
        yield return null;
        ir.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 33, 44);
        yield return null;
        Corners(o, "ins.left", ir);
        ir.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 55, 66);
        yield return null;
        Corners(o, "ins.top", ir);
        ir.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 77, 88);
        yield return null;
        Corners(o, "ins.right", ir);
        ir.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom, 99, 11);
        yield return null;
        Corners(o, "ins.bottom", ir);
        // SetAnchors, SetPivotAndAnchors.
        var an = Node("an", overlayGo.transform);
        var ar = an.GetComponent<RectTransform>();
        ar.anchorMin = new Vector2(0.2f, 0.3f); ar.anchorMax = new Vector2(0.6f, 0.8f); ar.pivot = new Vector2(0.3f, 0.4f); ar.anchoredPosition = new Vector2(7, -9);
        ar.sizeDelta = new Vector2(12, 14);
        yield return null;
        ar.SetAnchors(new Vector2(0.4f, 0.5f));
        yield return null;
        Corners(o, "an.a", ar);
        ar.SetPivotAndAnchors(new Vector2(0.7f, 0.2f));
        yield return null;
        Corners(o, "an.b", ar);
        // Local edges.
        o.Write("edges", ar.GetLocalLeft(), ar.GetLocalRight(), ar.GetLocalTop(), ar.GetLocalBottom());
        ar.SetLocalLeft(4, true);
        yield return null;
        Corners(o, "edge.left", ar);
        ar.SetLocalRight(300, false);
        yield return null;
        Corners(o, "edge.right", ar);
        ar.SetLocalTop(250, true);
        yield return null;
        Corners(o, "edge.top", ar);
        ar.SetLocalBottom(12, false);
        yield return null;
        Corners(o, "edge.bottom", ar);
        // Contains and coplanar.
        var inside = Node("inside", overlayGo.transform);
        var inr = inside.GetComponent<RectTransform>();
        inr.anchorMin = new Vector2(0, 0); inr.anchorMax = new Vector2(0, 0); inr.pivot = new Vector2(0, 0);
        inr.sizeDelta = new Vector2(100, 100); inr.anchoredPosition = new Vector2(50, 50);
        yield return null;
        o.Write("contains", ar.Contains(inr), inr.Contains(ar), ar.Contains(ar), ar.IsCoplanarWith(inr), ar.IsCoplanarWith(overlayGo.GetComponent<RectTransform>()), inr.IsCoplanarWith(inr));
        // ForceUpdateRectTransforms and drivenByObject.
        ar.ForceUpdateRectTransforms();
        o.Write("driven", ar.drivenByObject == null, ar.sendChildDimensionsChange);
        // Screen Space Camera.
        var camGo = new GameObject("cam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5; cam.transform.position = new Vector3(0, 0, -10);
        var target = new RenderTexture(640, 360, 24);
        cam.targetTexture = target;
        var camCanvasGo = new GameObject("camcanvas", typeof(RectTransform));
        camCanvasGo.transform.SetParent(null, false);
        var camCanvas = camCanvasGo.AddComponent<Canvas>();
        camCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        camCanvas.worldCamera = cam;
        camCanvas.planeDistance = 5;
        yield return null;
        Canvas.ForceUpdateCanvases();
        var ccr = camCanvasGo.GetComponent<RectTransform>();
        o.Write("camcanvas", camCanvas.scaleFactor, camCanvas.pixelRect.x, camCanvas.pixelRect.y, camCanvas.pixelRect.width, camCanvas.pixelRect.height,
            camCanvas.renderingDisplaySize, camCanvas.worldCamera == cam, camCanvas.isRootCanvas, camCanvas.planeDistance);
        Corners(o, "camcanvas.rect", ccr);
        var camChild = Node("camchild", camCanvasGo.transform);
        var ccr2 = camChild.GetComponent<RectTransform>();
        ccr2.anchorMin = new Vector2(0, 0); ccr2.anchorMax = new Vector2(0, 0); ccr2.pivot = new Vector2(0, 0);
        ccr2.sizeDelta = new Vector2(100, 50); ccr2.anchoredPosition = new Vector2(10, 20);
        yield return null;
        Corners(o, "camchild", ccr2);
        var ccw = new Vector3[4];
        ccr2.GetWorldCorners(ccw);
        o.Write("camscreen", cam.WorldToScreenPoint(ccr2.position), cam.WorldToScreenPoint(ccw[2]));
        // World Space.
        var worldGo = new GameObject("world", typeof(RectTransform));
        var worldCanvas = worldGo.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        var wcr = worldGo.GetComponent<RectTransform>();
        wcr.sizeDelta = new Vector2(800, 450);
        wcr.localPosition = new Vector3(1, 2, 3);
        wcr.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        yield return null;
        Canvas.ForceUpdateCanvases();
        o.Write("worldcanvas", worldCanvas.scaleFactor, worldCanvas.pixelRect.x, worldCanvas.pixelRect.y, worldCanvas.pixelRect.width, worldCanvas.pixelRect.height, worldCanvas.isRootCanvas, worldCanvas.renderOrder, worldCanvas.worldCamera == null);
        Corners(o, "worldcanvas.rect", wcr);
        var wchild = Node("wchild", worldGo.transform);
        var wr = wchild.GetComponent<RectTransform>();
        wr.anchorMin = new Vector2(0, 0); wr.anchorMax = new Vector2(0.5f, 0.5f); wr.pivot = new Vector2(0.5f, 0.5f);
        wr.sizeDelta = new Vector2(0, 0); wr.anchoredPosition = new Vector2(0, 0);
        yield return null;
        Corners(o, "worldchild", wr);
        // A child canvas, nested.
        var nestedGo = Node("nested", overlayGo.transform);
        var nested = nestedGo.AddComponent<Canvas>();
        nested.renderMode = RenderMode.ScreenSpaceOverlay;
        yield return null;
        Canvas.ForceUpdateCanvases();
        o.Write("nested", nested.isRootCanvas, nested.rootCanvas == canvas, nested.renderOrder, canvas.renderOrder, nested.overrideSorting, nested.sortingOrder);
        Object.Destroy(overlayGo); Object.Destroy(camGo); Object.Destroy(camCanvasGo); Object.Destroy(worldGo); Object.Destroy(plain);
        yield return null;
    }
}
