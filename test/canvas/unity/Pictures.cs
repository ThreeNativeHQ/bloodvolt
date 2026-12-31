// The same scenes as test/canvas/scenes/main.blood: canvases drawn through CanvasRenderer meshes, no text.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Pictures {
    static Vector2 V(float x, float y) { return new Vector2(x, y); }
    static Color Tint(float r, float g, float b, float a = 1) { return new Color(r, g, b, a); }
    static Color32 C32(int r, int g, int b, int a = 255) { return new Color32((byte)r, (byte)g, (byte)b, (byte)a); }
    static RenderTexture Target() {
        // A depth-stencil target: SpriteMask needs the 8 stencil bits.
        var desc = new RenderTextureDescriptor(1280, 720, RenderTextureFormat.ARGB32, 24);
        desc.graphicsFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB;
        desc.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.D24_UNorm_S8_UInt;
        var rt = new RenderTexture(desc);
        rt.Create();
        return rt;
    }
    static Camera Eye() {
        var c = new GameObject().AddComponent<Camera>();
        c.transform.position = new Vector3(0, 0, -10);
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color32(49, 77, 121, 255);
        c.orthographic = true;
        c.orthographicSize = 5;
        c.allowHDR = false;
        c.allowMSAA = false;
        c.targetTexture = Target();
        return c;
    }
    static Material Mat() { return new Material(Shader.Find("Sprites/Default")); }
    static Material MatUI() { return new Material(Shader.Find("UI/Default")); }
    static GameObject Canvas(RenderMode mode, Camera cam) {
        var g = new GameObject("canvas", typeof(RectTransform));
        var c = g.AddComponent<Canvas>();
        c.renderMode = mode;
        if (cam != null) c.worldCamera = cam;
        return g;
    }
    static Mesh QuadMesh(float w, float h, Color32 c) {
        var m = new Mesh();
        m.SetVertices(new List<Vector3> { new Vector3(-w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(w / 2, -h / 2, 0) });
        m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        m.SetUVs(0, new List<Vector2> { V(0, 0), V(0, 1), V(1, 1), V(1, 0) });
        m.SetColors(new List<Color32> { c, c, c, c });
        return m;
    }
    static GameObject Piece(Transform parent, float x, float y, float w, float h, Color32 c, Material material) {
        var g = new GameObject("q", typeof(RectTransform));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = V(0, 0); rt.anchorMax = V(0, 0); rt.pivot = V(.5f, .5f);
        rt.sizeDelta = V(w, h); rt.anchoredPosition = V(x, y);
        var cr = g.AddComponent<CanvasRenderer>();
        cr.materialCount = 1;
        cr.SetMesh(QuadMesh(w, h, c));
        cr.SetMaterial(material, 0);
        return g;
    }
    static GameObject Full(Transform parent, Color32 c, Material material) {
        var g = new GameObject("full", typeof(RectTransform));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = V(0, 0); rt.anchorMax = V(1, 1); rt.pivot = V(.5f, .5f);
        rt.sizeDelta = V(0, 0); rt.anchoredPosition = V(0, 0);
        var cr = g.AddComponent<CanvasRenderer>();
        cr.materialCount = 1;
        var m = new Mesh();
        m.SetVertices(new List<Vector3> { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) });
        m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        m.SetUVs(0, new List<Vector2> { V(0, 0), V(0, 1), V(1, 1), V(1, 0) });
        m.SetColors(new List<Color32> { c, c, c, c });
        cr.SetMesh(m);
        cr.SetMaterial(material, 0);
        return g;
    }
    static Texture2D Art() {
        var t = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        var c = new Color32[256];
        for (int i = 0; i < 256; i++) {
            int x = i % 16, y = i / 16;
            c[i] = new Color32((byte)(x * 16), (byte)(y * 16), (byte)((x / 4 + y / 4) % 2 * 255), (byte)(x < 3 && y < 3 ? 0 : 255));
        }
        t.SetPixels32(c); t.Apply();
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }
    static Sprite Solid(Color32 c) {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.SetPixels32(new[] { c, c, c, c }); t.Apply();
        t.filterMode = FilterMode.Point;
        return Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(.5f, .5f), 2f);
    }
    static Sprite MaskShape() {
        // 8x8: center 4x4 opaque, ring alpha 100/255, outside transparent.
        var t = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var c = new Color32[64];
        for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) {
            bool inner = x >= 2 && x < 6 && y >= 2 && y < 6;
            bool ring = x >= 1 && x < 7 && y >= 1 && y < 7;
            c[y * 8 + x] = new Color32(255, 255, 255, (byte)(inner ? 255 : ring ? 100 : 0));
        }
        t.SetPixels32(c); t.Apply();
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(t, new Rect(0, 0, 8, 8), new Vector2(.5f, .5f), 4f);
    }
    static SpriteRenderer SpriteAt(Transform parent, Sprite sprite, float x, float y) {
        var g = new GameObject("sprite");
        if (parent != null) g.transform.SetParent(parent, false);
        g.transform.position = new Vector3(x, y, 0);
        var r = g.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        return r;
    }
    static GameObject Group(Transform parent, int order) {
        var g = new GameObject("group");
        if (parent != null) g.transform.SetParent(parent);
        var sg = g.AddComponent<UnityEngine.Rendering.SortingGroup>();
        sg.sortingOrder = order;
        return g;
    }
    static GameObject root;
    public static IEnumerator Run(Oracle o) {
        for (int i = 0; i < 29; i++) {
            root = new GameObject();
            var cam = Eye();
            var white = Mat();
            Camera camB = null;
            if (i == 0) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                Piece(c.transform, 200, 360, 200, 200, C32(230, 60, 60), white);
                Piece(c.transform, 640, 360, 200, 200, C32(60, 200, 90), white);
                Piece(c.transform, 1080, 360, 200, 200, C32(70, 90, 230), white);
            }
            if (i == 1) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var a = Piece(c.transform, 40, 40, 180, 120, C32(240, 200, 60), white);
                var art = a.GetComponent<RectTransform>();
                art.anchorMin = V(0, 0); art.anchorMax = V(0, 0); art.pivot = V(0, 0); art.anchoredPosition = V(40, 40);
                var b = Piece(c.transform, 1240, 680, 180, 120, C32(220, 80, 200), white);
                var brt = b.GetComponent<RectTransform>();
                brt.anchorMin = V(1, 1); brt.anchorMax = V(1, 1); brt.pivot = V(1, 1); brt.anchoredPosition = V(-40, -40);
                var r = Piece(c.transform, 640, 360, 260, 140, C32(80, 220, 220), white);
                r.transform.localRotation = Quaternion.Euler(0, 0, 30);
                var s = Piece(c.transform, 320, 360, 120, 80, C32(255, 140, 60), white);
                s.transform.localScale = new Vector3(1.5f, 2, 1);
            }
            if (i == 2) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var holder = new GameObject("group", typeof(RectTransform));
                holder.transform.SetParent(c.transform, false);
                var hrt = holder.GetComponent<RectTransform>();
                hrt.anchorMin = V(0, 0); hrt.anchorMax = V(1, 1); hrt.sizeDelta = V(0, 0); hrt.anchoredPosition = V(0, 0);
                var grp = holder.AddComponent<CanvasGroup>();
                grp.alpha = .5f;
                Piece(holder.transform, 400, 360, 320, 320, C32(240, 80, 80), white);
                Piece(holder.transform, 640, 360, 320, 320, C32(80, 240, 80), white);
                var half = Piece(c.transform, 900, 360, 320, 320, C32(80, 80, 240), white);
                half.AddComponent<CanvasGroup>().alpha = .5f;
            }
            if (i == 3) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var low = Piece(c.transform, 560, 360, 400, 300, C32(250, 160, 40), white);
                low.GetComponent<CanvasRenderer>().SetColor(Tint(1, .4f, .2f, .6f));
                var high = Piece(c.transform, 700, 300, 400, 300, C32(40, 200, 230), white);
                high.GetComponent<CanvasRenderer>().SetColor(Tint(.3f, .8f, 1, .7f));
            }
            if (i == 4) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var tex = Art();
                var q = Piece(c.transform, 640, 360, 500, 500, C32(255, 255, 255), white);
                var cr = q.GetComponent<CanvasRenderer>();
                cr.SetTexture(tex);
                cr.SetColor(Tint(.8f, 1, .6f, 1));
                var q2 = Piece(c.transform, 200, 150, 160, 160, C32(255, 255, 255), white);
                q2.GetComponent<CanvasRenderer>().SetTexture(tex);
            }
            if (i == 5) {
                var c = Canvas(RenderMode.WorldSpace, null);
                c.transform.SetParent(root.transform);
                var rt = c.GetComponent<RectTransform>();
                rt.sizeDelta = V(400, 300);
                c.transform.localPosition = new Vector3(0, 0, 0);
                c.transform.localRotation = Quaternion.Euler(0, 0, 20);
                c.transform.localScale = new Vector3(.01f, .01f, .01f);
                Piece(c.transform, 80, 80, 120, 100, C32(230, 80, 180), white);
                Piece(c.transform, 300, 200, 150, 120, C32(90, 230, 200), white);
                Piece(c.transform, 200, 150, 80, 80, C32(250, 250, 80), white);
            }
            if (i == 6) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                Full(c.transform, C32(40, 50, 70), white);
                Piece(c.transform, 400, 480, 200, 200, C32(250, 90, 90), white);
                Piece(c.transform, 880, 240, 200, 200, C32(90, 250, 140), white);
            }
            if (i == 7) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var g = new GameObject("grad", typeof(RectTransform));
                var rt = g.GetComponent<RectTransform>();
                rt.SetParent(c.transform, false);
                rt.anchorMin = V(0, 0); rt.anchorMax = V(0, 0); rt.pivot = V(.5f, .5f);
                rt.sizeDelta = V(500, 400); rt.anchoredPosition = V(640, 360);
                var m = new Mesh();
                m.SetVertices(new List<Vector3> { new Vector3(-250, -200, 0), new Vector3(-250, 200, 0), new Vector3(250, 200, 0), new Vector3(250, -200, 0) });
                m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                m.SetUVs(0, new List<Vector2> { V(0, 0), V(0, 1), V(1, 1), V(1, 0) });
                m.SetColors(new List<Color32> { C32(255, 0, 0), C32(0, 255, 0), C32(0, 0, 255), C32(255, 255, 255) });
                var cr = g.AddComponent<CanvasRenderer>();
                cr.materialCount = 1;
                cr.SetMesh(m);
                var tinted = Mat();
                tinted.color = Tint(.8f, .8f, .8f, 1);
                cr.SetMaterial(tinted, 0);
            }
            if (i == 8) {
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                Piece(c.transform, 640, 360, 400, 300, C32(200, 120, 60), white);
                var t = Art();
                var q = Piece(c.transform, 300, 200, 200, 200, C32(255, 255, 255), white);
                q.GetComponent<CanvasRenderer>().SetTexture(t);
            }
            if (i == 9) {
                // Hard rect clipping, in canvas space.
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var a = Piece(c.transform, 640, 360, 900, 500, C32(220, 90, 60), MatUI());
                a.GetComponent<CanvasRenderer>().EnableRectClipping(new Rect(-200, -120, 400, 240));
                var b = Piece(c.transform, 200, 150, 150, 120, C32(60, 200, 220), white);
            }
            if (i == 10) {
                // Soft clip edges.
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var a = Piece(c.transform, 640, 360, 900, 500, C32(220, 90, 60), MatUI());
                var cr = a.GetComponent<CanvasRenderer>();
                cr.EnableRectClipping(new Rect(-200, -120, 400, 240));
                cr.clippingSoftness = new Vector2(60, 40);
                var b = Piece(c.transform, 200, 150, 150, 120, C32(60, 200, 220), white);
            }
            if (i == 11 || i == 12) {
                // Two cameras and layers: a ScreenSpaceCamera canvas shows only in its own camera, a world
                // canvas only in cameras whose culling mask has its layer.
                camB = Eye();
                camB.backgroundColor = new Color32(110, 40, 40, 255);
                camB.cullingMask = 1 << 5;
                cam.cullingMask = ~(1 << 5);
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                Piece(c.transform, 400, 360, 400, 400, C32(230, 80, 80), white);
                var w = Canvas(RenderMode.WorldSpace, null);
                w.layer = 5;
                w.transform.SetParent(root.transform);
                var wrt = w.GetComponent<RectTransform>();
                wrt.sizeDelta = V(400, 300);
                w.transform.localPosition = new Vector3(0, 0, 0);
                w.transform.localScale = new Vector3(.02f, .02f, .02f);
                Piece(w.transform, 200, 150, 400, 300, C32(60, 200, 90), white);
                var sp = SpriteAt(null, Solid(C32(240, 220, 70)), -0.55f, 0);
                sp.transform.SetParent(root.transform);
                sp.transform.position = new Vector3(-0.55f, 0, 0);
            }
            if (i == 13) {
                // renderMode from overlay to world between frames.
                var c = Canvas(RenderMode.ScreenSpaceOverlay, null);
                c.transform.SetParent(root.transform);
                Piece(c.transform, 200, 150, 300, 200, C32(230, 80, 180), white);
                yield return null;
                yield return null;
                c.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                c.GetComponent<RectTransform>().sizeDelta = V(400, 300);
                c.transform.localPosition = new Vector3(0, 0, 0);
                c.transform.localRotation = Quaternion.Euler(0, 0, 20);
                c.transform.localScale = new Vector3(.01f, .01f, .01f);
            }
            if (i == 15) {
                // A Material changed after the first build: its colour and its main texture, and another material.
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var mat = Mat();
                mat.color = Tint(1, .2f, .2f, 1);
                var a = Piece(c.transform, 400, 360, 400, 400, C32(255, 255, 255), mat);
                var mat2 = Mat();
                var b = Piece(c.transform, 900, 360, 300, 300, C32(255, 255, 255), mat2);
                b.GetComponent<CanvasRenderer>().SetTexture(Art());
                yield return null;
                yield return null;
                mat.color = Tint(.2f, .7f, 1, 1);
                mat.mainTexture = Art();
                mat2.color = Tint(.4f, 1, .4f, 1);
                var m3 = Mat();
                m3.color = Tint(1, 1, .2f, 1);
                b.GetComponent<CanvasRenderer>().SetMaterial(m3, 0);
            }
            if (i == 16) {
                // SortingGroup: the group order puts its sprites above a sprite of a lower order.
                var group = new GameObject("group");
                group.transform.SetParent(root.transform);
                var sg = group.AddComponent<UnityEngine.Rendering.SortingGroup>();
                sg.sortingOrder = 5;
                var a = SpriteAt(group.transform, Solid(C32(230, 60, 60)), -.5f, 0);
                a.sortingOrder = 0;
                var b = SpriteAt(group.transform, Solid(C32(60, 200, 90)), .2f, 0);
                b.sortingOrder = 1;
                var outside = SpriteAt(root.transform, Solid(C32(60, 90, 230)), 0, -.1f);
                outside.sortingOrder = 3;
            }
            if (i == 17) {
                // SpriteMask: a solid mask shape masks both inside and outside sprites; one outside the mask hides.
                var mask = new GameObject("mask");
                mask.transform.SetParent(root.transform);
                mask.transform.position = new Vector3(0, 0, 0);
                mask.transform.localScale = new Vector3(2, 2, 1);
                var sm = mask.AddComponent<SpriteMask>();
                sm.sprite = Solid(C32(255, 255, 255));
                var red = SpriteAt(root.transform, Solid(C32(230, 60, 60)), 0, 0);
                red.transform.localScale = new Vector3(4, 4, 1);
                red.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                red.sortingOrder = 0;
                var blue = SpriteAt(root.transform, Solid(C32(60, 90, 230)), 0, 0);
                blue.transform.localScale = new Vector3(4, 4, 1);
                blue.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
                blue.sortingOrder = 0;
                var green = SpriteAt(root.transform, Solid(C32(60, 220, 90)), 3.2f, -2.2f);
                green.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                green.sortingOrder = 0;
                var yellow = SpriteAt(root.transform, Solid(C32(250, 230, 70)), 1.2f, .3f);
                yellow.transform.localScale = new Vector3(2.2f, 2.2f, 1);
                yellow.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                yellow.sortingOrder = 2;
            }
            if (i == 19) {
                // SpriteMask alpha cutoff on a shape: the 100/255 ring is cut, the opaque center is kept.
                var mask = new GameObject("mask");
                mask.transform.SetParent(root.transform);
                mask.transform.position = new Vector3(0, 0, 0);
                mask.transform.localScale = new Vector3(1.4f, 1.4f, 1);
                var sm = mask.AddComponent<SpriteMask>();
                sm.sprite = MaskShape();
                sm.alphaCutoff = .6f;
                var red = SpriteAt(root.transform, Solid(C32(230, 60, 60)), 0, 0);
                red.transform.localScale = new Vector3(4, 4, 1);
                red.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                red.sortingOrder = 0;
                var blue = SpriteAt(root.transform, Solid(C32(60, 90, 230)), 0, 0);
                blue.transform.localScale = new Vector3(4, 4, 1);
                blue.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
                blue.sortingOrder = 0;
                var green = SpriteAt(root.transform, Solid(C32(60, 220, 90)), 3.2f, -2.2f);
                green.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                green.sortingOrder = 0;
                var yellow = SpriteAt(root.transform, Solid(C32(250, 230, 70)), 1.2f, .3f);
                yellow.transform.localScale = new Vector3(1.5f, 1.5f, 1);
                yellow.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                yellow.sortingOrder = 2;
            }
            if (i == 20) {
                // Custom range back 0, front 1: order 1 is masked; order 0 at the back and order 2 above the front are not.
                var mask = new GameObject("mask");
                mask.transform.SetParent(root.transform);
                mask.transform.position = new Vector3(0, 0, 0);
                mask.transform.localScale = new Vector3(2, 2, 1);
                var sm = mask.AddComponent<SpriteMask>();
                sm.sprite = Solid(C32(255, 255, 255));
                sm.isCustomRangeActive = true;
                sm.backSortingOrder = 0;
                sm.frontSortingOrder = 1;
                var red = SpriteAt(root.transform, Solid(C32(230, 60, 60)), 0, 0);
                red.transform.localScale = new Vector3(4, 4, 1);
                red.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                red.sortingOrder = 0;
                var blue = SpriteAt(root.transform, Solid(C32(60, 90, 230)), 0, 0);
                blue.transform.localScale = new Vector3(4, 4, 1);
                blue.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
                blue.sortingOrder = 0;
                var yellow = SpriteAt(root.transform, Solid(C32(250, 230, 70)), 1.2f, .3f);
                yellow.transform.localScale = new Vector3(2.2f, 2.2f, 1);
                yellow.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                yellow.sortingOrder = 1;
                var magenta = SpriteAt(root.transform, Solid(C32(230, 60, 230)), 0, 0);
                magenta.transform.localScale = new Vector3(1.5f, 1.5f, 1);
                magenta.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                magenta.sortingOrder = 2;
            }
            if (i == 21) {
                // A world canvas sits between sprites by sorting order: order 0 below, order 1 the canvas, order 2 above.
                var c = Canvas(RenderMode.WorldSpace, null);
                c.transform.SetParent(root.transform);
                var rt = c.GetComponent<RectTransform>();
                rt.sizeDelta = V(400, 300);
                c.transform.localPosition = new Vector3(0, 0, 0);
                c.transform.localScale = new Vector3(.01f, .01f, .01f);
                c.GetComponent<Canvas>().sortingOrder = 1;
                Piece(c.transform, 200, 150, 200, 200, C32(60, 220, 90), white);
                var red = SpriteAt(root.transform, Solid(C32(230, 60, 60)), 0, 0);
                red.transform.localScale = new Vector3(4, 4, 1);
                red.sortingOrder = 0;
                var yellow = SpriteAt(root.transform, Solid(C32(250, 230, 70)), 0, 0);
                yellow.transform.localScale = new Vector3(1.2f, 1.2f, 1);
                yellow.sortingOrder = 2;
            }
            if (i == 22) {
                // A nested canvas without overrideSorting is part of its root (order 99 is ignored); one with it is sorted by order.
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                Piece(c.transform, 640, 360, 300, 300, C32(230, 60, 60), white);
                GameObject Nested(float order, bool over) {
                    var n = new GameObject("nested", typeof(RectTransform));
                    n.transform.SetParent(c.transform, false);
                    var nrt = n.GetComponent<RectTransform>();
                    nrt.anchorMin = V(0, 0); nrt.anchorMax = V(1, 1); nrt.sizeDelta = V(0, 0); nrt.anchoredPosition = V(0, 0);
                    var nc = n.AddComponent<Canvas>();
                    nc.renderMode = RenderMode.ScreenSpaceCamera; nc.worldCamera = cam;
                    nc.overrideSorting = over; nc.sortingOrder = (int)order;
                    return n;
                }
                var n1 = Nested(99, false);
                Piece(n1.transform, 640, 360, 200, 200, C32(220, 80, 200), white);
                var n2 = Nested(-1, true);
                Piece(n2.transform, 640, 360, 360, 360, C32(60, 90, 230), white);
                var n3 = Nested(10, true);
                Piece(n3.transform, 640, 360, 160, 160, C32(250, 230, 70), white);
            }
            if (i == 23) {
                // A group sorts as one unit: a member of order 10 does not lift the group over an outside sprite of order 5.
                var g = Group(root.transform, 0);
                var a = SpriteAt(g.transform, Solid(C32(230, 60, 60)), -1, 0);
                a.transform.localScale = new Vector3(4, 4, 1);
                a.sortingOrder = 10;
                var outside = SpriteAt(root.transform, Solid(C32(60, 90, 230)), 0, 0);
                outside.transform.localScale = new Vector3(4, 4, 1);
                outside.sortingOrder = 5;
            }
            if (i == 24) {
                // Two groups overlap with mixed member orders: the group order decides between groups, the member order inside.
                var ga = Group(root.transform, 0);
                var ar = SpriteAt(ga.transform, Solid(C32(230, 60, 60)), -1.4f, 0);
                ar.transform.localScale = new Vector3(3, 3, 1);
                ar.sortingOrder = 10;
                var ag = SpriteAt(ga.transform, Solid(C32(60, 220, 90)), -.6f, .6f);
                ag.transform.localScale = new Vector3(2, 2, 1);
                ag.sortingOrder = -5;
                var gb = Group(root.transform, 1);
                var bb = SpriteAt(gb.transform, Solid(C32(60, 90, 230)), 0, 0);
                bb.transform.localScale = new Vector3(3, 3, 1);
                bb.sortingOrder = -3;
                var by = SpriteAt(gb.transform, Solid(C32(250, 230, 70)), 1.2f, .4f);
                by.transform.localScale = new Vector3(2, 2, 1);
                by.sortingOrder = 7;
            }
            if (i == 25 || i == 26) {
                // Nested group: scene 25 has the default sortAtRoot, scene 26 the other value.
                var p = Group(root.transform, 1);
                var red = SpriteAt(p.transform, Solid(C32(230, 60, 60)), -.8f, 0);
                red.transform.localScale = new Vector3(3, 3, 1);
                red.sortingOrder = 0;
                var cg = Group(p.transform, 5);
                if (i == 26) {
                    var csg = cg.GetComponent<UnityEngine.Rendering.SortingGroup>();
                    csg.sortAtRoot = !csg.sortAtRoot;
                }
                var blue = SpriteAt(cg.transform, Solid(C32(60, 90, 230)), 0, 0);
                blue.transform.localScale = new Vector3(3, 3, 1);
                blue.sortingOrder = 0;
                var yellow = SpriteAt(root.transform, Solid(C32(250, 230, 70)), .8f, 0);
                yellow.transform.localScale = new Vector3(2, 2, 1);
                yellow.sortingOrder = 3;
            }
            if (i == 27) {
                // A nested canvas under a CanvasGroup 0.5 keeps the camera mode of its root and the group alpha.
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                var holder = new GameObject("group", typeof(RectTransform));
                holder.transform.SetParent(c.transform, false);
                var hrt = holder.GetComponent<RectTransform>();
                hrt.anchorMin = V(0, 0); hrt.anchorMax = V(1, 1); hrt.sizeDelta = V(0, 0); hrt.anchoredPosition = V(0, 0);
                holder.AddComponent<CanvasGroup>().alpha = .5f;
                Piece(holder.transform, 640, 360, 400, 300, C32(230, 60, 60), white);
                var n = new GameObject("nested", typeof(RectTransform));
                n.transform.SetParent(holder.transform, false);
                var nrt = n.GetComponent<RectTransform>();
                nrt.anchorMin = V(0, 0); nrt.anchorMax = V(1, 1); nrt.sizeDelta = V(0, 0); nrt.anchoredPosition = V(0, 0);
                var nc = n.AddComponent<Canvas>();
                nc.overrideSorting = true; nc.sortingOrder = 10;
                Piece(n.transform, 640, 360, 240, 240, C32(60, 90, 230), white);
            }
            if (i == 28) {
                // Two groups of the same order at different depths: the group depth is compared before the members.
                var ga = Group(root.transform, 0);
                ga.transform.position = new Vector3(0, 0, 1);
                var red = SpriteAt(ga.transform, Solid(C32(230, 60, 60)), 0, 0);
                red.transform.localScale = new Vector3(4, 4, 1);
                red.transform.localPosition = new Vector3(0, 0, -2);
                var gb = Group(root.transform, 0);
                gb.transform.position = new Vector3(0, 0, 0);
                var blue = SpriteAt(gb.transform, Solid(C32(60, 90, 230)), 0, 0);
                blue.transform.localScale = new Vector3(4, 4, 1);
            }
            if (i == 18) {
                // A ScreenSpaceCamera canvas follows its camera when it moves and zooms.
                var c = Canvas(RenderMode.ScreenSpaceCamera, cam);
                c.transform.SetParent(root.transform);
                Piece(c.transform, 400, 360, 300, 200, C32(230, 80, 80), white);
                Piece(c.transform, 900, 200, 200, 200, C32(60, 200, 90), white);
                var sp = SpriteAt(root.transform, Solid(C32(250, 220, 60)), 1.5f, .5f);
                sp.transform.localScale = new Vector3(1.5f, 1.5f, 1);
                yield return null;
                yield return null;
                cam.transform.position = new Vector3(1.5f, .7f, -10);
                cam.orthographicSize = 4;
            }
            // The player loop draws the canvases into the camera's target texture; Camera.Render does not.
            yield return null;
            yield return null;
            yield return null;
            if (i < 8) o.Grab("scene" + i, cam.targetTexture, 1280, 720);
            else if (i > 8 && i != 14) {
                if (i == 12) o.Grab("scene" + i, camB.targetTexture, 1280, 720);
                else o.Grab("scene" + i, cam.targetTexture, 1280, 720);
            }
            Object.DestroyImmediate(root);
            var target = cam.targetTexture;
            cam.targetTexture = null;
            Object.DestroyImmediate(cam.gameObject);
            if (target != null) target.Release();
            if (camB != null) {
                var targetB = camB.targetTexture;
                camB.targetTexture = null;
                Object.DestroyImmediate(camB.gameObject);
                if (targetB != null) targetB.Release();
            }
        }
    }
}
