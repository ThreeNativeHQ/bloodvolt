using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The 15 types of AC-2. test/assets/app/json.blood declares the same types with the same values.
public static class Json {
    [Serializable] public class Numbers { public int a = 7; public int b = -3; public long c = 9007199254740993; public uint d = 4000000000; public byte e = 200; public short f = -12000; public bool g = true; public bool h; }
    [Serializable] public class Floats { public float a = 1f; public float b = 0.1f; public float c = -2.5f; public float d = 1e20f; public float e = 1.5e-7f; public float f = 100000000f; public float g; public double h = 0.1; public double i = 1e300; public float j = 3.14159274f; public float k = float.NaN; public float l = float.PositiveInfinity; public float m = -0f; }
    [Serializable] public class Text { public string a = "plain"; public string b = "quote \" back \\ slash / line\nnext\ttab\r\b\f"; public string c = "é 漢 \u0001 \u001f"; public string d = ""; }
    [Serializable] public class Vectors { public Vector2 v2 = new Vector2(1, 2.5f); public Vector3 v3 = new Vector3(-1, 0, 0.1f); public Vector4 v4 = new Vector4(1, 2, 3, 4); public Quaternion q = new Quaternion(0, 0.70710677f, 0, 0.70710677f); public Color color = new Color(0.25f, 0.5f, 1, 0.75f); public Vector2Int i2 = new Vector2Int(3, -4); public Vector3Int i3 = new Vector3Int(5, 6, 7); }
    [Serializable] public class Boxes { public Rect rect = new Rect(1, 2, 3, 4); public Bounds bounds = new Bounds(new Vector3(1, 2, 3), new Vector3(4, 5, 6)); public Color32 color32 = new Color32(1, 2, 3, 4); }
    public enum Kind { Idle, Run, Jump = 5 }
    [Serializable] public class Enums { public Kind a = Kind.Jump; public Kind b; }
    [Serializable] public class Item { public string name = "sword"; public int count = 2; }
    [Serializable] public class Bag { public Item item = new Item(); public int gold = 10; }
    [Serializable] public class Arrays { public int[] ints = { 1, 2, 3 }; public float[] empty = new float[0]; public string[] words = { "a", "b" }; public bool[] flags = { true, false }; }
    [Serializable] public class Lists { public List<Item> items = new List<Item> { new Item(), new Item { name = "bow", count = 1 } }; public List<Vector3> points = new List<Vector3> { Vector3.up }; public List<int> none = new List<int>(); }
    [Serializable] public struct Point { public int x; public int y; }
    [Serializable] public class Structs { public Point origin; public Point[] path = { new Point { x = 1, y = 2 } }; }
    [Serializable] public class Deep { public Bag bag = new Bag(); public List<Bag> bags = new List<Bag> { new Bag() }; }
    [Serializable] public class Hidden { public int shown = 1; private int hidden = 2; [NonSerialized] public int skipped = 3; public int Property { get { return hidden; } } public static int shared = 4; public const int Constant = 5; }
    [Serializable] public class Empty { }

    public class Player : MonoBehaviour { public int health = 100; public float speed = 5.5f; public string title = "hero"; public Vector3 spawn = new Vector3(0, 1, 0); public List<int> scores = new List<int> { 4, 5 }; public Item held = new Item(); }

    static void Both(Oracle o, string key, object value) {
        o.Write(key, JsonUtility.ToJson(value));
        o.Write(key + ".pretty", JsonUtility.ToJson(value, true));
    }
    static void Back<T>(Oracle o, string key, string json) {
        try { o.Write(key, JsonUtility.ToJson(JsonUtility.FromJson<T>(json))); }
        catch (Exception e) { o.Write(key, "throws " + e.GetType().Name); }
    }

