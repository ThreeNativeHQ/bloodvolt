using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class Commands {
    public static IEnumerator Run(Oracle o) {
        var c = new GameObject().AddComponent<Camera>();
        c.enabled = false;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        const CameraEvent evt = CameraEvent.AfterEverything;
        using var red = new CommandBuffer { name="red" };
        using var blue = new CommandBuffer { name="blue" };
        red.ClearRenderTarget(false, true, Color.red);
        blue.ClearRenderTarget(false, true, Color.blue);
        c.AddCommandBuffer(evt, red);
        c.AddCommandBuffer(evt, blue);
        var list = c.GetCommandBuffers(evt);
        o.Write("order", list.Length, list[0].name == red.name, list[1].name == blue.name);
        o.Picture("both", c);
        c.RemoveCommandBuffer(evt, blue);
        o.Picture("one", c);
        c.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, blue);
        c.RemoveCommandBuffers(evt);
        o.Write("removed", c.GetCommandBuffers(evt).Length,
            c.GetCommandBuffers(CameraEvent.BeforeForwardOpaque).Length);
        o.Picture("early", c);
        c.RemoveAllCommandBuffers();
        o.Picture("empty", c);
        yield break;
    }
}
