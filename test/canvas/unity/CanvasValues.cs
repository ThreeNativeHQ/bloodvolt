// Canvas, CanvasGroup, CanvasRenderer and RectTransformUtility values, and the render order of canvases.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public static class CanvasValues {
    static GameObject Make(string name, RenderMode mode, Camera cam, Transform parent) {
        var g = new GameObject(name, typeof(RectTransform));
        if (parent != null) g.transform.SetParent(parent, false);
        var c = g.AddComponent<Canvas>();
        c.renderMode = mode;
        if (cam != null) c.worldCamera = cam;
        return g;
    }
    static GameObject Node(string name, Transform parent) {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        return g;
    }
    static void Corners(Oracle o, string key, RectTransform r) {
        var w = new Vector3[4];
        r.GetWorldCorners(w);
        o.Write(key, w[0], w[1], w[2], w[3]);
    }
    static int willCount, preCount;
    static void OnWill() { willCount++; }
    static void OnPre() { preCount++; }
    static int rebuildCount;
    static void OnRebuild() { rebuildCount++; }
    static void OnTextureRebuilt(Font f) { }
    static void OnReapply(RectTransform r) { }

    public static IEnumerator Run(Oracle o) {
        o.Write("#canvasvalues", 0);
        var camGo = new GameObject("vcam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5; cam.transform.position = new Vector3(0, 0, -10);
        cam.targetTexture = new RenderTexture(640, 360, 24);

        // renderOrder of the canvases of each mode.
        var a = Make("a", RenderMode.ScreenSpaceOverlay, null, null);
        var b = Make("b", RenderMode.ScreenSpaceOverlay, null, null);
        var c = Make("c", RenderMode.ScreenSpaceOverlay, null, null);
        var d = Make("d", RenderMode.ScreenSpaceOverlay, null, null);
        a.GetComponent<Canvas>().sortingOrder = 0;
        b.GetComponent<Canvas>().sortingOrder = 5;
        c.GetComponent<Canvas>().sortingOrder = -1;
        d.GetComponent<Canvas>().sortingOrder = 5;
        yield return null;
        Canvas.ForceUpdateCanvases();
        o.Write("order1", a.GetComponent<Canvas>().renderOrder, b.GetComponent<Canvas>().renderOrder, c.GetComponent<Canvas>().renderOrder, d.GetComponent<Canvas>().renderOrder);
        var n1 = Make("n1", RenderMode.ScreenSpaceOverlay, null, a.transform);
        var n2 = Make("n2", RenderMode.ScreenSpaceOverlay, null, b.transform);
        n2.GetComponent<Canvas>().overrideSorting = true; n2.GetComponent<Canvas>().sortingOrder = 2;
        var w1 = Make("w1", RenderMode.WorldSpace, null, null);
        var w2 = Make("w2", RenderMode.WorldSpace, null, null);
        var cc1 = Make("cc1", RenderMode.ScreenSpaceCamera, cam, null);
        var cc2 = Make("cc2", RenderMode.ScreenSpaceCamera, cam, null);
        yield return null;
        Canvas.ForceUpdateCanvases();
        o.Write("order2", a.GetComponent<Canvas>().renderOrder, b.GetComponent<Canvas>().renderOrder, c.GetComponent<Canvas>().renderOrder, d.GetComponent<Canvas>().renderOrder,
            n1.GetComponent<Canvas>().renderOrder, n2.GetComponent<Canvas>().renderOrder, w1.GetComponent<Canvas>().renderOrder, w2.GetComponent<Canvas>().renderOrder,
            cc1.GetComponent<Canvas>().renderOrder, cc2.GetComponent<Canvas>().renderOrder);
        var na = n1.GetComponent<Canvas>();
        o.Write("nested2", na.isRootCanvas, na.rootCanvas == a.GetComponent<Canvas>(), na.rootCanvas == n1.GetComponent<Canvas>(), na.renderMode == RenderMode.ScreenSpaceOverlay, na.overrideSorting);
        // A nested canvas with no mode or camera of its own takes the mode and camera of its root.
        var ncRoot = Make("ncroot", RenderMode.ScreenSpaceCamera, cam, null);
        var ncGo = new GameObject("nestedcam", typeof(RectTransform));
        ncGo.transform.SetParent(ncRoot.transform, false);
        var nc = ncGo.AddComponent<Canvas>();
        yield return null;
        Canvas.ForceUpdateCanvases();
        o.Write("nested.cam", (int)nc.renderMode, nc.renderMode == RenderMode.ScreenSpaceCamera, nc.worldCamera == cam, nc.worldCamera == null, nc.isRootCanvas);
        Object.Destroy(ncGo);
        Object.Destroy(ncRoot);
        yield return null;
        // renderingDisplaySize and pixelRect of the three modes.
        var ov = a.GetComponent<Canvas>();
        var pr = ov.pixelRect; var dr = ov.renderingDisplaySize;
        var wpr = w1.GetComponent<Canvas>().pixelRect; var wdr = w1.GetComponent<Canvas>().renderingDisplaySize;
        var cpr = cc1.GetComponent<Canvas>().pixelRect; var cdr = cc1.GetComponent<Canvas>().renderingDisplaySize;
        o.Write("display", pr.x, pr.y, pr.width, pr.height, dr, wpr.x, wpr.y, wpr.width, wpr.height, wdr, cpr.x, cpr.y, cpr.width, cpr.height, cdr);

        // Canvas properties: set, then read back after a frame.
        ov.sortingOrder = 7;
        ov.sortingLayerName = "Default";
        ov.overrideSorting = true;
        ov.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal;
        ov.targetDisplay = 0;
        ov.referencePixelsPerUnit = 200;
        ov.pixelPerfect = true;
        ov.normalizedSortingGridSize = 0.25f;
        ov.planeDistance = 42;
        ov.overridePixelPerfect = true;
        ov.vertexColorAlwaysGammaSpace = true;
        ov.useReflectionProbes = true;
        ov.updateRectTransformForStandalone = StandaloneRenderResize.Disabled;
        yield return null;
        Canvas.ForceUpdateCanvases();
        o.Write("canvasprops", ov.sortingOrder, ov.sortingLayerID, ov.sortingLayerName, ov.overrideSorting, (int)ov.additionalShaderChannels, ov.targetDisplay,
            ov.referencePixelsPerUnit, ov.pixelPerfect, ov.normalizedSortingGridSize, ov.planeDistance, ov.overridePixelPerfect, ov.vertexColorAlwaysGammaSpace,
            ov.useReflectionProbes, (int)ov.updateRectTransformForStandalone, ov.cachedSortingLayerValue, ov.isRootCanvas, ov.renderMode == RenderMode.ScreenSpaceOverlay);
        Canvas.batchingInterval = Canvas.BatchingInterval.AlwaysUpdate;
        o.Write("batching", (int)Canvas.batchingInterval);
        Canvas.batchingInterval = Canvas.BatchingInterval.GatedByRendering;
        o.Write("batching2", (int)Canvas.batchingInterval);
        // The canvas events.
        willCount = 0; preCount = 0;
        Canvas.willRenderCanvases += OnWill;
        Canvas.preWillRenderCanvases += OnPre;
        yield return null;
        yield return null;
        Canvas.willRenderCanvases -= OnWill;
        Canvas.preWillRenderCanvases -= OnPre;
        o.Write("canvasevents", willCount > 0, preCount > 0);
        // The canvas events run every frame while a canvas exists, also when nothing changed.
        willCount = 0; preCount = 0;
        Canvas.willRenderCanvases += OnWill;
        Canvas.preWillRenderCanvases += OnPre;
        Canvas.ForceUpdateCanvases();
        yield return null;
        willCount = 0; preCount = 0;
        for (int k = 0; k < 5; k++) yield return null;
        Canvas.willRenderCanvases -= OnWill;
        Canvas.preWillRenderCanvases -= OnPre;
        o.Write("events.still", willCount, preCount);
        // Materials of the canvas.
        var dm = Canvas.GetDefaultCanvasMaterial();
        var em = Canvas.GetETC1SupportedCanvasMaterial();
        o.Write("canvasmaterials", dm != null, em != null);

        // CanvasGroup.
        var gg = Node("group", a.transform);
        var group = gg.AddComponent<CanvasGroup>();
        o.Write("group.def", group.alpha, group.interactable, group.blocksRaycasts, group.ignoreParentGroups, group.IsRaycastLocationValid(new Vector2(5, 5), null));
        group.alpha = 0.25f; group.interactable = false; group.blocksRaycasts = false; group.ignoreParentGroups = true;
        o.Write("group.set", group.alpha, group.interactable, group.blocksRaycasts, group.ignoreParentGroups, group.IsRaycastLocationValid(new Vector2(5, 5), null), group.IsRaycastLocationValid(new Vector2(-5, 5), null));

        // CanvasRenderer.
        var rg = Node("cr", a.transform);
        var cr = rg.AddComponent<CanvasRenderer>();
        o.Write("cr.def", cr.GetColor(), cr.GetAlpha(), cr.GetInheritedAlpha(), cr.cull, cr.cullTransparentMesh, cr.hasPopInstruction, cr.materialCount, cr.popMaterialCount,
            cr.hasRectClipping, cr.clippingSoftness, cr.absoluteDepth, cr.relativeDepth, cr.hasMoved, cr.GetMesh() == null, cr.GetMaterial() == null, cr.GetMaterial(0) == null);
        cr.SetColor(new Color(0.2f, 0.4f, 0.6f, 0.8f));
        cr.SetAlpha(0.5f);
        o.Write("cr.color", cr.GetColor(), cr.GetAlpha(), cr.GetInheritedAlpha());
        cr.cull = true; cr.cullTransparentMesh = true; cr.hasPopInstruction = true; cr.materialCount = 2; cr.popMaterialCount = 1; cr.clippingSoftness = new Vector2(0.5f, 1.5f);
        var mat = new Material(Shader.Find("Sprites/Default"));
        cr.SetMaterial(mat, 0);
        cr.SetMaterial(mat, 1);
        cr.SetPopMaterial(mat, 0);
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        cr.SetTexture(tex);
        cr.SetAlphaTexture(tex);
        var mesh = new Mesh();
        mesh.SetVertices(new List<Vector3> { new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(0, 10, 0) });
        mesh.SetTriangles(new[] { 0, 1, 2 }, 0);
        cr.SetMesh(mesh);
        cr.EnableRectClipping(new Rect(1, 2, 3, 4));
        o.Write("cr.set", cr.cull, cr.cullTransparentMesh, cr.hasPopInstruction, cr.materialCount, cr.popMaterialCount, cr.clippingSoftness,
            cr.GetMaterial(0) != null, cr.GetMaterial(0) == mat, cr.GetMaterial(1) == mat, cr.GetPopMaterial(0) == mat, cr.GetMesh() != null,
            cr.GetMesh() != null ? cr.GetMesh().vertexCount : -1, cr.hasRectClipping);
        cr.DisableRectClipping();
        o.Write("cr.unclip", cr.hasRectClipping);
        cr.SetSecondaryTextureCount(2);
        cr.SetSecondaryTexture(0, "_Tex0", tex);
        cr.SetSecondaryTexture(1, "_Tex1", tex);
        o.Write("cr.secondary", cr.GetSecondaryTextureCount(), cr.GetSecondaryTextureName(0), cr.GetSecondaryTextureName(1), cr.GetSecondaryTexture(0) == tex, cr.GetSecondaryTexture(1) == tex);
        cr.SetSecondaryTextureCount(0);
        o.Write("cr.secondary0", cr.GetSecondaryTextureCount());
        cr.Clear();
        o.Write("cr.clear", cr.GetMesh() == null);
#if UNITY_EDITOR
        rebuildCount = 0;
        CanvasRenderer.onRequestRebuild += OnRebuild;
        CanvasRenderer.onRequestRebuild -= OnRebuild;
        o.Write("cr.rebuild", rebuildCount);
#endif

        // UI vertex streams.
        var verts = new List<UIVertex>();
        for (int i = 0; i < 4; i++) verts.Add(new UIVertex {
            position = new Vector3(i, i * 2, 0), color = new Color32((byte)(i * 10), 20, 30, 255),
            uv0 = new Vector4(i * 0.25f, 0.5f, 0.75f, 1), uv1 = new Vector4(1, 2, 3, 4), uv2 = new Vector4(5, 6, 7, 8), uv3 = new Vector4(9, 10, 11, 12),
            normal = new Vector3(0, 0, -1), tangent = new Vector4(1, 0, 0, -1), prevPosition = new Vector4(i, 0, 0, 1) });
        var positions = new List<Vector3>(); var colors = new List<Color32>(); var uv0 = new List<Vector4>(); var uv1 = new List<Vector4>();
        var uv2 = new List<Vector4>(); var uv3 = new List<Vector4>(); var normals = new List<Vector3>(); var tangents = new List<Vector4>();
        var prevs = new List<Vector4>(); var indices = new List<int>();
        CanvasRenderer.SplitUIVertexStreams(verts, positions, colors, uv0, uv1, uv2, uv3, normals, tangents, prevs, indices);
        o.Write("ui.split", positions.Count, colors.Count, uv0.Count, uv1.Count, normals.Count, tangents.Count, indices.Count,
            positions.Count > 0 ? positions[0] : Vector3.zero, colors.Count > 0 ? colors[0] : default(Color32), uv0.Count > 0 ? uv0[0] : Vector4.zero,
            uv1.Count > 0 ? uv1[0] : Vector4.zero, normals.Count > 0 ? normals[0] : Vector3.zero, tangents.Count > 0 ? tangents[0] : Vector4.zero,
            indices.Count > 0 ? indices[0] : -1, indices.Count > 1 ? indices[1] : -1, indices.Count > 2 ? indices[2] : -1);
        var back = new List<UIVertex>();
        CanvasRenderer.CreateUIVertexStream(back, positions, colors, uv0, uv1, uv2, uv3, normals, tangents, prevs, indices);
        o.Write("ui.back", back.Count, back.Count > 0 ? back[0].position : Vector3.zero, back.Count > 0 ? back[0].color : default(Color32),
            back.Count > 0 ? back[0].uv0 : Vector4.zero, back.Count > 0 ? back[0].uv1 : Vector4.zero, back.Count > 0 ? back[0].normal : Vector3.zero,
            back.Count > 0 ? back[0].tangent : Vector4.zero, back.Count > 3 ? back[3].position : Vector3.zero, back.Count > 3 ? back[3].uv0 : Vector4.zero,
            back.Count > 3 ? back[3].uv2 : Vector4.zero, back.Count > 3 ? back[3].prevPosition : Vector4.zero);
        var back2 = new List<UIVertex>();
        CanvasRenderer.AddUIVertexStream(back2, positions, colors, uv0, uv1, normals, tangents);
        o.Write("ui.back7", back2.Count, back2.Count > 0 ? back2[0].position : Vector3.zero, back2.Count > 0 ? back2[0].color : default(Color32),
            back2.Count > 0 ? back2[0].uv0 : Vector4.zero, back2.Count > 0 ? back2[0].uv1 : Vector4.zero, back2.Count > 0 ? back2[0].normal : Vector3.zero,
            back2.Count > 0 ? back2[0].tangent : Vector4.zero);

        // RectTransformUtility on an overlay canvas.
        var og = Make("uioverlay", RenderMode.ScreenSpaceOverlay, null, null);
        var orc = og.GetComponent<RectTransform>();
        yield return null;
        Canvas.ForceUpdateCanvases();
        var ur = Node("ur", og.transform).GetComponent<RectTransform>();
        ur.anchorMin = new Vector2(0, 0); ur.anchorMax = new Vector2(0, 0); ur.pivot = new Vector2(0, 0);
        ur.sizeDelta = new Vector2(200, 100); ur.anchoredPosition = new Vector2(50, 60);
        yield return null;
        Vector2 lp = Vector2.zero; Vector3 wp = Vector3.zero;
        var ok1 = RectTransformUtility.ScreenPointToLocalPointInRectangle(ur, new Vector2(120, 90), null, out lp);
        var ok2 = RectTransformUtility.ScreenPointToWorldPointInRectangle(ur, new Vector2(120, 90), null, out wp);
        var sr1 = RectTransformUtility.GetScreenRect(ur); var par1 = RectTransformUtility.PixelAdjustRect(ur, og.GetComponent<Canvas>());
        var ray0 = RectTransformUtility.ScreenPointToRay(null, new Vector2(120, 90));
        o.Write("rtu.overlay", ok1, lp, ok2, wp, RectTransformUtility.WorldToScreenPoint(null, new Vector3(120, 90, 0)),
            RectTransformUtility.RectangleContainsScreenPoint(ur, new Vector2(120, 90)), RectTransformUtility.RectangleContainsScreenPoint(ur, new Vector2(10, 10)),
            RectTransformUtility.RectangleContainsScreenPoint(ur, new Vector2(120, 90), null), RectTransformUtility.RectangleContainsScreenPoint(ur, new Vector2(120, 90), null, new Vector4(0.25f, 0.25f, 0.25f, 0.25f)),
            new Vector4(sr1.x, sr1.y, sr1.width, sr1.height), RectTransformUtility.PixelAdjustPoint(new Vector2(120, 90), ur.transform, og.GetComponent<Canvas>()),
            new Vector4(par1.x, par1.y, par1.width, par1.height), ray0.origin, ray0.direction);
        // FlipLayoutOnAxis and FlipLayoutAxes.
        var f1 = Node("flip1", og.transform).GetComponent<RectTransform>();
        f1.anchorMin = new Vector2(0.2f, 0.3f); f1.anchorMax = new Vector2(0.6f, 0.8f); f1.pivot = new Vector2(0.3f, 0.4f); f1.anchoredPosition = new Vector2(7, -9); f1.sizeDelta = new Vector2(12, 14);
        yield return null;
        RectTransformUtility.FlipLayoutOnAxis(f1, 0, false, false);
        yield return null;
        o.Write("flip.x", f1.anchorMin, f1.anchorMax, f1.pivot, f1.anchoredPosition, f1.sizeDelta);
        RectTransformUtility.FlipLayoutOnAxis(f1, 1, true, false);
        yield return null;
        o.Write("flip.y", f1.anchorMin, f1.anchorMax, f1.pivot, f1.anchoredPosition, f1.sizeDelta);
        RectTransformUtility.FlipLayoutAxes(f1, false, false);
        yield return null;
        o.Write("flip.axes", f1.anchorMin, f1.anchorMax, f1.pivot, f1.anchoredPosition, f1.sizeDelta);
        // CalculateRelativeRectTransformBounds.
        var rb = Node("rb", og.transform).GetComponent<RectTransform>();
        rb.anchorMin = new Vector2(0, 0); rb.anchorMax = new Vector2(0, 0); rb.pivot = new Vector2(0.5f, 0.5f); rb.sizeDelta = new Vector2(100, 50); rb.anchoredPosition = new Vector2(100, 100);
        var rc = Node("rc", rb.transform).GetComponent<RectTransform>();
        rc.anchorMin = new Vector2(0, 0); rc.anchorMax = new Vector2(0, 0); rc.pivot = new Vector2(0, 0); rc.sizeDelta = new Vector2(40, 20); rc.anchoredPosition = new Vector2(10, 5);
        yield return null;
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(og.transform, rc.transform);
        var bounds2 = RectTransformUtility.CalculateRelativeRectTransformBounds(og.transform);
        o.Write("rtu.bounds", bounds.center, bounds.size, bounds2.center, bounds2.size);

        // RectTransformUtility on a Screen Space Camera canvas with a target texture.
        var cg = Make("uicam", RenderMode.ScreenSpaceCamera, cam, null);
        yield return null;
        Canvas.ForceUpdateCanvases();
        var cr2 = Node("cr2", cg.transform).GetComponent<RectTransform>();
        cr2.anchorMin = new Vector2(0, 0); cr2.anchorMax = new Vector2(0, 0); cr2.pivot = new Vector2(0, 0);
        cr2.sizeDelta = new Vector2(100, 50); cr2.anchoredPosition = new Vector2(10, 20);
        yield return null;
        Canvas.ForceUpdateCanvases();
        var ok3 = RectTransformUtility.ScreenPointToLocalPointInRectangle(cr2, new Vector2(60, 50), cam, out lp);
        var ok4 = RectTransformUtility.ScreenPointToWorldPointInRectangle(cr2, new Vector2(60, 50), cam, out wp);
        var sr2 = RectTransformUtility.GetScreenRect(cr2, cam); var sr3 = RectTransformUtility.GetScreenRect(cr2);
        var par2 = RectTransformUtility.PixelAdjustRect(cr2, cg.GetComponent<Canvas>()); var ray1 = RectTransformUtility.ScreenPointToRay(cam, new Vector2(60, 50));
        o.Write("rtu.camera", ok3, lp, ok4, wp, RectTransformUtility.WorldToScreenPoint(cam, wp),
            RectTransformUtility.RectangleContainsScreenPoint(cr2, new Vector2(60, 50), cam), RectTransformUtility.RectangleContainsScreenPoint(cr2, new Vector2(5, 5), cam),
            new Vector4(sr2.x, sr2.y, sr2.width, sr2.height), new Vector4(sr3.x, sr3.y, sr3.width, sr3.height),
            ray1.origin, ray1.direction,
            RectTransformUtility.PixelAdjustPoint(new Vector2(60, 50), cr2.transform, cg.GetComponent<Canvas>()), new Vector4(par2.x, par2.y, par2.width, par2.height));

        // SetPivotWithCounterAdjust.
        var sp = Node("sp", og.transform).GetComponent<RectTransform>();
        sp.anchorMin = new Vector2(0.2f, 0.3f); sp.anchorMax = new Vector2(0.6f, 0.8f); sp.pivot = new Vector2(0.3f, 0.4f); sp.anchoredPosition = new Vector2(7, -9); sp.sizeDelta = new Vector2(12, 14);
        var spc = Node("spc", sp.transform).GetComponent<RectTransform>();
        spc.anchorMin = new Vector2(0.2f, 0.3f); spc.anchorMax = new Vector2(0.4f, 0.6f); spc.pivot = new Vector2(0.5f, 0.5f); spc.anchoredPosition = new Vector2(2, 3); spc.sizeDelta = new Vector2(5, 6);
        yield return null;
        Corners(o, "sp.before", sp);
        Corners(o, "sp.child.before", spc);
        sp.SetPivotWithCounterAdjust(new Vector2(0.7f, 0.2f), false);
        yield return null;
        o.Write("sp.after", sp.pivot, sp.anchoredPosition, sp.sizeDelta);
        Corners(o, "sp.moved", sp);
        Corners(o, "sp.child.moved", spc);
        sp.SetPivotWithCounterAdjust(new Vector2(0.1f, 0.9f), true);
        yield return null;
        o.Write("sp.after2", sp.pivot, sp.anchoredPosition, sp.sizeDelta);
        Corners(o, "sp.moved2", sp);
        Corners(o, "sp.child.moved2", spc);

        // FitInsideCoplanarRectTransform and TryFitInsideCoplanarRectTransform.
        var target = Node("target", og.transform).GetComponent<RectTransform>();
        target.anchorMin = new Vector2(0, 0); target.anchorMax = new Vector2(0, 0); target.pivot = new Vector2(0, 0); target.sizeDelta = new Vector2(100, 80); target.anchoredPosition = new Vector2(100, 100);
        var fit = Node("fit", og.transform).GetComponent<RectTransform>();
        fit.anchorMin = new Vector2(0, 0); fit.anchorMax = new Vector2(0, 0); fit.pivot = new Vector2(0, 0); fit.sizeDelta = new Vector2(30, 20); fit.anchoredPosition = new Vector2(0, 0);
        yield return null;
        var fitResult = fit.TryFitInsideCoplanarRectTransform(target, false);
        yield return null;
        o.Write("fit1", (int)fitResult, fit.anchoredPosition);
        Corners(o, "fit1.corners", fit);
        fit.anchoredPosition = new Vector2(150, 150);
        yield return null;
        var fitResult2 = fit.TryFitInsideCoplanarRectTransform(target, true);
        yield return null;
        o.Write("fit2", (int)fitResult2, fit.anchoredPosition);
        fit.anchoredPosition = new Vector2(120, 110);
        yield return null;
        var fitResult3 = fit.TryFitInsideCoplanarRectTransform(target, false);
        o.Write("fit3", (int)fitResult3, fit.anchoredPosition);
        fit.sizeDelta = new Vector2(200, 20); fit.anchoredPosition = new Vector2(0, 0);
        yield return null;
        var fitResult4 = fit.TryFitInsideCoplanarRectTransform(target, false);
        yield return null;
        o.Write("fit4", (int)fitResult4, fit.sizeDelta, fit.anchoredPosition);
        fit.sizeDelta = new Vector2(30, 20); fit.anchoredPosition = new Vector2(0, 0);
        fit.localRotation = Quaternion.Euler(0, 0, 45);
        yield return null;
        var fitResult5 = fit.TryFitInsideCoplanarRectTransform(target, false);
        o.Write("fit5", (int)fitResult5);
        fit.localRotation = Quaternion.Euler(0, 90, 0);
        yield return null;
        var fitResult6 = fit.TryFitInsideCoplanarRectTransform(target, false);
        o.Write("fit6", (int)fitResult6);
        fit.localRotation = Quaternion.identity;
        target.sizeDelta = new Vector2(0, 0);
        yield return null;
        var fitResult7 = fit.TryFitInsideCoplanarRectTransform(target, false);
        o.Write("fit7", (int)fitResult7);
        target.sizeDelta = new Vector2(100, 80);
        fit.sizeDelta = new Vector2(300, 20); fit.anchoredPosition = new Vector2(0, 0);
        yield return null;
        var fitResult8 = fit.FitInsideCoplanarRectTransform(target, true);
        yield return null;
        o.Write("fit8", (int)fitResult8, fit.sizeDelta, fit.anchoredPosition);
        fit.sizeDelta = new Vector2(300, 20); fit.anchoredPosition = new Vector2(0, 0);
        yield return null;
        var fitResult9 = fit.FitInsideCoplanarRectTransform(target, false);
        o.Write("fit9", (int)fitResult9, fit.sizeDelta, fit.anchoredPosition);
        fit.anchoredPosition = new Vector2(150, 150); fit.sizeDelta = new Vector2(30, 20);
        yield return null;
        var fitResult10 = fit.FitInsideCoplanarRectTransform(target, false);
        yield return null;
        o.Write("fit10", (int)fitResult10, fit.anchoredPosition);
        // drivenByObject, sendChildDimensionsChange and reapplyDrivenProperties.
        o.Write("drivenprops", fit.drivenByObject == null, fit.sendChildDimensionsChange);
        fit.sendChildDimensionsChange = false;
        o.Write("drivenprops2", fit.sendChildDimensionsChange);
        RectTransform.reapplyDrivenProperties += OnReapply;
        RectTransform.reapplyDrivenProperties -= OnReapply;
        o.Write("drivenprops3", true);
        // GetWorldRect.
        var gw = fit.GetWorldRect();
        o.Write("worldrect", gw.x, gw.y, gw.width, gw.height);

        // UISystemProfilerApi.
        UISystemProfilerApi.BeginSample(UISystemProfilerApi.SampleType.Layout);
        UISystemProfilerApi.EndSample(UISystemProfilerApi.SampleType.Layout);
        UISystemProfilerApi.AddMarker("probe", null);
        o.Write("profiler", true);

        Object.Destroy(camGo);
        foreach (var g in new[] { a, b, c, d, w1, w2, cc1, cc2, og, cg }) if (g != null) Object.Destroy(g);
        yield return null;
    }
}
