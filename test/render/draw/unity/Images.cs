// A compute kernel that reads a texture and writes one, with a keyword, a constant buffer and a global texture.
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
public static class Images {
    static RenderTexture Target() {
        var t = new RenderTexture(8, 8, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { enableRandomWrite = true, filterMode = FilterMode.Point };
        t.Create();
        return t;
    }
    static void Show(int place, Texture texture) {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.position = new Vector3(-1.35f + .9f * (place % 4), .45f - .9f * (place / 4), 3);
        q.transform.localScale = new Vector3(.8f, .8f, 1);
        q.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = texture };
    }
    public static IEnumerator Run(Oracle o) {
        foreach (var old in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (old.name != "Oracle") Object.DestroyImmediate(old);
        var c = new GameObject("cam").AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.orthographic = true;
        c.orthographicSize = 1;
        var four = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        four.SetPixels(new[] { Color.red, Color.green, Color.blue, Color.white });
        four.Apply();
        var shader = Resources.Load<ComputeShader>("Paint");
        var k = shader.FindKernel("Paint");
        var tint = new ComputeBuffer(1, 256, ComputeBufferType.Constant);
        var data = new Vector4[16];
        data[0] = new Vector4(1, 1, 1, 1);
        tint.SetData(data);
        shader.SetConstantBuffer("Tint", tint, 0, 16);
        shader.SetVector("gain", new Vector4(1, 1, 1, 1));
        var extra = new ComputeBuffer(1, 16);
        extra.SetData(new[] { new Vector4(1, 1, 1, 1) });
        shader.SetBuffer(k, "extra", extra);

        o.Write("keywordsBefore", shader.IsKeywordEnabled("SWAP_ON"), shader.shaderKeywords.Length, shader.enabledKeywords.Length,
            shader.keywordSpace.keywordNames);
        var plain = Target();
        shader.SetTexture(k, "source", four);
        shader.SetTexture(k, "result", plain);
        shader.Dispatch(k, 1, 1, 1);
        Show(0, plain);

        var swapped = Target();
        shader.EnableKeyword("SWAP_ON");
        o.Write("keywordsOn", shader.IsKeywordEnabled("SWAP_ON"), shader.shaderKeywords, shader.enabledKeywords.Select(w => w.name).ToArray());
        shader.SetTexture(k, "result", swapped);
        shader.Dispatch(k, 1, 1, 1);
        Show(1, swapped);
        shader.DisableKeyword("SWAP_ON");
        o.Write("keywordsOff", shader.IsKeywordEnabled("SWAP_ON"), shader.shaderKeywords.Length);

        // The kernel reads a render texture, and the constant buffer changes the color.
        var again = Target();
        data[0] = new Vector4(1, 0.5f, 1, 1);
        tint.SetData(data);
        shader.SetTexture(k, "source", swapped);
        shader.SetTexture(k, "result", again);
        shader.Dispatch(k, 1, 1, 1);
        Show(2, again);

        var global = Target();
        data[0] = new Vector4(1, 1, 1, 1);
        tint.SetData(data);
        Shader.SetGlobalTexture("shared", four);
        shader.SetTextureFromGlobal(k, "source", "shared");
        shader.SetTexture(k, "result", global);
        var keyword = shader.keywordSpace.FindKeyword("SWAP_ON");
        shader.SetKeyword(keyword, true);
        o.Write("keywordSet", shader.IsKeywordEnabled(keyword));
        shader.EnableKeyword(keyword);
        shader.DisableKeyword(keyword);
        shader.Dispatch(k, 1, 1, 1);
        Show(3, global);
        // A second shader takes the buffers and the texture of their names from the globals.
        var fresh = Object.Instantiate(shader);
        var half = new ComputeBuffer(1, 16);
        half.SetData(new[] { new Vector4(1, 1, 0, 1) });
        var second = new ComputeBuffer(1, 256, ComputeBufferType.Constant);
        data[0] = new Vector4(1, 0, 1, 1);
        second.SetData(data);
        Shader.SetGlobalBuffer("extra", half);
        Shader.SetGlobalConstantBuffer("Tint", second, 0, 16);
        Shader.SetGlobalTexture("source", four);
        var named = Target();
        fresh.SetVector("gain", new Vector4(1, 1, 1, 1));
        fresh.SetTexture(k, "result", named);
        fresh.Dispatch(k, 1, 1, 1);
        Show(4, named);
        o.Picture("scene75", c, 1280, 720);
        tint.Release(); extra.Release(); half.Release(); second.Release();
        yield break;
    }
}
