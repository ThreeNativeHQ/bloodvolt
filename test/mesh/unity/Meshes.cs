// What Unity 6000.7 computes for the mesh calls of test/mesh/app/main.blood. The two files make the same calls.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Collections;

public static class Meshes {
    static uint seed = 1;
    static float Next() { seed = (seed * 1103515245u + 12345u) % 2147483648u; return (seed >> 16) / 32768f; }
    static Vector3 Point() => new Vector3(Next() * 4 - 2, Next() * 4 - 2, Next() * 4 - 2);
    static Mesh Make(int i) {
        var m = new Mesh();
        var n = 5 + i;
        var v = new Vector3[n]; var uv = new Vector2[n]; var c = new Color[n];
        for (int k = 0; k < n; k++) { v[k] = Point(); uv[k] = new Vector2(Next(), Next()); c[k] = new Color(Next(), Next(), Next(), Next()); }
        m.vertices = v; m.uv = uv;
        if (i % 2 == 0) m.colors = c;
        var quads = i % 3 == 2;
        var list = new List<int>();
        for (int t = 0; t < 3 + i; t++) {
            var a = (int)(Next() * n);
            for (int k = 0; k < (quads ? 4 : 3); k++) list.Add((a + k * (1 + t % 2)) % n);
        }
        if (quads) m.SetIndices(list.ToArray(), MeshTopology.Quads, 0); else m.triangles = list.ToArray();
        return m;
    }
    static void Show(Oracle o, string name, Mesh m) => o.Write(name, m.vertexCount, m.vertices, m.normals, m.tangents, m.uv, m.colors, m.triangles, m.subMeshCount, m.bounds);
    static void Sub(Oracle o, string name, Mesh m, int i) {
        var d = m.GetSubMesh(i);
        o.Write(name, d.indexStart, d.indexCount, d.topology, d.baseVertex, d.firstVertex, d.vertexCount, d.bounds);
    }
    static void Layout(Oracle o, string name, Mesh m) {
        var a = m.GetVertexAttributes();
        o.Write(name, m.vertexAttributeCount, m.vertexBufferCount, a.Select(x => x.attribute.ToString()).ToArray(), a.Select(x => x.format.ToString()).ToArray(), a.Select(x => x.dimension).ToArray(), a.Select(x => x.stream).ToArray(),
            a.Select(x => m.GetVertexAttributeOffset(x.attribute)).ToArray(), m.GetVertexBufferStride(0), m.GetVertexBufferStride(1));
    }

    struct Packed { public Vector3 position; public uint normal; public uint color; }

