// What the particle case of the rivals draws: rivals/unity gives it `new Material(Shader.Find("Particles/Standard Unlit"))`
// and sets no rendering mode. One particle with alpha 0.25 on black shows if that mode blends.
using UnityEngine;
using System.Collections;

public static class Speed {
    public static IEnumerator Run(Oracle o) {
        var go = new GameObject("Emitter");
        var p = go.AddComponent<ParticleSystem>();
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = p.main;
        main.startLifetime = 10;
        main.startSpeed = 0;
        main.startSize = 2;
        main.startColor = new Color(1, 0.5f, 0, 0.25f);
        var emission = p.emission;
        emission.enabled = false;
        var shape = p.shape;
        shape.enabled = false;
        var material = new Material(Shader.Find("Particles/Standard Unlit")) { enableInstancing = true };
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        o.Write("material", material.GetFloat("_Mode"), material.renderQueue);
        var cam = new GameObject("Camera").AddComponent<Camera>();
        cam.transform.position = new Vector3(0, 0, -5);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        cam.orthographicSize = 2;
        p.Emit(1);
        p.Simulate(.01f, false, false, false);
        o.Picture("particle", cam, 320, 180);
        yield return null;
    }
}
