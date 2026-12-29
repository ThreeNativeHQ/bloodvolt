// The same scenes as test/textures/scenes/main.blood. A camera at the origin looks along z, 6 units high.
using System.Collections;
using UnityEngine;

public static class Pictures {
    static Texture2D Art(FilterMode filter) {
        var t = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        var c = new Color32[256];
        for (int i = 0; i < 256; i++) {
            int x = i % 16, y = i / 16;
            c[i] = new Color32((byte)(x * 16), (byte)(y * 16), (byte)((x / 4 + y / 4) % 2 * 255), (byte)(x < 3 && y < 3 ? 0 : 255));
        }
        t.SetPixels32(c); t.Apply();
        t.filterMode = filter;
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }
    static GameObject root;
    static SpriteRenderer Show(Sprite s, float x, float y, float z = 5) {
        var r = new GameObject().AddComponent<SpriteRenderer>();
        r.transform.SetParent(root.transform);
        r.transform.position = new Vector3(x, y, z);
        r.sprite = s;
        return r;
    }
    static GameObject Quad(Material m, float x, float y, float sx, float sy) {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.SetParent(root.transform);
        q.transform.position = new Vector3(x, y, 5);
        q.transform.localScale = new Vector3(sx, sy, 1);
        q.GetComponent<Renderer>().sharedMaterial = m;
        return q;
    }
    static Material Unlit(Texture t, string shader = "Unlit/Texture") {
        var m = new Material(Shader.Find(shader));
        m.mainTexture = t;
        return m;
    }
    static Camera Eye(float x, float size) {
        var c = new GameObject().AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color32(49, 77, 121, 255);
        c.transform.position = new Vector3(x, 0, 0);
        c.orthographic = true;
        c.orthographicSize = size;
        c.allowHDR = false;
        c.allowMSAA = false;
        c.enabled = false;
        return c;
    }
    public static IEnumerator Run(Oracle o) {
        var camera = Eye(0, 3);
        var art = Art(FilterMode.Point);
        var soft = Art(FilterMode.Bilinear);
        var half = new Vector2(.5f, .5f);
        var whole = new Rect(0, 0, 16, 16);
        var full = Sprite.Create(art, whole, half, 8, 0, SpriteMeshType.FullRect);
        var bordered = Sprite.Create(art, whole, half, 16, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
        var uneven = Sprite.Create(art, whole, new Vector2(.25f, .75f), 16, 0, SpriteMeshType.FullRect, new Vector4(2, 3, 5, 4));
        for (int i = 0; i < 12; i++) {
            root = new GameObject();
            Camera second = null;
            RenderTexture target = null;
            if (i == 0) {
                Show(full, 0, 0).transform.localScale = new Vector3(2, 2, 1);
                // With no SpriteMask, the first stays hidden and the second shows.
                Show(full, -3.7f, 0).maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                Show(full, 3.7f, 0).maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            }
            if (i == 1) {
                Show(full, -3, 1).transform.rotation = Quaternion.Euler(0, 0, 30);
                Show(full, 0, 1).transform.localScale = new Vector3(1.5f, .75f, 1);
                Show(full, 3, 1).flipX = true;
                Show(full, -1.5f, -1.5f).flipY = true;
                var r = Show(full, 2, -1.5f); r.flipX = true; r.flipY = true; r.transform.rotation = Quaternion.Euler(0, 0, -100);
            }
            if (i == 2) {
                var a = Show(full, -.6f, 0); a.color = new Color(1, .3f, .3f, .7f); a.sortingOrder = 2;
                var b = Show(full, .2f, .6f); b.color = new Color(.3f, 1, .3f, .7f); b.sortingOrder = 0;
                var c = Show(full, .6f, -.4f); c.color = new Color(.4f, .4f, 1, .5f); c.sortingOrder = 1;
                var d = Show(full, 3, 0); d.color = new Color(1, 1, 1, .25f);
                var e = Show(full, -3, 0); e.color = new Color(.5f, .5f, .5f, 1); e.sortingOrder = -3;
            }
            if (i == 3) {
                Show(full, 0, 0, 5);
                Show(full, .8f, .5f, 6).color = new Color(1, .4f, .4f);
                Show(full, -.8f, -.5f, 4).color = new Color(.4f, 1, .4f);
                Show(full, -.5f, .8f, 7).color = new Color(.4f, .4f, 1);
            }
            if (i == 4) {
                Show(Sprite.Create(soft, new Rect(0, 0, 8, 8), Vector2.zero, 4, 0, SpriteMeshType.FullRect), -4, -2);
                Show(Sprite.Create(soft, new Rect(8, 8, 8, 8), Vector2.one, 4, 0, SpriteMeshType.FullRect), 4, 2);
                Show(Sprite.Create(soft, new Rect(4, 4, 8, 8), half, 4, 0, SpriteMeshType.FullRect), 0, 0);
                Show(Sprite.Create(art, new Rect(8, 0, 8, 4), new Vector2(0, 1), 4), 2, -1);
            }
            if (i == 5) {
                var r = Show(bordered, -2, 0); r.drawMode = SpriteDrawMode.Sliced; r.size = new Vector2(4, 4.5f);
                var u = Show(uneven, 1.5f, 1); u.drawMode = SpriteDrawMode.Sliced; u.size = new Vector2(3, 2);
            }
            if (i == 6) {
                var r = Show(bordered, -3, 1); r.drawMode = SpriteDrawMode.Sliced; r.size = new Vector2(.375f, .25f); r.transform.localScale = new Vector3(4, 4, 1);
                var u = Show(uneven, 1, 0); u.drawMode = SpriteDrawMode.Sliced; u.size = new Vector2(4, 3); u.flipX = true;
                var v = Show(uneven, 3, -1); v.drawMode = SpriteDrawMode.Sliced; v.size = new Vector2(2, 1.5f); v.flipY = true; v.color = new Color(1, 1, 1, .5f);
            }
            if (i == 7) {
                var r = Show(bordered, -2.503f, .003f); r.drawMode = SpriteDrawMode.Tiled; r.size = new Vector2(3.75f, 4.3f);
                var u = Show(full, 2.503f, .003f); u.drawMode = SpriteDrawMode.Tiled; u.size = new Vector2(4.5f, 3.2f);
            }
            if (i == 8) {
                var r = Show(bordered, -2.5f, 0); r.drawMode = SpriteDrawMode.Tiled; r.tileMode = SpriteTileMode.Adaptive; r.size = new Vector2(3.8f, 4.3f);
                var u = Show(full, 2.5f, 0); u.drawMode = SpriteDrawMode.Tiled; u.tileMode = SpriteTileMode.Adaptive; u.adaptiveModeThreshold = .2f; u.size = new Vector2(4.5f, 3.2f);
            }
            if (i == 9) {
                var tint = new Material(Shader.Find("Sprites/Default"));
                tint.color = new Color(1, .6f, .2f, .8f);
                Show(full, -3, 0).sharedMaterial = tint;
                Show(full, -2, -1).sortingOrder = -1;
                Quad(Unlit(soft), .5f, .5f, 2, 2);
                Quad(Unlit(art, "Unlit/Transparent"), 3, -.5f, 2.5f, 2.5f);
            }
            if (i == 10 || i == 11) {
                second = Eye(100, 2);
                if (i == 10) {
                    target = new RenderTexture(256, 256, 24);
                    Show(full, 100, 0);
                    Show(full, 101, 1).color = new Color(.3f, 1, 1, .6f);
                } else {
                    target = RenderTexture.GetTemporary(64, 32, 16);
                    target.filterMode = FilterMode.Point;
                    Show(full, 99, 0);
                    Show(uneven, 102, 0);
                }
                second.targetTexture = target;
                var m = Unlit(target);
                Quad(m, -2.5f, 0, 3, 3);
                var q = Quad(m, 1.5f, .5f, 4, 2);
                q.transform.rotation = Quaternion.Euler(0, 0, 20);
                if (i == 11) Show(full, 0, -1, 4).color = new Color(1, 1, 1, .7f);
                second.Render();
            }
            yield return null;
            o.Picture("scene" + i, camera, 1280, 720);
            Object.DestroyImmediate(root);
            if (second != null) { second.targetTexture = null; Object.DestroyImmediate(second.gameObject); }
            if (i == 10) target.Release();
            if (i == 11) RenderTexture.ReleaseTemporary(target);
        }
        // ReadPixels of a part of a render texture into a part of a texture.
        root = new GameObject();
        var eye = Eye(100, 2);
        var drawn = new RenderTexture(256, 256, 24);
        eye.targetTexture = drawn;
        Show(full, 100, 0);
        Show(full, 101, 1).color = new Color(.3f, 1, 1, .6f);
        var copy = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        eye.Render();
        RenderTexture.active = drawn;
        copy.ReadPixels(new Rect(32, 64, 192, 160), 48, 16);
        copy.Apply();
        RenderTexture.active = null;
        Quad(Unlit(copy), -1, 0, 4, 4);
        yield return null;
        o.Picture("scene12", camera, 1280, 720);
        Object.DestroyImmediate(root);
        eye.targetTexture = null;
        Object.DestroyImmediate(eye.gameObject);
        drawn.Release();
        Object.DestroyImmediate(camera.gameObject);
    }
}
