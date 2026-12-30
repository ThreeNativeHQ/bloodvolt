using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Data {
    static void Get(Oracle o, string key, string name) {
        o.Write(key, PlayerPrefs.HasKey(name), PlayerPrefs.GetInt(name), PlayerPrefs.GetFloat(name), PlayerPrefs.GetString(name),
            PlayerPrefs.GetInt(name, -5), PlayerPrefs.GetFloat(name, -1.5f), PlayerPrefs.GetString(name, "d"));
    }
    public static IEnumerator Run(Oracle o) {
        o.Write("#prefs", 0);
        PlayerPrefs.DeleteAll();
        Get(o, "none", "k");
        PlayerPrefs.SetInt("i", 42);
        PlayerPrefs.SetFloat("f", 2.75f);
        PlayerPrefs.SetString("s", "héllo\nworld");
        PlayerPrefs.SetString("e", "");
        Get(o, "int", "i");
        Get(o, "float", "f");
        Get(o, "string", "s");
        Get(o, "emptyString", "e");
        PlayerPrefs.SetString("i", "now a string");
        Get(o, "retyped", "i");
        PlayerPrefs.SetInt("", 3);
        Get(o, "emptyKey", "");
        PlayerPrefs.SetInt("Case", 1);
        o.Write("case", PlayerPrefs.HasKey("case"), PlayerPrefs.HasKey("Case"));
        PlayerPrefs.Save();
        PlayerPrefs.DeleteKey("f");
        Get(o, "deleted", "f");
        PlayerPrefs.DeleteKey("missing");
        o.Write("kept", PlayerPrefs.HasKey("s"), PlayerPrefs.HasKey("i"));
        PlayerPrefs.DeleteAll();
        o.Write("cleared", PlayerPrefs.HasKey("s"), PlayerPrefs.HasKey("i"), PlayerPrefs.HasKey("Case"));
        o.Write("new", new PlayerPrefs().GetType().Name);

        o.Write("#text", 0);
        Text(o, "new", new TextAsset());
        Text(o, "string", new TextAsset("héllo\nworld"));
        Text(o, "empty", new TextAsset(""));
        Text(o, "bytes", new TextAsset(new ReadOnlySpan<byte>(new byte[] { 0xef, 0xbb, 0xbf, 65, 66, 0, 67, 255 })));
        o.Write("name", new TextAsset("x").name);
        var data = new TextAsset(new ReadOnlySpan<byte>(new byte[] { 1, 0, 0, 0, 2, 0, 0, 0 })).GetData<int>();
        o.Write("data", data.Length, data[0], data[1]);
        try { new TextAsset("abc").GetData<int>(); o.Write("data.odd", "ok"); }
        catch (ArgumentException) { o.Write("data.odd", "ArgumentException"); }
        yield break;
    }
    static void Text(Oracle o, string key, TextAsset t) {
        var bytes = new List<int>(); foreach (var b in t.bytes) bytes.Add(b);
        o.Write("text." + key, t.text, bytes, t.dataSize, t.ToString() == t.text);
    }
}
