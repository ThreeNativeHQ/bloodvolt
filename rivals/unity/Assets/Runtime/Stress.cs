// The stress scene of ThreeBlood (.tools/threeblood/examples/stress) in Unity: the same seeded layout, motion,
// camera path, colors and shadow cascades. That scene has right-handed axes; X is negated here, as the glTF
// importer does with the meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public static class Stress {
    const float World = 180, Town = 45;
    static uint state = 4242;

    static float Next() {
        state = unchecked(state * 1664525 + 1013904223);
        return (float)(state / 4294967296.0);
    }

    static void Expect(uint at) {
        if (state != at) throw new Exception("The layout differs: random state " + state + ", not " + at);
    }

    static Vector2 Spot(bool avoidTown) {
        while (true) {
            var x = (Next() * 2 - 1) * World;
            var z = (Next() * 2 - 1) * World;
            if (!avoidTown || Mathf.Abs(x) > Town || Mathf.Abs(z) > Town) return new Vector2(x, z);
        }
    }

    static Material Look(int hex, float roughness) =>
        Look((Color)new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255), roughness);

    static Material Look(Color color, float roughness) {
        var material = new Material(Resources.Load<Material>("cube")) { color = color };
        material.SetFloat("_Glossiness", 1 - roughness);
        material.SetFloat("_Metallic", 0);
        return material;
    }

    // HSL of a color in linear space, as Color.setHSL of the source scene.
    static Color Hsl(float h, float s, float l) {
        var p = l <= 0.5f ? l * (1 + s) : l + s - l * s;
        var q = 2 * l - p;
        float Channel(float t) {
            t = Mathf.Repeat(t, 1);
            if (t < 1f / 6) return q + (p - q) * 6 * t;
            if (t < 0.5f) return p;
            return t < 2f / 3 ? q + (p - q) * 6 * (2f / 3 - t) : q;
        }
        return new Color(Channel(h + 1f / 3), Channel(h), Channel(h - 1f / 3)).gamma;
    }

    static GameObject Solid(string name, Mesh mesh, Material material, bool cast = true) {
        var item = new GameObject(name);
        item.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = item.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return item;
    }

    struct Walker { public float radius, speed, phase, offset; }

    public static Case Build() {
        var meshes = new Dictionary<string, Mesh>();
        foreach (var filter in Resources.Load<GameObject>("meshes").GetComponentsInChildren<MeshFilter>(true)) meshes[filter.name] = filter.sharedMesh;

        var ground = Solid("ground", meshes["Ground"], Look(0x5d6b3a, 0.95f), false);
        ground.transform.localScale = new Vector3(World * 2, 1, World * 2);

        var trunks = new Matrix4x4[4000];
        var canopies = new Matrix4x4[4000];
        for (var i = 0; i < trunks.Length; i++) {
            var p = Spot(true);
            var height = 5 + Next() * 7;
            var spin = Quaternion.Euler(0, -Next() * 360, 0);
            trunks[i] = Matrix4x4.TRS(new Vector3(-p.x, 0, p.y), spin, new Vector3(1, height * 0.45f, 1));
            canopies[i] = Matrix4x4.TRS(new Vector3(-p.x, height * 0.3f, p.y), spin, new Vector3(height * 0.28f, height * 0.75f, height * 0.28f));
        }
        Expect(2551314124);

        var rocks = new Matrix4x4[6000];
        for (var i = 0; i < rocks.Length; i++) {
            var p = Spot(false);
            var size = 0.3f + Next() * 1.6f;
            var rx = Next() * 3;
            var ry = Next() * 3;
            var turn = Quaternion.AngleAxis(rx * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-ry * Mathf.Rad2Deg, Vector3.up);
            rocks[i] = Matrix4x4.TRS(new Vector3(-p.x, size * 0.2f, p.y), turn, new Vector3(size, size * 0.7f, size));
        }
        Expect(2193691068);

        var town = new GameObject("houses");
        var wall = Look(0xc9b99a, 0.9f);
        var roofing = Look(0x8a3b2c, 0.7f);
        const int columns = 11;
        for (var i = 0; i < 120; i++) {
            var width = 4 + Next() * 4;
            var height = 3 + Next() * 4;
            var x = ((i % columns) / (float)(columns - 1) - 0.5f) * Town * 1.8f + (Next() - 0.5f) * 3;
            var z = ((i / columns) / (float)(columns - 1) - 0.5f) * Town * 1.8f + (Next() - 0.5f) * 3;
            var turn = Mathf.Floor(Next() * 4) * 90;
            var house = new GameObject("house").transform;
            house.SetParent(town.transform, false);
            var walls = Solid("walls", meshes["House"], wall).transform;
            var roof = Solid("roof", meshes["Roof"], roofing).transform;
            walls.SetParent(house, false);
            roof.SetParent(house, false);
            walls.localScale = new Vector3(width, height, width * 0.8f);
            roof.localScale = new Vector3(width * 0.9f, width * 0.5f, width * 0.75f);
            roof.localPosition = new Vector3(0, height, 0);
            house.localPosition = new Vector3(-x, 0, z);
            house.localRotation = Quaternion.Euler(0, -turn, 0);
        }
        Expect(4280405364);

        for (var i = 0; i < 600; i++) {
            var size = 0.5f + Next() * 0.6f;
            var x = (Next() * 2 - 1) * Town;
            var z = (Next() * 2 - 1) * Town;
            var ry = Next() * 180;
            var look = Look(Hsl((float)(i * 0.137 % 1), 0.45f, 0.45f), 0.6f + i % 5 * 0.06f);
            var prop = Solid("prop", meshes[i % 2 == 1 ? "Barrel" : "Crate"], look).transform;
            prop.SetParent(town.transform, false);
            prop.localScale = Vector3.one * size;
            prop.localPosition = new Vector3(-x, size / 2, z);
            prop.localRotation = Quaternion.Euler(0, -ry, 0);
        }
        Expect(3428539988);
        // Nothing in the town moves.
        StaticBatchingUtility.Combine(town);

        var walkers = new Walker[120];
        var bodies = new Animator[walkers.Length];
        for (var i = 0; i < walkers.Length; i++) {
            walkers[i].radius = 6 + Next() * (Town - 8);
            walkers[i].speed = 1.2f + Next() * 0.4f;
            walkers[i].phase = Next() * Mathf.PI * 2;
            walkers[i].offset = (float)(i * 0.137 % 1);
            bodies[i] = Cases.Walker(walkers[i].offset);
        }
        Expect(1380539740);

        GraphicsSettings.lightsUseLinearIntensity = true;
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0;
        // A light of the source scene gives albedo / pi of its intensity, a Unity light all of it.
        RenderSettings.ambientMode = AmbientMode.Flat;
        var ambient = Mathf.LinearToGammaSpace(0.6f / Mathf.PI);
        RenderSettings.ambientLight = new Color(ambient, ambient, ambient);
        var sun = Cases.Sun(LightShadows.Soft);
        sun.color = new Color32(0xff, 0xf2, 0xe0, 255);
        sun.intensity = 3 / Mathf.PI;
        sun.transform.rotation = Quaternion.LookRotation(-new Vector3(-0.555f, 0.742f, 0.38f));
        sun.shadowCustomResolution = 4096;

        var camera = Cases.Cam(Vector3.zero, Vector3.forward);
        var close = Bench.Arg("-view") == "close";

        // The trees and rocks are drawn instanced, one call for each mesh and ground cell, so that Unity can
        // cull a cell that the camera or a shadow cascade does not see.
        // Measured 2026-12-29: 428 FPS with 45 m cells, 390 with 90 m, 305 with one bound for all, 226 with a GameObject each.
        const float cell = 45;
        var batches = new List<(Mesh mesh, RenderParams parameters, Matrix4x4[] at)>();
        void Scatter(string mesh, Material material, Matrix4x4[] all) {
            foreach (var group in all.GroupBy(m => (Mathf.FloorToInt(m.m03 / cell), Mathf.FloorToInt(m.m23 / cell)))) {
                var at = group.ToArray();
                var bounds = new Bounds(at[0].GetColumn(3), Vector3.zero);
                foreach (var m in at) bounds.Encapsulate((Vector3)m.GetColumn(3));
                bounds.Expand(30);
                batches.Add((meshes[mesh], new RenderParams(material) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = bounds }, at));
            }
        }
        Scatter("Trunk", Look(0x5a4030, 0.9f), trunks);
        Scatter("Canopy", Look(0x2f5a2a, 0.8f), canopies);
        Scatter("Rock", Look(0x7c7a74, 0.85f), rocks);

        Action<float> pose = time => {
            for (var i = 0; i < walkers.Length; i++) {
                var w = walkers[i];
                var a = w.phase + time * w.speed / w.radius;
                bodies[i].transform.SetPositionAndRotation(new Vector3(-Mathf.Cos(a) * w.radius, 0, Mathf.Sin(a) * w.radius), Quaternion.Euler(0, a * Mathf.Rad2Deg, 0));
            }
            if (close) {
                var at = bodies[0].transform.position;
                camera.transform.position = new Vector3(at.x - 1.5f, 1.4f, at.z + 2.5f);
                camera.transform.LookAt(new Vector3(at.x, 0.9f, at.z));
            } else {
                var a = time / 40 * Mathf.PI * 2;
                camera.transform.position = new Vector3(-Mathf.Cos(a) * 70, 24 + Mathf.Sin(a * 2) * 4, Mathf.Sin(a) * 70);
                camera.transform.LookAt(new Vector3(0, 2, 0));
            }
            if (!close)
                foreach (var batch in batches)
                    for (var from = 0; from < batch.at.Length; from += 500)
                        Graphics.RenderMeshInstanced(batch.parameters, batch.mesh, 0, batch.at, Math.Min(500, batch.at.Length - from), from);
        };
        // The close view of the source scene shows the walkers on the ground, without the town and the forest.
        if (close) {
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (renderer.gameObject != ground) renderer.enabled = false;
        }
        pose(0);
        var began = Time.timeAsDouble;
        return new Case {
            step = frame => pose((float)(Time.timeAsDouble - began)),
            freeze = time => {
                for (var i = 0; i < bodies.Length; i++) {
                    bodies[i].speed = 0;
                    bodies[i].Play("Walk_Loop", 0, (walkers[i].offset + time / bodies[i].runtimeAnimatorController.animationClips[0].length) % 1);
                }
                pose(time);
            },
            built = () => "{\"trees\":" + trunks.Length + ",\"rocks\":" + rocks.Length + ",\"houses\":120,\"props\":600,\"crowd\":" + bodies.Length + ",\"randomState\":" + state + "}"
        };
    }
}