    public static IEnumerator Run(Oracle o) {
        o.Write("#json", 0);
        object[] all = { new Numbers(), new Floats(), new Text(), new Vectors(), new Boxes(), new Enums(), new Item(), new Bag(), new Arrays(), new Lists(), new Point { x = 3, y = 4 }, new Structs(), new Deep(), new Hidden(), new Empty() };
        for (int i = 0; i < all.Length; i++) {
            var key = "t" + i;
            Both(o, key, all[i]);
            // Read the text back into a new value and write it again.
            var again = JsonUtility.FromJson(JsonUtility.ToJson(all[i]), all[i].GetType());
            o.Write(key + ".back", JsonUtility.ToJson(again));
        }
        Back<Bag>(o, "from.missing", "{\"gold\":3}");
        Back<Bag>(o, "from.unknown", "{\"gold\":3,\"other\":{\"a\":[1,2]},\"item\":{\"count\":9}}");
        Back<Bag>(o, "from.empty", "{}");
        Back<Bag>(o, "from.space", " {\n \"gold\" : 4 , \"item\" : { \"name\" : \"x\\u0041\\n\" } } ");
        Back<Bag>(o, "from.null", "{\"item\":null,\"gold\":null}");
        Back<Bag>(o, "from.wrong", "{\"gold\":\"12\",\"item\":5}");
        Back<Numbers>(o, "from.numbers", "{\"a\":2.9,\"b\":-2.9,\"e\":300,\"g\":0,\"h\":1,\"d\":-1,\"f\":1e3}");
        Back<Floats>(o, "from.floats", "{\"a\":2,\"b\":\"NaN\",\"c\":1E+2,\"d\":-Infinity,\"e\":NaN}");
        Back<Enums>(o, "from.enums", "{\"a\":1,\"b\":77}");
        Back<Arrays>(o, "from.arrays", "{\"ints\":[9],\"words\":null,\"flags\":[]}");
        Back<Bag>(o, "from.duplicate", "{\"gold\":1,\"gold\":2}");
        Back<Bag>(o, "from.case", "{\"GOLD\":1}");
        Back<Bag>(o, "from.trailing", "{\"gold\":1}x");
        Back<Bag>(o, "from.broken", "{\"gold\":1");
        Back<Bag>(o, "from.array", "[1,2]");
        Back<Bag>(o, "from.text", "nonsense");
        Back<Bag>(o, "from.blank", "");

        Back<Item>(o, "from.nullString", "{\"name\":null,\"count\":\"x7\"}");
        Back<Item>(o, "from.numberString", "{\"name\":5,\"count\":true}");
        Back<Item>(o, "from.fraction", "{\"name\":true,\"count\":\"3.9\"}");
        Back<Numbers>(o, "from.boolString", "{\"g\":\"false\",\"h\":\"true\",\"a\":\" 12abc\",\"b\":\"-4\"}");
        Back<Vectors>(o, "from.nullStruct", "{\"v3\":null,\"v2\":{\"y\":9},\"color\":5}");
        Back<Lists>(o, "from.elements", "{\"items\":[{\"count\":7},null,5],\"points\":[null,{\"x\":2}],\"none\":[null,\"3\",2.5]}");
        Back<Structs>(o, "from.points", "{\"path\":[{\"y\":1},{}],\"origin\":{\"x\":5}}");
        Back<Arrays>(o, "from.notArray", "{\"ints\":5,\"words\":{},\"flags\":\"x\"}");
        Back<Bag>(o, "from.nested", "{\"gold\":[1],\"item\":[1]}");
        Back<Floats>(o, "from.bigint", "{\"a\":123456789012345678901234567890,\"b\":-0,\"c\":.5}");
        Back<Bag>(o, "from.comma", "{\"gold\":1,}");
        Back<Bag>(o, "from.comment", "{/*x*/\"gold\":1}");

        var bag = new Bag { gold = 99 };
        JsonUtility.FromJsonOverwrite("{\"item\":{\"count\":8}}", bag);
        o.Write("overwrite.bag", JsonUtility.ToJson(bag));
        var player = new GameObject("p").AddComponent<Player>();
        Both(o, "script", player);
        JsonUtility.FromJsonOverwrite("{\"health\":40,\"scores\":[7,8,9],\"held\":{\"name\":\"axe\"},\"spawn\":{\"y\":6}}", player);
        o.Write("overwrite.script", JsonUtility.ToJson(player));
        yield break;
    }
}
