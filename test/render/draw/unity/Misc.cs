// Small members: Gizmos state, buffer names, handle comparisons and enum values.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
public static class Misc {
    public static IEnumerator Run(Oracle o) {
        o.Write("gizmos", Gizmos.color, Gizmos.matrix, Gizmos.exposure == null, Gizmos.probeSize);
        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.Translate(Vector3.one);
        o.Write("gizmosSet", Gizmos.color, Gizmos.matrix.GetColumn(3));
        o.Write("lod", Gizmos.CalculateLOD(Vector3.zero, 1f));
        var buffer = new ComputeBuffer(2, 4);
        var graphics = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 2, 4);
        buffer.name = "first";
        graphics.name = "second";
        var handle = graphics.bufferHandle;
        var same = graphics.bufferHandle;
        var other = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 2, 4);
        o.Write("handles", handle == same, handle != same, handle == other.bufferHandle, handle != other.bufferHandle);
        buffer.Release(); graphics.Release(); other.Release();
        o.Write("enums", (int)ColorSpace.Uninitialized, (int)ColorSpace.Gamma, (int)ColorSpace.Linear,
            (int)GraphicsDeviceType.Vulkan, (int)GraphicsDeviceType.WebGPU, (int)GraphicsDeviceType.OpenGLCore, (int)GraphicsDeviceType.Null);
        // Buffers on a material and a block, the hash of a material and a property that is not an integer.
        var structured = new ComputeBuffer(2, 4);
        var constant = new ComputeBuffer(4, 16, ComputeBufferType.Constant);
        var m = new Material(Shader.Find("Unlit/Color"));
        var block = new MaterialPropertyBlock();
        o.Write("noBuffers", m.HasBuffer("data"), m.HasConstantBuffer("values"), block.HasBuffer("data"), block.HasConstantBuffer("values"));
        m.SetBuffer("data", structured); m.SetConstantBuffer("values", constant, 0, 16);
        block.SetBuffer("data", structured); block.SetConstantBuffer("values", constant, 0, 16);
        o.Write("buffers", m.HasBuffer("data"), m.HasConstantBuffer("values"), block.HasBuffer("data"), block.HasConstantBuffer("values"),
            m.GetBuffer("data").value != 0);
        structured.Release(); constant.Release();
        var a = new Material(Shader.Find("Unlit/Color")) { color = Color.red };
        var b = new Material(Shader.Find("Unlit/Color")) { color = Color.red };
        var d = new Material(Shader.Find("Unlit/Color")) { color = Color.blue };
        o.Write("crc", a.ComputeCRC() == b.ComputeCRC(), a.ComputeCRC() == d.ComputeCRC());
        Shader.WarmupAllShaders();

        // A command buffer on a camera, and a camera that renders into its texture without restoring its state.
        foreach (var old in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (old.name != "Oracle") Object.DestroyImmediate(old);
        var main = new GameObject("cam").AddComponent<Camera>();
        main.clearFlags = CameraClearFlags.SolidColor;
        main.backgroundColor = Color.black;
        main.orthographic = true;
        main.orthographicSize = 1;
        var target = new RenderTexture(64, 64, 16) { filterMode = FilterMode.Point };
        var second = new GameObject("other").AddComponent<Camera>();
        second.enabled = false;
        second.clearFlags = CameraClearFlags.SolidColor;
        second.backgroundColor = Color.red;
        second.cullingMask = 0;
        second.targetTexture = target;
        second.RenderDontRestore();
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.transform.position = new Vector3(0, 0, 3);
        quad.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = target };
        var clear = new CommandBuffer { name = "clear" };
        clear.ClearRenderTarget(true, true, Color.blue);
        main.AddCommandBufferAsync(CameraEvent.BeforeForwardOpaque, clear, ComputeQueueType.Default);
        o.Picture("scene76", main, 1280, 720);
        yield break;
    }
}
