using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;

// The files are in the folder Resources next to this case.
public static class Files {
    static object[] Names(Object[] all) => all.Select(a => (object)a.name).ToArray();
    static string Of(Object a) => a == null ? "null" : a.GetType().Name + " " + a.name;
    public static IEnumerator Run(Oracle o) {
        o.Write("#resources", 0);
        o.Write("load", new object[] { Of(Resources.Load("hello")), Of(Resources.Load("data")), Of(Resources.Load("raw")), Of(Resources.Load("sub/a")), Of(Resources.Load("sub/deep/c")) });
        o.Write("load.none", new object[] { Of(Resources.Load("missing")), Of(Resources.Load("hello.txt")), Of(Resources.Load("sub")), Of(Resources.Load("")), Of(Resources.Load("/hello")), Of(Resources.Load("Resources/hello")), Of(Resources.Load("sub\\a")) });
        o.Write("load.case", new object[] { Of(Resources.Load("HELLO")), Of(Resources.Load("sub/mixed")), Of(Resources.Load("SUB/Mixed")) });
        var hello = Resources.Load<TextAsset>("hello");
        o.Write("text", hello.name, hello.text, hello.dataSize);
        o.Write("bytes", Resources.Load<TextAsset>("raw").bytes.Select(b => (object)(int)b).ToArray());
        var dot = Resources.Load<Texture2D>("dot");
        o.Write("texture", dot.name, dot.width, dot.height);
        o.Write("same", new object[] { Of(Resources.Load<TextAsset>("same")), Of(Resources.Load<Texture2D>("same")), Of(Resources.Load<Texture>("same")), Of(Resources.Load<TextAsset>("dot")), Of(Resources.Load<Texture2D>("hello")) });
        o.Write("instance", Resources.Load("hello") == hello, Resources.Load<Texture2D>("dot") == dot);
        o.Write("all.sub", Names(Resources.LoadAll<TextAsset>("sub")));
        o.Write("all.upper", Names(Resources.LoadAll<TextAsset>("SUB")));
        o.Write("all.slash", Names(Resources.LoadAll<TextAsset>("sub/")));
        o.Write("all.file", Names(Resources.LoadAll<TextAsset>("hello")));
        o.Write("all.none", Resources.LoadAll("missing").Length, Resources.LoadAll<Texture2D>("sub").Length);
        o.Write("all.textures", Names(Resources.LoadAll<Texture2D>("")));
        var request = Resources.LoadAsync<TextAsset>("hello");
        o.Write("async.now", request.isDone);
        yield return request;
        o.Write("async.after", request.isDone, request.progress, Of(request.asset), (request.asset as TextAsset).text);
        var missing = Resources.LoadAsync("missing");
        yield return missing;
        o.Write("async.missing", missing.isDone, Of(missing.asset));
        var empty = new ResourceRequest();
        try { o.Write("request.new", Of(empty.asset)); }
        catch (System.ArgumentNullException) { o.Write("request.new", "throws ArgumentNullException"); }
        o.Write("made", new Resources().GetType().Name);
        var spare = Resources.Load<TextAsset>("sub/b");
        Resources.UnloadAsset(spare);
        var again = Resources.Load<TextAsset>("sub/b");
        o.Write("unload", spare == null, again == null, again == spare, again.text);
        var unused = Resources.UnloadUnusedAssets();
        yield return unused;
        o.Write("unused", unused.isDone, unused.progress);
        var go = new GameObject("seen");
        var hidden = new GameObject("hidden");
        hidden.SetActive(false);
        o.Write("find", Resources.FindObjectsOfTypeAll<GameObject>().Count(g => g.name == "seen" || g.name == "hidden"),
            Resources.FindObjectsOfTypeAll<TextAsset>().Any(t => t == hello), Resources.FindObjectsOfTypeAll<Texture2D>().Any(t => t == dot));
        var id = go.GetEntityId();
        o.Write("entity", Resources.EntityIdIsValid(id), Resources.EntityIdIsValid(default(EntityId)), Of(Resources.EntityIdToObject(id)), Of(Resources.EntityIdToObject(default(EntityId))), Resources.EntityIdIsValid(hello.GetEntityId()), Of(Resources.EntityIdToObject(hello.GetEntityId())));
        var gone = new GameObject("gone").GetEntityId();
        Object.DestroyImmediate(Resources.EntityIdToObject(gone));
        var ids = new NativeArray<EntityId>(3, Allocator.Temp);
        ids[0] = id; ids[1] = gone; ids[2] = hello.GetEntityId();
        var list = new List<Object> { go, go, go, go };
        Resources.EntityIdsToObjectList(ids, list);
        o.Write("entity.list", list.Select(a => (object)Of(a)).ToArray());
        var valid = new NativeArray<bool>(3, Allocator.Temp);
        Resources.EntityIdsToValidArray(ids, valid);
        o.Write("entity.valid", valid[0], valid[1], valid[2]);
        var flags = new bool[3];
        Resources.EntityIdsToValidArray(new System.ReadOnlySpan<EntityId>(new[] { gone, id, default(EntityId) }), new System.Span<bool>(flags));
        o.Write("entity.span", flags[0], flags[1], flags[2]);
        foreach (var name in new[] { "Cube.fbx", "New-Sphere.fbx", "New-Capsule.fbx", "New-Cylinder.fbx", "New-Plane.fbx", "Quad.fbx" }) {
            var mesh = Resources.GetBuiltinResource<Mesh>(name);
            o.Write("builtin." + name, mesh.name, mesh.vertexCount, mesh.triangles.Length, mesh.bounds.size);
        }
        Object.Destroy(go);
        Object.Destroy(hidden);

        o.Write("#audio", 0);
        foreach (var name in new[] { "pcm16", "pcm8", "float", "aiff", "flac", "vorbis", "mpeg" }) {
            var clip = Resources.Load<AudioClip>("audio/" + name);
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            o.Write("audio." + name, clip.name, clip.samples, clip.channels, clip.frequency, clip.length);
            // 64 samples across the clip.
            o.Write("audio." + name + ".data", Enumerable.Range(0, 64).Select(i => (object)data[(data.Length - 1) * i / 63]).ToArray());
        }
        var tone = Resources.Load<AudioClip>("audio/pcm16");
        o.Write("audio.object", Of(Resources.Load("audio/pcm16")), Resources.Load<AudioClip>("AUDIO/PCM16") == tone, Resources.Load<AudioClip>("hello") == null,
            (Resources.Load("audio/pcm16") as AudioClip) == tone, Resources.EntityIdIsValid(tone.GetEntityId()), Of(Resources.EntityIdToObject(tone.GetEntityId())));
        o.Write("audio.all", Names(Resources.LoadAll<AudioClip>("audio")));
        o.Write("audio.found", Resources.FindObjectsOfTypeAll<AudioClip>().Any(c => c == tone));
    }
}
