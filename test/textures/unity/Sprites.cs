using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Sprites {
    class Held : ScriptableObject {}
    static Texture2D Make(int w, int h) {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var c = new Color32[w * h];
        for (int i = 0; i < c.Length; i++) c[i] = new Color32((byte)(i * 3), (byte)(255 - i), 128, 255);
        t.SetPixels32(c); t.Apply();
        return t;
    }
    static void Meta(Oracle o, string key, Sprite s) {
        var v = new List<Vector2>(s.vertices); var u = new List<Vector2>(s.uv); var tri = new List<int>(); foreach (var i in s.triangles) tri.Add(i);
        o.Write(key, s.rect.x, s.rect.y, s.rect.width, s.rect.height, s.pivot, s.border, s.bounds.center, s.bounds.size, s.pixelsPerUnit,
            s.textureRect.x, s.textureRect.y, s.textureRect.width, s.textureRect.height, s.textureRectOffset, s.packed, (int)s.packingMode, (int)s.packingRotation,
            s.spriteAtlasTextureScale, s.associatedAlphaSplitTexture == null, s.GetPhysicsOutlineCount(), s.GetSecondaryTextureCount(), s.blendShapeCount);
        o.Write(key + ".mesh", v, u, tri);
    }
    static List<Vector2> Outline(Sprite s, int i) { var l = new List<Vector2>(); s.GetPhysicsOutline(i, l); return l; }

    public static IEnumerator Run(Oracle o) {
        o.Write("#spr", 0);
        var tex = Make(16, 8);
        Meta(o, "full", Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(0.5f, 0.5f), 8));
        Meta(o, "def", Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(0.5f, 0.5f)));
        Meta(o, "sub", Sprite.Create(tex, new Rect(4, 2, 8, 4), new Vector2(0, 1), 4, 1, SpriteMeshType.FullRect));
        Meta(o, "border", Sprite.Create(tex, new Rect(2, 0, 12, 8), new Vector2(0.25f, 0.75f), 100, 1, SpriteMeshType.FullRect, new Vector4(1, 2, 3, 2)));
        Meta(o, "tight", Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.Tight));
        var p = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8, 0, SpriteMeshType.FullRect, Vector4.zero, true);
        Meta(o, "phys", p);
        o.Write("phys.outline", Outline(p, 0), p.GetPhysicsOutlinePointCount(0));
        p.OverridePhysicsOutline(new List<Vector2[]> { new[] { new Vector2(-4, -4), new Vector2(4, -4), new Vector2(0, 4) }, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) } });
        o.Write("phys.override", p.GetPhysicsOutlineCount(), p.GetPhysicsOutlinePointCount(1), Outline(p, 0), Outline(p, 1));
        var g = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8, 0, SpriteMeshType.FullRect);
        g.OverrideGeometry(new[] { new Vector2(0, 0), new Vector2(8, 0), new Vector2(0, 8) }, new ushort[] { 0, 2, 1 });
        Meta(o, "geometry", g);

        var s = new GameObject("s").AddComponent<SpriteRenderer>();
        var changes = 0;
        UnityEngine.Events.UnityAction<SpriteRenderer> call = r => changes++;
        s.RegisterSpriteChangeCallback(call);
        o.Write("sprite.texture", Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(.5f, .5f)).texture == tex);
        var held = Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(.5f, .5f));
        var one = ScriptableObject.CreateInstance<Held>();
        var two = ScriptableObject.CreateInstance<Held>();
        var list = new ScriptableObject[3];
        o.Write("objects.add", held.AddScriptableObject(one), held.AddScriptableObject(two), held.AddScriptableObject(one), held.GetScriptableObjectsCount());
        var count = held.GetScriptableObjects(list);
        o.Write("objects.get", count, list[0] == one, list[1] == two, list[2] == null);
        o.Write("objects.set", held.SetScriptableObjectAt(two, 0), held.GetScriptableObjects(list), list[0] == two);
        o.Write("objects.remove", held.RemoveScriptableObjectAt(0), held.GetScriptableObjectsCount());
        var three = ScriptableObject.CreateInstance<Held>();
        o.Write("objects.new", held.SetScriptableObjectAt(three, 0), held.GetScriptableObjects(list), list[0] == three);
        o.Write("objects.end", held.SetScriptableObjectAt(one, 1), held.GetScriptableObjectsCount(), held.SetScriptableObjectAt(two, 9), held.RemoveScriptableObjectAt(9), held.GetScriptableObjectsCount());
        var small = new ScriptableObject[1];
        o.Write("objects.small", held.GetScriptableObjects(small), small[0] == three);
        o.Write("sr.defaults", s.sprite == null, s.color, (int)s.drawMode, s.size, s.flipX, s.flipY, (int)s.maskInteraction, (int)s.spriteSortPoint,
            (int)s.tileMode, s.adaptiveModeThreshold, s.sortingOrder, s.enabled, s.bounds.center, s.bounds.size);
        var full = Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(0.25f, 0.5f), 4, 0, SpriteMeshType.FullRect, new Vector4(2, 2, 2, 2));
        s.sprite = full;
        o.Write("sr.assigned", s.sprite == full, s.size, s.localBounds.center, s.localBounds.size, s.bounds.center, s.bounds.size, changes);
        s.sprite = full;
        o.Write("sr.same", changes);
        s.flipX = true; s.flipY = true;
        o.Write("sr.flip", s.localBounds.center, s.localBounds.size);
        s.flipX = false; s.flipY = false;
        s.drawMode = SpriteDrawMode.Sliced;
        o.Write("sr.sliced", s.size, s.localBounds.center, s.localBounds.size);
        s.size = new Vector2(10, 6);
        o.Write("sr.size", s.size, s.localBounds.center, s.localBounds.size);
        s.drawMode = SpriteDrawMode.Tiled;
        o.Write("sr.tiled", s.size, s.localBounds.center, s.localBounds.size);
        s.drawMode = SpriteDrawMode.Simple;
        o.Write("sr.simple", s.size, s.localBounds.center, s.localBounds.size);
        s.UnregisterSpriteChangeCallback(call);
        s.sprite = null;
        o.Write("sr.none", changes, s.sprite == null, s.size, s.localBounds.size);
        s.color = new Color(0.5f, 0.25f, 0.75f, 0.5f); s.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
        s.spriteSortPoint = SpriteSortPoint.Pivot; s.tileMode = SpriteTileMode.Adaptive; s.adaptiveModeThreshold = 0.25f; s.sortingOrder = 3;
        o.Write("sr.set", s.color, (int)s.maskInteraction, (int)s.spriteSortPoint, (int)s.tileMode, s.adaptiveModeThreshold, s.sortingOrder);
        s.size = new Vector2(-2, 3);
        o.Write("sr.negative", s.size);

        var a = new SpriteParams(full);
        var b = new SpriteParams(full, Color.red, SpriteMaskInteraction.VisibleInsideMask);
        var c = new SpriteParams(full, Color.blue);
        o.Write("params", a.sprite == full, a.color, (int)a.maskInteraction, b.color, (int)b.maskInteraction, c.color, (int)c.maskInteraction);
        yield break;
    }
}
