// The settings of RenderParams, and the draws without a renderer component.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class Submits {
    static Camera NewCamera(float size) {
        foreach (var old in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (old.name != "Oracle") Object.DestroyImmediate(old);
        var c = new GameObject("cam").AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.orthographic = true;
        c.orthographicSize = size;
        c.farClipPlane = 32;
        return c;
    }
    static Material Flat(Color color) => new Material(Shader.Find("Unlit/Color")) { color = color };
    static Material Glass(Color color) => new Material(Shader.Find("Sprites/Default")) { color = color };
    static Mesh Shape(PrimitiveType type) {
        var g = GameObject.CreatePrimitive(type);
        var mesh = g.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(g);
        return mesh;
    }
    static Mesh Triangle(float x, float y) {
        var m = new Mesh();
        m.vertices = new[] { new Vector3(x - .5f, y - .5f, 0), new Vector3(x, y + .5f, 0), new Vector3(x + .5f, y - .5f, 0) };
        m.triangles = new[] { 0, 1, 2 };
        m.uv = new[] { new Vector2(0, 0), new Vector2(.5f, 1), new Vector2(1, 0) };
        m.RecalculateNormals();
        return m;
    }
    static Matrix4x4 At(float x, float y, float z) => Matrix4x4.Translate(new Vector3(x, y, z));
    public static IEnumerator Run(Oracle o) {
        var p = new RenderParams(Flat(Color.red));
        o.Write("defaults", p.layer, p.receiveShadows, (int)p.shadowCastingMode, p.rendererPriority, p.sortingOrder, p.sortingLayerID,
            (int)p.lightProbeUsage, (int)p.reflectionProbeUsage, (int)p.motionVectorMode, p.camera == null, p.matProps == null);
        o.Write("bounds", p.worldBounds.center, p.worldBounds.size);
        o.Write("masks", (long)p.renderingLayerMask, p.rendererShaderUserValue, p.sceneCullingMask == 0, p.overrideSceneCullingMask,
            p.forceMeshLod, p.meshLodSelectionBias);

        // Shadows and culling of submitted draws.
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 20;
        QualitySettings.shadowCascades = 0;
        RenderSettings.reflectionIntensity = 0;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.2f, .2f, .2f);
        var c = NewCamera(3);
        var l = new GameObject().AddComponent<Light>();
        l.type = LightType.Directional;
        l.transform.rotation = Quaternion.Euler(0, 30, 0);
        l.intensity = .7f;
        l.shadows = LightShadows.Hard;
        l.shadowCustomResolution = 1024;
        var wall = new Material(Shader.Find("Standard")) { color = new Color(.8f, .6f, .4f) };
        wall.SetFloat("_Glossiness", 0);
        var blue = new Material(Shader.Find("Standard")) { color = new Color(.3f, .65f, .85f) };
        blue.SetFloat("_Glossiness", 0);
        var cube = Shape(PrimitiveType.Cube);
        var quad = Shape(PrimitiveType.Quad);
        var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
        back.transform.position = new Vector3(0, 0, 6);
        back.transform.localScale = Vector3.one * 5;
        back.GetComponent<MeshRenderer>().sharedMaterial = wall;
        System.Action submit = () => {
            Graphics.DrawMesh(cube, At(-1.6f, 1.2f, 4), blue, 0);
            var rp = new RenderParams(blue) { receiveShadows = true };
            Graphics.RenderMesh(rp, cube, 0, At(0, 1.2f, 4));
            rp.shadowCastingMode = ShadowCastingMode.On;
            Graphics.RenderMesh(rp, cube, 0, At(1.6f, 1.2f, 4));
            Graphics.DrawMesh(cube, At(-1.6f, -.4f, 4), blue, 0, c, 0, null, false);
            Graphics.DrawMesh(cube, At(0, -.4f, 4), blue, 0, c, 0, null, ShadowCastingMode.On, true, null, false);
            Graphics.DrawMesh(cube, new Vector3(1.6f, -.4f, 4), Quaternion.identity, blue, 0, c, 0, null, ShadowCastingMode.On, true, null, false);
            // A receiver behind a caster that ignores the shadow, and one that takes it.
            Graphics.DrawMesh(cube, At(-1.2f, -1.8f, 3.5f), blue, 0);
            Graphics.DrawMesh(quad, At(-.6f, -1.8f, 5), wall, 0, c, 0, null, false, false);
            Graphics.DrawMesh(cube, At(.6f, -1.8f, 3.5f), blue, 0);
            Graphics.DrawMesh(quad, At(1.2f, -1.8f, 5), wall, 0, c, 0, null, false, true);
            // Bounds outside the view cull the draw, though the mesh would be in it.
            var away = new RenderParams(Flat(Color.red)) { worldBounds = new Bounds(new Vector3(100, 0, 0), Vector3.one) };
            Graphics.RenderMesh(away, cube, 0, At(2.6f, 0, 4));
            var inside = new RenderParams(Flat(Color.green)) { worldBounds = new Bounds(new Vector3(-2.6f, 0, 4), Vector3.one * 2) };
            Graphics.RenderMesh(inside, cube, 0, At(-2.6f, 0, 4), At(0, 0, 0));
        };
        submit();
        o.Picture("scene72", c, 1280, 720);
        yield return null;

        // The wall is past this shadow distance, and the light takes the map size of the quality settings.
        QualitySettings.shadowDistance = 5.5f;
        QualitySettings.shadowResolution = ShadowResolution.Low;
        l.shadowCustomResolution = -1;
        submit();
        o.Picture("scene74", c, 1280, 720);
        yield return null;

        // Sorting of submitted draws, identity instances and a sprite.
        QualitySettings.shadows = ShadowQuality.Disable;
        c = NewCamera(2);
        c.transform.position = new Vector3(0, 0, -6);
        var red = Glass(new Color(1, 0, 0, .7f));
        var green = Glass(new Color(0, 1, 0, .7f));
        var square = Shape(PrimitiveType.Quad);
        var sprites = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (var y = 0; y < 4; y++) for (var x = 0; x < 4; x++) sprites.SetPixel(x, y, x < 2 ? (y < 2 ? Color.red : Color.blue) : (y < 2 ? Color.green : Color.white));
        sprites.Apply();
        var sprite = Sprite.Create(sprites, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4);
        var first = Triangle(-1.5f, -1);
        var second = Triangle(0, -1);
        System.Action more = () => {
            // Far green over near red, by sortingOrder and by rendererPriority.
            var near = new RenderParams(red);
            var far = new RenderParams(green) { sortingOrder = 1 };
            Graphics.RenderMesh(near, square, 0, At(-2.6f, 1, 0));
            Graphics.RenderMesh(far, square, 0, At(-2.3f, .8f, 1));
            var later = new RenderParams(green) { rendererPriority = 5 };
            Graphics.RenderMesh(near, square, 0, At(-.8f, 1, 0));
            Graphics.RenderMesh(later, square, 0, At(-.5f, .8f, 1));
            Graphics.RenderMesh(near, square, 0, At(1, 1, 0));
            Graphics.RenderMesh(new RenderParams(green), square, 0, At(1.3f, .8f, 1));
            Graphics.DrawMeshInstancedProcedural(first, 0, Flat(Color.yellow), new Bounds(Vector3.zero, Vector3.one * 20), 3);
            Graphics.RenderMeshPrimitives(new RenderParams(Flat(Color.cyan)) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 20) }, second, 0, 2);
            var rp = new RenderParams(new Material(Shader.Find("Sprites/Default")) { enableInstancing = true });
            var sp = new SpriteParams(sprite);
            Graphics.RenderSprite(rp, sp, 0, At(1.5f, -1, 0));
            Graphics.RenderSprite(rp, new SpriteParams(sprite, new Color(1, .5f, 1, 1)), 0, At(-2.8f, -1, 0));
            var tinted = new SpriteParams(sprite, new Color(.5f, 1, 1, 1));
            Graphics.RenderSpriteInstanced(rp, tinted, 0, new[] { At(2.8f, -1, 0), At(2.8f, .2f, 0) });
        };
        more();
        o.Picture("scene73", c, 1280, 720);
        // Submitted draws last to the end of their frame. Keep them out of the next case.
        yield return null;
    }
}
