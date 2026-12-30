using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// The call forms of meshes, lines and trails that take a level of detail, a short index array or a view of an array.
// test/mesh-forms/app/ makes the same calls in the same order.
public static class MeshForms {
    static Mesh Make() {
        var m = new Mesh();
        var v = new Vector3[12];
        for (int i = 0; i < 12; i++) v[i] = new Vector3(i % 4, i / 4, i % 3);
        m.vertices = v;
        m.subMeshCount = 2;
        m.lodCount = 3;
        return m;
    }
    static readonly List<float> n = new List<float>();
    static void Put(IEnumerable<int> values) { var list = new List<int>(values); n.Add(list.Count); foreach (var x in list) n.Add(x); }
    static void Put(IEnumerable<ushort> values) { var list = new List<ushort>(values); n.Add(list.Count); foreach (var x in list) n.Add(x); }
    static void Put(Vector3[] values) { n.Add(values.Length); foreach (var v in values) { n.Add(v.x); n.Add(v.y); n.Add(v.z); } }
    static void State(Mesh m) {
        for (int s = 0; s < m.subMeshCount; s++) {
            var d = m.GetSubMesh(s);
            n.Add(d.indexStart); n.Add(d.indexCount); n.Add((int)d.topology); n.Add(d.baseVertex); n.Add(d.firstVertex); n.Add(d.vertexCount);
            for (int l = 0; l < m.lodCount; l++) {
                n.Add((int)m.GetIndexStart(s, l)); n.Add((int)m.GetIndexCount(s, l));
                Put(m.GetIndices(s, l, true));
            }
            Put(m.GetIndices(s));
        }
    }

    // A grid of 8 by 8 vertices with 3 unused ones, and 98 triangles in a shuffled order in 2 submeshes.
    static Mesh Grid() {
        var v = new Vector3[67];
        for (int i = 0; i < 64; i++) v[i + 3] = new Vector3(i % 8, i / 8, 0);
        for (int i = 0; i < 3; i++) v[i] = new Vector3(-1, -1, i);
        var all = new List<int>();
        for (int k = 0; k < 98; k++) {
            int t = k * 37 % 98, cell = t / 2, a = 3 + cell / 7 * 8 + cell % 7;
            all.AddRange(t % 2 == 0 ? new[] { a, a + 8, a + 1 } : new[] { a + 1, a + 8, a + 9 });
        }
        var m = new Mesh { vertices = v, subMeshCount = 2 };
        m.SetTriangles(all.GetRange(0, 147), 0);
        m.SetTriangles(all.GetRange(147, 147), 1);
        return m;
    }
    // The vertex count, the triangles of each submesh by the position of their corners, the transforms that a
    // vertex cache of 16 entries makes, and whether the vertices are in the order of their first use.
    static void Report(Mesh m) {
        n.Clear();
        var v = m.vertices;
        n.Add(v.Length);
        int next = 0; bool ordered = true;
        for (int s = 0; s < m.subMeshCount; s++) {
            var index = m.GetTriangles(s);
            var keys = new List<int>();
            var cache = new List<int>(); int misses = 0;
            for (int i = 0; i < index.Length; i += 3) {
                var id = new int[3];
                for (int c = 0; c < 3; c++) {
                    int x = index[i + c];
                    id[c] = (int)v[x].x + (int)v[x].y * 8;
                    if (x > next) ordered = false;
                    if (x == next) next++;
                    if (!cache.Contains(x)) { misses++; cache.Add(x); if (cache.Count > 16) cache.RemoveAt(0); }
                }
                int low = id[0] < id[1] && id[0] < id[2] ? 0 : id[1] < id[2] ? 1 : 2;
                keys.Add(id[low] * 4096 + id[(low + 1) % 3] * 64 + id[(low + 2) % 3]);
            }
            keys.Sort();
            n.Add(keys.Count); foreach (var key in keys) n.Add(key);
            n.Add(misses);
        }
        n.Add(ordered ? 1 : 0);
    }

