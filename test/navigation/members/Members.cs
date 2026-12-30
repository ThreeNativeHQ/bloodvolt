// The last navigation members: debug flags, the worker limit, and a terrain build source (PRD-017).
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class Members {
    static void Enum<T>(Oracle o) {
        var rows = new List<object>();
        foreach (var name in System.Enum.GetNames(typeof(T))) rows.Add(new object[] { name, Convert.ToInt32(System.Enum.Parse(typeof(T), name)) });
        o.Write("enum." + typeof(T).Name, rows);
    }
    static float Length(Vector3 a, Vector3 b, out int status) {
        var p = new NavMeshPath();
        NavMesh.CalculatePath(a, b, NavMesh.AllAreas, p);
        status = (int)p.status;
        float length = 0;
        var v = p.corners;
        for (int i = 1; i < v.Length; i++) length += Vector3.Distance(v[i - 1], v[i]);
        return length;
    }
    // A ridge across x with a gap at high z: too steep to climb, so a path goes around it.
    public static float Height(int x, int z) => z < 24 && x >= 14 && x <= 18 ? (x == 16 ? 1f : x == 15 || x == 17 ? .5f : 0f) : z / 320f;

    public static IEnumerator Run(Oracle o) {
        Enum<NavMeshBuildDebugFlags>(o);
        Enum<NavMeshBuildSourceShape>(o);
        var fresh = new NavMeshBuildSettings();
        var first = NavMesh.GetSettingsByIndex(0);
        o.Write("defaults", (int)fresh.debug.flags, (int)fresh.maxJobWorkers, (int)first.debug.flags, (int)first.maxJobWorkers);

        var terrain = new TerrainData();
        o.Write("terrainDefaults", terrain.heightmapResolution, terrain.size);
        terrain.heightmapResolution = 33;
        terrain.size = new Vector3(32, 8, 32);
        var heights = new float[33, 33];
        for (int z = 0; z < 33; z++) for (int x = 0; x < 33; x++) heights[z, x] = Height(x, z);
        terrain.SetHeights(0, 0, heights);
        var read = terrain.GetHeights(16, 10, 1, 1);
        o.Write("terrainSet", terrain.heightmapResolution, terrain.size, read[0, 0]);

        var source = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Terrain, sourceObject = terrain, transform = Matrix4x4.Translate(new Vector3(-16, 0, -16)) };
        var bounds = new Bounds(Vector3.zero, new Vector3(40, 20, 40));
        foreach (var variant in new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 4, 0 }, new[] { 0, -1 } }) {
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.maxJobWorkers = (uint)variant[0];
            var debug = settings.debug;
            debug.flags = variant[1] == 0 ? NavMeshBuildDebugFlags.None : NavMeshBuildDebugFlags.All;
            settings.debug = debug;
            var data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> { source }, bounds, Vector3.zero, Quaternion.identity);
            var instance = NavMesh.AddNavMeshData(data);
            var key = "bake" + variant[0] + (variant[1] == 0 ? "" : "debug");
            var around = Length(new Vector3(-8, 0, -8), new Vector3(8, 0, -8), out int status);
            var flat = Length(new Vector3(-10, 0, 0), new Vector3(-10, 1, 12), out int flatStatus);
            var t = NavMesh.CalculateTriangulation();
            o.Write(key, status, around, flatStatus, flat, t.vertices.Length, t.indices.Length);
            if (variant[0] == 0 && variant[1] == 0) {
                var samples = new List<object>();
                foreach (var p in new[] { new Vector3(-10, 0, -10), new Vector3(-10, 0, 14), new Vector3(8, 0, 4), new Vector3(0, 1, 12), new Vector3(0, 4, -8), new Vector3(15.5f, 1, 15.5f) }) {
                    bool hit = NavMesh.SamplePosition(p, out var h, 6, NavMesh.AllAreas);
                    samples.Add(new object[] { p, hit, hit ? h.position : Vector3.zero });
                }
                o.Write("terrainSamples", samples);
                o.Write("terrainBounds", data.sourceBounds.center, data.sourceBounds.size);
            }
            instance.Remove();
        }
        yield return null;
    }
}