    public static IEnumerator Run(Oracle o) {
        var e = new Mesh();
        o.Write("defaults", e.name, e.vertexCount, e.subMeshCount, e.indexFormat, e.bounds, e.vertexAttributeCount, e.vertexBufferCount, e.isReadable,
            (int)e.GetIndexCount(0), e.triangles, e.vertices, e.normals, e.uv, e.colors, e.lodCount, e.blendShapeCount, e.bindposeCount, e.boneWeights.Length, e.skinWeightBufferLayout);
        o.Write("absent", e.HasVertexAttribute(VertexAttribute.Normal), e.GetVertexAttributeDimension(VertexAttribute.Normal), e.GetVertexAttributeFormat(VertexAttribute.Normal),
            e.GetVertexAttributeOffset(VertexAttribute.Normal), e.GetVertexAttributeStream(VertexAttribute.Normal), e.GetVertexBufferStride(0));
        var ad = new VertexAttributeDescriptor();
        var an = new VertexAttributeDescriptor(VertexAttribute.Normal);
        var sd = new SubMeshDescriptor(3, 6);
        var ci = new CombineInstance();
        o.Write("structs", ad.attribute, ad.format, ad.dimension, ad.stream, an.attribute, an.format, an.dimension, an.stream, ad == an, ad != an, an.Equals(an),
            sd.indexStart, sd.indexCount, sd.topology, sd.baseVertex, sd.firstVertex, sd.vertexCount, sd.bounds, ci.mesh == null, ci.subMeshIndex, ci.lightmapScaleOffset);

        foreach (PrimitiveType type in new[] { PrimitiveType.Sphere, PrimitiveType.Capsule, PrimitiveType.Cylinder, PrimitiveType.Cube, PrimitiveType.Plane, PrimitiveType.Quad }) {
            var g = GameObject.CreatePrimitive(type);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            o.Write("p" + type, m.name, m.vertexCount, m.vertices, m.normals, m.tangents, m.uv, m.uv2, m.triangles, m.bounds, m.subMeshCount, m.indexFormat);
            Layout(o, "pl" + type, m);
            Object.Destroy(g);
        }

        var meshes = new Mesh[10];
        for (int i = 0; i < 10; i++) {
            var m = meshes[i] = Make(i);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); m.RecalculateUVDistributionMetric(0);
            Show(o, "m" + i, m);
            o.Write("u" + i, m.GetUVDistributionMetric(0), m.GetUVDistributionMetric(1));
        }
        for (int i = 0; i < 10; i++) {
            var scale = i % 3 == 1 ? new Vector3(-1.5f, 1, 2) : new Vector3(1, 2, 0.5f);
            var insts = new[] {
                new CombineInstance { mesh = meshes[i], transform = Matrix4x4.TRS(new Vector3(i, 1, -2), Quaternion.Euler(10 * i, 20, 30), scale) },
                new CombineInstance { mesh = meshes[(i + 3) % 10], transform = Matrix4x4.TRS(new Vector3(0, -i, 1), Quaternion.identity, Vector3.one) }
            };
            var c = new Mesh();
            c.CombineMeshes(insts, i % 2 == 0, i % 5 != 4);
            Show(o, "c" + i, c);
            for (int k = 0; k < c.subMeshCount; k++) Sub(o, "cs" + i + "_" + k, c, k);
        }