    public static IEnumerator Run(Oracle o) {
        var log = new List<string>();
        // How many numbers are before each message, to tell which call logged it.
        void Hear(string message, string stack, LogType type) { if (type != LogType.Exception) log.Add(n.Count + " " + message); }
        Application.logMessageReceived += Hear;
        int[] six = { 0, 1, 2, 3, 4, 5 }, three = { 6, 7, 8 }, nine = { 0, 4, 8, 1, 5, 9, 2, 6, 10 };
        ushort[] shortSix = { 1, 2, 3, 5, 6, 7 };
        var m = Make();
        m.SetTriangles(six, 0, 0); State(m);
        m.SetTriangles(three, 0, 1, true, 2); State(m);
        m.SetTriangles(nine, 1, 0, false); State(m);
        m.SetTriangles(new List<int>(three), 1, 2); State(m);
        m.SetTriangles(shortSix, 0, 2); State(m);
        m.SetTriangles(shortSix, 1, 1, false, 1); State(m);
        m.SetTriangles(nine, 3, 3, 0, 1); State(m);
        m.SetTriangles(new List<ushort>(shortSix), 0, 3, 1, 0); State(m);
        m.SetTriangles(shortSix, 3, 3, 1, 2, false, 2); State(m);
        m.SetTriangles(shortSix, 0, 3, 0); State(m);
        Put(m.triangles);
        var ints = new List<int>(); var shorts = new List<ushort>();
        m.GetTriangles(ints, 0, 1); Put(ints);
        m.GetTriangles(ints, 0, 1, false); Put(ints);
        m.GetTriangles(shorts, 1, 2, true); Put(shorts);
        // GetIndices of a level into a list is broken in Unity: it sizes the list as level 0, logs an error and keeps
        // wrong values. The list of this engine is compared with the array that Unity gives.
        m.GetIndices(ints, 1, 1); Put(m.GetIndices(1, 1, true));
        m.GetIndices(shorts, 0, 2, false); Put(m.GetIndices(0, 2, false));
        Put(m.GetTriangles(0, 1, true));

        var p = Make();
        p.SetIndices(six, MeshTopology.Lines, 0, 0); State(p);
        p.SetIndices(three, MeshTopology.Lines, 0, 1, true, 1); State(p);
        p.SetIndices(nine, 2, 4, MeshTopology.Points, 1, 0); State(p);
        p.SetIndices(shortSix, MeshTopology.Points, 1, 2); State(p);
        p.SetIndices(shortSix, 0, 4, MeshTopology.Lines, 0, 2, false, 3); State(p);
        p.SetIndices(shortSix, 2, 2, MeshTopology.Lines, 0); State(p);
        p.SetIndices(new List<ushort>(shortSix), 0, 6, MeshTopology.Points, 1, 1); State(p);
        var q = Make(); q.lodCount = 1;
        q.SetIndices(six, MeshTopology.Lines, 0, 0); State(q);
        q.SetIndices(shortSix, 0, 4, MeshTopology.Points, 1, 0, false, 3); State(q);
        using (var native = new NativeArray<int>(nine, Allocator.Temp)) {
            p.SetIndices(native, MeshTopology.Triangles, 1, 2); State(p);
            p.SetIndices(native, 3, 6, MeshTopology.Triangles, 0, 1); State(p);
        }
        using (var data = Mesh.AcquireReadOnlyMeshData(m)) {
            var out32 = new NativeArray<int>(data[0].GetSubMesh(0).indexCount, Allocator.Temp);
            data[0].GetIndices(out32, 0); Put(out32.ToArray());
            var lod16 = new NativeArray<ushort>((int)m.GetIndexCount(0, 1), Allocator.Temp);
            data[0].GetIndices(lod16, 0, 1, false); Put(lod16.ToArray());
            var lod32 = new NativeArray<int>((int)m.GetIndexCount(1, 2), Allocator.Temp);
            data[0].GetIndices(lod32, 1, 2); Put(lod32.ToArray());
        }

        // Fewer levels of detail.
        m.lodCount = 1; State(m);
        m.lodCount = 3; State(m);
        // Indices first, then more levels: a new level shares the range of level 0 until it is written.
        var r = Make(); r.lodCount = 1;
        r.SetTriangles(six, 0, 0); r.SetTriangles(three, 1, 0); r.lodCount = 3; State(r);
        r.SetTriangles(nine, 0, 1); State(r);
        r.SetTriangles(six, 1, 2); State(r);
        r.SetTriangles(three, 0, 0); State(r);

        // The three forms that apply writable data.
        var targets = new[] { new Mesh(), new Mesh(), new Mesh() };
        var w = Mesh.AllocateWritableMeshData(m);
        Mesh.ApplyAndDisposeWritableMeshData(w, targets[0]);
        Put(targets[0].vertices); Put(targets[0].GetIndices(0));
        w = Mesh.AllocateWritableMeshData(new[] { m, p });
        Mesh.ApplyAndDisposeWritableMeshData(w, new[] { targets[1], targets[2] });
        Put(targets[1].vertices); Put(targets[2].GetIndices(0));
        w = Mesh.AllocateWritableMeshData(new List<Mesh> { p });
        Mesh.ApplyAndDisposeWritableMeshData(w, new List<Mesh> { targets[0] }, MeshUpdateFlags.DontRecalculateBounds);
        Put(targets[0].GetIndices(1));

        // Views of a part of an array. A Blood slice a[from..to] is the view of Unity.
        var points = new Vector3[6];
        for (int i = 0; i < 6; i++) points[i] = new Vector3(i, i * i % 5, 1);
        using var all = new NativeArray<Vector3>(points, Allocator.Temp);
        var view = new NativeSlice<Vector3>(all, 1, 4);
        var line = new GameObject("Line").AddComponent<LineRenderer>();
        line.positionCount = 4;
        line.SetPositions(view);
        var got = new Vector3[5]; line.GetPositions(got); Put(got);
        var trail = new GameObject("Trail").AddComponent<TrailRenderer>();
        trail.time = 100;
        trail.AddPositions(view);
        trail.SetPositions(new NativeSlice<Vector3>(all, 2, 3));
        var big = new NativeArray<Vector3>(8, Allocator.Temp);
        var middle = new NativeSlice<Vector3>(big, 2, 3);
        n.Add(trail.GetPositions(middle)); Put(big.ToArray());
        n.Add(line.GetPositions(new NativeSlice<Vector3>(big, 0, 2))); Put(big.ToArray());
        n.Add(trail.GetVisiblePositions(new NativeSlice<Vector3>(big, 5, 3))); Put(big.ToArray());
        big.Dispose();
        Application.logMessageReceived -= Hear;
        o.Write("numbers", n);
        o.Write("log", log);
        foreach (var go in new[] { line.gameObject, trail.gameObject }) Object.DestroyImmediate(go);

        // The optimizer: the triangles stay the same, the order gets cheaper for a vertex cache.
        for (int kind = 0; kind < 3; kind++) {
            var grid = Grid();
            if (kind == 0) grid.Optimize(); else if (kind == 1) grid.OptimizeIndexBuffers(); else grid.OptimizeReorderVertexBuffer();
            Report(grid);
            o.Write("optimize" + kind, n);
            Object.DestroyImmediate(grid);
        }
        yield break;
    }
}