        // edits and errors
        var q = new Mesh();
        q.vertices = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0) };
        o.Write("q0", q.vertexCount, q.bounds);
        q.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        q.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        q.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
        o.Write("tooFew", q.vertexCount);
        q.triangles = new[] { 0, 1, 4 }; o.Write("outOfRange", q.triangles);
        q.triangles = new[] { 0, 1 }; o.Write("notThree", q.triangles);
        q.SetTriangles(new[] { 0, 1, 2 }, 1); o.Write("noSub", q.triangles, q.subMeshCount);
        q.normals = new[] { Vector3.up }; o.Write("badNormals", q.normals);
        q.vertices = new[] { new Vector3(0, 0, 0), new Vector3(2, 0, 0), new Vector3(0, 2, 0), new Vector3(2, 2, 0) };
        o.Write("sameCount", q.bounds);
        q.vertices = new[] { new Vector3(0, 0, 0), new Vector3(2, 0, 0), new Vector3(0, 2, 0), new Vector3(2, 2, 0), new Vector3(5, 5, 5) };
        o.Write("grown", q.bounds, q.normals, q.uv, q.triangles);
        q.RecalculateBounds(); o.Write("recalc", q.bounds);
        q.bounds = new Bounds(Vector3.one, Vector3.one * 4); o.Write("setBounds", q.bounds);
        q.SetTriangles(new[] { 0, 2, 1 }, 0, true); o.Write("afterSetTriangles", q.bounds);
        q.Clear(); o.Write("cleared", q.vertexCount, q.triangles, q.subMeshCount, q.bounds, q.vertexAttributeCount);

        var s = new Mesh();
        var six = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0), new Vector3(2, 0, 1), new Vector3(2, 1, 1) };
        s.vertices = six;
        s.subMeshCount = 2;
        s.SetTriangles(new[] { 0, 2, 1 }, 0);
        s.SetTriangles(new[] { 2, 4, 5, 2, 5, 3 }, 1);
        Sub(o, "s0", s, 0); Sub(o, "s1", s, 1);
        o.Write("sAll", s.triangles, s.GetTriangles(1), (int)s.GetIndexStart(1), (int)s.GetIndexCount(1));
        s.SetIndices(new[] { 0, 1, 3, 2 }, MeshTopology.Quads, 1);
        Sub(o, "sq", s, 1);
        o.Write("quads", s.GetTriangles(1), s.GetIndices(1), s.triangles, s.GetTopology(1));
        s.SetIndices(new[] { 0, 1, 2 }, MeshTopology.Lines, 0);
        o.Write("lines", s.triangles, s.GetIndices(0), s.GetTopology(0), (int)s.GetIndexStart(1));
        s.SetTriangles(new[] { 0, 1, 2 }, 1, true, 3);
        Sub(o, "sb", s, 1);
        o.Write("base", s.GetTriangles(1), s.GetTriangles(1, false), s.GetIndices(1), s.GetIndices(1, false), (int)s.GetBaseVertex(1));
        s.subMeshCount = 1; o.Write("fewer", s.subMeshCount, s.GetIndices(0), (int)s.GetIndexCount(0));
        s.subMeshCount = 3; Sub(o, "more", s, 2);
        s.triangles = new[] { 0, 1, 2 }; o.Write("whole", s.subMeshCount, s.triangles, s.GetTopology(0));
        var list = new List<int>(); s.GetTriangles(list, 0); var tl = new List<ushort>(); s.GetIndices(tl, 0); o.Write("lists", list, tl.Select(x => (int)x).ToArray());

        var r = new Mesh();
        r.SetVertices(six, 1, 3);
        o.Write("range", r.vertexCount, r.vertices);
        r.SetUVs(1, new[] { new Vector3(1, 2, 3), new Vector3(4, 5, 6), new Vector3(7, 8, 9) });
        var u4 = new List<Vector4>(); r.GetUVs(1, u4);
        var u3 = new List<Vector4>(); r.GetUVs(2, u3);
        o.Write("uvDim", r.uv2, u4, u3.Count, r.GetVertexAttributeDimension(VertexAttribute.TexCoord1), r.uv3.Length);
        r.colors = new[] { new Color(0.3f, 0.4f, 0.5f, 0.6f), Color.white, Color.clear };
        var c32 = r.colors32;
        o.Write("floatColors", c32.Select(x => new int[] { x.r, x.g, x.b, x.a }).ToArray(), r.GetVertexAttributeFormat(VertexAttribute.Color));
        r.colors32 = new[] { new Color32(10, 20, 30, 40), new Color32(255, 0, 128, 255), new Color32(1, 2, 3, 4) };
        o.Write("byteColors", r.colors, r.GetVertexAttributeFormat(VertexAttribute.Color));
        r.tangents = new[] { new Vector4(1, 0, 0, -1), new Vector4(0, 1, 0, 1), new Vector4(0, 0, 1, 1) };
        Layout(o, "rl", r);
        r.uv2 = new Vector2[0];
        o.Write("removed", r.uv2.Length, r.HasVertexAttribute(VertexAttribute.TexCoord1), r.tangents);
        r.name = "named";
        o.Write("name", r.name);

        var w = new Mesh();
        w.vertices = new Vector3[70000];
        w.triangles = new[] { 0, 1, 69999 };
        o.Write("short", w.indexFormat, w.triangles);
        w.indexFormat = IndexFormat.UInt32;
        o.Write("changed", w.indexFormat, w.triangles, w.subMeshCount);
        w.triangles = new[] { 0, 1, 69999 };
        o.Write("long", w.triangles);

        var b = new Mesh();
        b.SetVertexBufferParams(2, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2, 1), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4));
        Layout(o, "bl", b);
        b.SetVertexBufferData(new[] { new Packed { position = new Vector3(1, 2, 3), normal = 0x0000817F, color = 0xFF804020 }, new Packed { position = new Vector3(-1, 0, 5), normal = 0x007F0000, color = 0x01020304 } }, 0, 0, 2);
        b.SetVertexBufferData(new ushort[] { 0x3C00, 0x4000, 0xC000, 0x3800 }, 0, 0, 4, 1);
        o.Write("buffer", b.vertices, b.normals, b.uv, b.colors32.Select(x => new int[] { x.r, x.g, x.b, x.a }).ToArray(), b.bounds);
        b.SetIndexBufferParams(3, IndexFormat.UInt32);
        o.Write("indexParams", b.subMeshCount, (int)b.GetIndexCount(0), b.indexFormat);
        b.SetIndexBufferData(new[] { 9, 0, 1, 0 }, 1, 0, 3);
        b.SetSubMesh(0, new SubMeshDescriptor(0, 3));
        Sub(o, "bs", b, 0);
        o.Write("bt", b.triangles);
        b.SetSubMeshes(new[] { new SubMeshDescriptor(0, 3), new SubMeshDescriptor(0, 3, MeshTopology.Lines) });
        o.Write("bsm", b.subMeshCount, b.triangles, b.GetTopology(1));

        var md = Mesh.AcquireReadOnlyMeshData(b);
        var d0 = md[0];
        var dv = new NativeArray<Vector3>(2, Allocator.Temp); d0.GetVertices(dv);
        var dn = new NativeArray<Vector3>(2, Allocator.Temp); d0.GetNormals(dn);
        var di = new NativeArray<int>(3, Allocator.Temp); d0.GetIndices(di, 0);
        var raw = d0.GetVertexData<float>(1);
        o.Write("read", md.Length, d0.vertexCount, d0.vertexBufferCount, d0.subMeshCount, d0.indexFormat, dv.ToArray(), dn.ToArray(), di.ToArray(), raw.Length, d0.GetVertexData<Packed>().Length, d0.GetIndexData<ushort>().Length,
            d0.GetVertexBufferStride(0), d0.GetVertexAttributeOffset(VertexAttribute.Color), d0.HasVertexAttribute(VertexAttribute.Tangent));
        md.Dispose();
        var wd = Mesh.AllocateWritableMeshData(1);
        var d1 = wd[0];
        d1.SetVertexBufferParams(3, new VertexAttributeDescriptor(VertexAttribute.Position));
        var pos = d1.GetVertexData<Vector3>();
        pos[0] = new Vector3(0, 0, 0); pos[1] = new Vector3(3, 0, 0); pos[2] = new Vector3(0, 3, 0);
        d1.SetIndexBufferParams(3, IndexFormat.UInt16);
        var ix = d1.GetIndexData<ushort>(); ix[0] = 0; ix[1] = 2; ix[2] = 1;
        d1.subMeshCount = 1;
        d1.SetSubMesh(0, new SubMeshDescriptor(0, 3));
        var applied = new Mesh();
        Mesh.ApplyAndDisposeWritableMeshData(wd, applied);
        o.Write("written", applied.vertices, applied.triangles, applied.bounds);
        Sub(o, "ws", applied, 0);

        var bs = new Mesh();
        bs.vertices = new Vector3[3];
        var one = new[] { Vector3.one, Vector3.up, Vector3.zero };
        var two = new[] { Vector3.right, Vector3.zero, Vector3.back };
        bs.AddBlendShapeFrame("a", 50, one, null, null);
        bs.AddBlendShapeFrame("a", 100, two, one, two);
        bs.AddBlendShapeFrame("b", 100, two, null, null);
        var x = new Vector3[3]; var y = new Vector3[3]; var z = new Vector3[3];
        bs.GetBlendShapeFrameVertices(0, 1, x, y, z);
        var x0 = new Vector3[3]; var y0 = new Vector3[3]; var z0 = new Vector3[3];
        bs.GetBlendShapeFrameVertices(0, 0, x0, y0, z0);
        o.Write("blend", bs.blendShapeCount, bs.GetBlendShapeName(1), bs.GetBlendShapeIndex("b"), bs.GetBlendShapeIndex("zz"), bs.GetBlendShapeFrameCount(0), bs.GetBlendShapeFrameWeight(0, 1), x, y, z, x0, y0, z0);
        bs.ClearBlendShapes();
        o.Write("noBlend", bs.blendShapeCount);

        var bw = new Mesh();
        bw.vertices = new Vector3[3];
        var two2 = new BoneWeight { boneIndex0 = 1, weight0 = 0.25f, boneIndex1 = 2, weight1 = 0.75f };
        var single = new BoneWeight { boneIndex0 = 3, weight0 = 1 };
        bw.boneWeights = new[] { two2, single, new BoneWeight() };
        o.Write("bones", bw.GetBonesPerVertex().ToArray().Select(v => (int)v).ToArray(), bw.GetAllBoneWeights().ToArray().Select(v => new object[] { v.boneIndex, v.weight }).ToArray(), bw.skinWeightBufferLayout,
            two2 == single, two2 != single, two2.Equals(two2));
        var per = new NativeArray<byte>(new byte[] { 1, 2, 1 }, Allocator.Temp);
        var w1 = new NativeArray<BoneWeight1>(new[] { new BoneWeight1 { boneIndex = 4, weight = 1 }, new BoneWeight1 { boneIndex = 5, weight = 0.5f }, new BoneWeight1 { boneIndex = 6, weight = 0.5f }, new BoneWeight1 { boneIndex = 7, weight = 1 } }, Allocator.Temp);
        bw.SetBoneWeights(per, w1);
        var got = bw.boneWeights;
        o.Write("bones2", got.Select(v => new object[] { v.boneIndex0, v.weight0, v.boneIndex1, v.weight1, v.boneIndex2, v.weight2, v.boneIndex3, v.weight3 }).ToArray());
        var listW = new List<BoneWeight>(); bw.GetBoneWeights(listW);
        var a1 = new BoneWeight1 { boneIndex = 4, weight = 1 }; var a2 = new BoneWeight1 { boneIndex = 4, weight = 0.5f };
        o.Write("bones3", listW.Count, a1 == a2, a1 != a2, a1.Equals(a1));
        bw.bindposes = new[] { Matrix4x4.identity, Matrix4x4.Translate(new Vector3(1, 2, 3)) };
        o.Write("poses", bw.bindposeCount, bw.bindposes, bw.GetBindposes().Length);

        var op = new Mesh();
        op.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.one, new Vector3(2, 0, 0), new Vector3(9, 9, 9) };
        op.triangles = new[] { 3, 4, 1, 0, 1, 2, 2, 1, 3 };
        op.Optimize();
        var ov = op.vertices; var ot = op.triangles;
        var corners = new List<string>();
        for (int i = 0; i < ot.Length; i += 3) corners.Add(string.Join(" ", new[] { ov[ot[i]], ov[ot[i + 1]], ov[ot[i + 2]] }.Select(v => (int)v.x * 100 + (int)v.y * 10 + (int)v.z)));
        corners.Sort(string.CompareOrdinal);
        o.Write("optimize", op.vertexCount, corners);
        op.OptimizeReorderVertexBuffer(); op.OptimizeIndexBuffers(); op.MarkDynamic(); op.MarkModified();
        o.Write("optimized", op.vertexCount);

        var up = new Mesh();
        up.vertices = six; up.triangles = new[] { 0, 1, 2 };
        up.UploadMeshData(false); o.Write("kept", up.isReadable, up.vertices.Length);
        up.UploadMeshData(true); o.Write("gone", up.isReadable, up.vertices.Length, up.triangles.Length, up.vertexCount);

        var l = new Mesh();
        l.vertices = six; l.triangles = new[] { 0, 1, 2, 1, 3, 2 };
        var lod0 = l.GetLod(0, 0);
        o.Write("lod", l.lodCount, l.lodSelectionCurve.lodSlope, l.lodSelectionCurve.lodBias, l.lodSelectionCurve.IsValid(), new Mesh.LodSelectionCurve(1, 2).IsValid(), new Mesh.LodSelectionCurve(0, 1).IsValid(), new Mesh.LodSelectionCurve(1, 0).IsValid(), (int)lod0.indexStart, (int)lod0.indexCount);
        l.lodCount = 2;
        l.lodSelectionCurve = new Mesh.LodSelectionCurve(2, 3);
        l.SetLod(0, 1, new MeshLodRange(3, 3));
        var lod1 = l.GetLod(0, 1);
        o.Write("lod1", l.lodCount, l.lodSelectionCurve.lodSlope, l.lodSelectionCurve.lodBias, (int)lod1.indexStart, (int)lod1.indexCount, l.GetLods(0).Length, (int)l.GetIndexCount(0, 1), (int)l.GetIndexStart(0, 1), l.GetIndices(0, 1, true));

        var go = new GameObject("f");
        var f = go.AddComponent<MeshFilter>();
        o.Write("noMesh", f.sharedMesh == null);
        var made = f.mesh;
        o.Write("made", f.sharedMesh == null, made.vertexCount);
        var shared = new Mesh { name = "shared" };
        shared.vertices = six;
        f.sharedMesh = shared;
        o.Write("shared", f.sharedMesh == shared, f.sharedMesh.name);
        var copy = f.mesh;
        o.Write("copy", copy == shared, f.sharedMesh == copy, f.mesh == copy, copy.name, copy.vertexCount);
        copy.vertices = new[] { Vector3.one };
        o.Write("original", shared.vertexCount, copy.vertexCount);
        f.mesh = shared;
        o.Write("assigned", f.sharedMesh == shared);
        o.Write("again", f.mesh == shared, shared.name, f.sharedMesh.name);
        var go2 = Object.Instantiate(go);
        o.Write("instantiated", go2.GetComponent<MeshFilter>().sharedMesh == f.sharedMesh);

        var ex = new Mesh();
        ex.vertices = new[] { new Vector3(0, 0), new Vector3(2, 0), new Vector3(0, 2), new Vector3(0, 0, 1), new Vector3(4, 0, 1), new Vector3(0, 4, 1) };
        ex.triangles = new[] { 0, 1, 2, 3, 4, 5 };
        ex.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1) };
        var exSheet = Enumerable.Range(0, 6).Select(k => new Vector2(k, 6 - k)).ToArray();
        ex.uv4 = exSheet; ex.uv5 = exSheet; ex.uv6 = exSheet; ex.uv7 = exSheet; ex.uv8 = exSheet;
        o.Write("uvs", ex.uv4, ex.uv5, ex.uv6, ex.uv7, ex.uv8);
        ex.SetNormals(Enumerable.Repeat(Vector3.up, 8).ToList(), 1, 6); o.Write("setNormals", ex.normals);
        ex.SetTangents(Enumerable.Repeat(new Vector4(1, 0, 0, -1), 6).ToArray()); var exT = new List<Vector4>(); ex.GetTangents(exT); o.Write("setTangents", exT);
        ex.SetColors(Enumerable.Repeat(Color.red, 6).ToList()); var exC = new List<Color>(); ex.GetColors(exC); o.Write("setColors", exC);
        var exA = ex.GetVertexAttribute(1); o.Write("attribute", exA.attribute, exA.format, exA.dimension, exA.stream);
        ex.RecalculateUVDistributionMetrics(); o.Write("metrics", ex.GetUVDistributionMetric(0));
        var exPose = new NativeArray<Matrix4x4>(new[] { Matrix4x4.Translate(new Vector3(1, 2, 3)) }, Allocator.Temp);
        ex.SetBindposes(exPose); o.Write("oneBindpose", ex.bindposes);
        ex.lodCount = 2; ex.SetLods(new[] { new MeshLodRange(0, 6), new MeshLodRange(0, 3) }, 0);
        var exLevels = ex.GetLods(0); o.Write("exLevels", exLevels.Length, (int)exLevels[1].indexStart, (int)exLevels[1].indexCount);
        var exHeld = Mesh.AcquireReadOnlyMeshData(ex);
        var exHt = new NativeArray<Vector4>(6, Allocator.Temp); exHeld[0].GetTangents(exHt); var exHc = new NativeArray<Color>(6, Allocator.Temp); exHeld[0].GetColors(exHc);
        o.Write("held", exHt.ToArray(), exHc.ToArray());
        exHeld.Dispose();
        o.Write("flags", (int)MeshUpdateFlags.Default, (int)MeshUpdateFlags.DontValidateIndices, (int)MeshUpdateFlags.DontResetBoneBounds, (int)MeshUpdateFlags.DontNotifyMeshUsers, (int)MeshUpdateFlags.DontRecalculateBounds, (int)MeshUpdateFlags.DontValidateLodRanges);
        yield break;
    }
}
