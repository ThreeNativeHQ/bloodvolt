// Font, TextGenerator, TextMesh and CharacterInfo values with the font NotoSans-Regular.ttf.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Text {
    static void Info(Oracle o, string key, Font f, char ch, int size, FontStyle style) {
        CharacterInfo ci = default;
        var ok = f.GetCharacterInfo(ch, out ci, size, style);
        o.Write(key, ok, ci.index, ci.advance, ci.bearing, ci.glyphWidth, ci.glyphHeight, ci.minX, ci.maxX, ci.minY, ci.maxY, ci.size, (int)ci.style,
            ci.uvBottomLeft, ci.uvBottomRight, ci.uvTopLeft, ci.uvTopRight);
    }
    static TextGenerationSettings Set(Font f) {
        return new TextGenerationSettings {
            font = f, color = Color.white, fontSize = 16, lineSpacing = 1, fontStyle = FontStyle.Normal,
            textAnchor = TextAnchor.UpperLeft, generationExtents = new Vector2(200, 100), pivot = new Vector2(0, 0.5f),
            horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
            richText = false, scaleFactor = 1, alignByGeometry = false, updateBounds = true,
            generateOutOfBounds = false, resizeTextForBestFit = false, resizeTextMinSize = 1, resizeTextMaxSize = 40
        };
    }
    static int[] C32(Color32 c) { return new[] { (int)c.r, (int)c.g, (int)c.b, (int)c.a }; }
    static void Report(Oracle o, string key, TextGenerator g, string str, TextGenerationSettings s) {
        var ok = g.Populate(str, s);
        var q = g.rectExtents;
        var verts = g.verts; var chars = g.characters; var lines = g.lines;
        o.Write(key, ok, g.lineCount, g.characterCount, g.characterCountVisible, g.vertexCount, g.fontSizeUsedForBestFit,
            q.x, q.y, q.width, q.height, g.GetPreferredWidth(str, s), g.GetPreferredHeight(str, s),
            verts.Count, chars.Count, lines.Count);
        if (verts.Count > 0) o.Write(key + ".v0", verts[0].position, C32(verts[0].color), verts[0].uv0, verts[0].normal, verts[0].tangent);
        if (verts.Count > 1) o.Write(key + ".v1", verts[1].position, C32(verts[1].color), verts[1].uv0);
        if (verts.Count > 2) o.Write(key + ".v2", verts[2].position, C32(verts[2].color), verts[2].uv0);
        if (verts.Count > 3) o.Write(key + ".v3", verts[3].position, C32(verts[3].color), verts[3].uv0);
        var cs = new List<object>();
        for (int i = 0; i < chars.Count && i < 8; i++) { cs.Add(chars[i].cursorPos); cs.Add(chars[i].charWidth); }
        o.Write(key + ".chars", cs.ToArray());
        var ls = new List<object>();
        for (int i = 0; i < lines.Count && i < 6; i++) { ls.Add(lines[i].startCharIdx); ls.Add(lines[i].height); ls.Add(lines[i].topY); ls.Add(lines[i].leading); }
        o.Write(key + ".lines", ls.ToArray());
    }
    static void OnRebuilt(Font f) { }
    public static IEnumerator Run(Oracle o) {
        o.Write("#text", 0);
        var font = Resources.Load<Font>("NotoSans-Regular");
        o.Write("font.loaded", font != null);
        if (font == null) yield break;
        o.Write("font.props", font.fontSize, font.ascent, font.lineHeight, font.dynamic, font.material != null, font.fontNames.Length, font.characterInfo.Length);
        o.Write("font.has", font.HasCharacter('A'), font.HasCharacter('g'), font.HasCharacter('0'), font.HasCharacter(' '), font.HasCharacter('e'), font.HasCharacter('\u00e9'), font.HasCharacter('\u03a9'), font.HasCharacter('\u4e2d'));
        o.Write("font.maxverts", Font.GetMaxVertsForString("Hello\nWorld"), Font.GetMaxVertsForString(""), Font.GetMaxVertsForString("a"));
        Font.textureRebuilt += OnRebuilt;
        Font.textureRebuilt -= OnRebuilt;
        font.RequestCharactersInTexture("Hello World 0123456789", 16, FontStyle.Normal);
        font.RequestCharactersInTexture("Hello", 16);
        font.RequestCharactersInTexture("Hello");
        Info(o, "ci.H", font, 'H', 16, FontStyle.Normal);
        Info(o, "ci.e", font, 'e', 16, FontStyle.Normal);
        Info(o, "ci.l", font, 'l', 16, FontStyle.Normal);
        Info(o, "ci.o", font, 'o', 16, FontStyle.Normal);
        Info(o, "ci.space", font, ' ', 16, FontStyle.Normal);
        Info(o, "ci.W", font, 'W', 16, FontStyle.Normal);
        Info(o, "ci.1", font, '1', 16, FontStyle.Normal);
        Info(o, "ci.g", font, 'g', 16, FontStyle.Normal);
        Info(o, "ci.H32", font, 'H', 32, FontStyle.Normal);
        Info(o, "ci.Hbold", font, 'H', 16, FontStyle.Bold);
        Info(o, "ci.Hmissing", font, '\u4e2d', 16, FontStyle.Normal);

        var g = new TextGenerator();
        var s = Set(font);
        Report(o, "gen.hello", g, "Hello", s);
        Report(o, "gen.world", g, "Hello World", s);
        var wrap = Set(font); wrap.generationExtents = new Vector2(60, 100);
        Report(o, "gen.wrap", g, "Hello World again", wrap);
        Report(o, "gen.lines", g, "A\nB\nC", s);
        Report(o, "gen.empty", g, "", s);
        var center = Set(font); center.textAnchor = TextAnchor.MiddleCenter; center.pivot = new Vector2(0.5f, 0.5f); center.generationExtents = new Vector2(200, 100);
        Report(o, "gen.center", g, "Hello", center);
        var lower = Set(font); lower.textAnchor = TextAnchor.LowerRight; lower.pivot = new Vector2(1, 0); lower.generationExtents = new Vector2(200, 100);
        Report(o, "gen.lower", g, "Hello", lower);
        var big = Set(font); big.fontSize = 32;
        Report(o, "gen.big", g, "Hello", big);
        var scale = Set(font); scale.scaleFactor = 2;
        Report(o, "gen.scale", g, "Hello", scale);
        var spacing = Set(font); spacing.lineSpacing = 2; spacing.generationExtents = new Vector2(200, 100);
        Report(o, "gen.spacing", g, "A\nB", spacing);
        var overflow = Set(font); overflow.horizontalOverflow = HorizontalWrapMode.Overflow; overflow.generationExtents = new Vector2(20, 100);
        Report(o, "gen.overflow", g, "Hello World", overflow);
        var truncate = Set(font); truncate.verticalOverflow = VerticalWrapMode.Truncate; truncate.generationExtents = new Vector2(200, 20);
        Report(o, "gen.truncate", g, "A\nB\nC", truncate);
        var best = Set(font); best.resizeTextForBestFit = true; best.generationExtents = new Vector2(60, 40);
        Report(o, "gen.best", g, "Hello World", best);
        var color = Set(font); color.color = new Color(1, 0.5f, 0.25f, 0.75f);
        Report(o, "gen.color", g, "Hi", color);
        // GetVertices, GetCharacters, GetLines and the arrays.
        var gl = new List<UIVertex>(); var gc = new List<UICharInfo>(); var gll = new List<UILineInfo>();
        g.Populate("Hi", s);
        g.GetVertices(gl); g.GetCharacters(gc); g.GetLines(gll);
        var va = g.GetVerticesArray(); var ca = g.GetCharactersArray(); var la = g.GetLinesArray();
        o.Write("gen.gets", gl.Count, gc.Count, gll.Count, va.Length, ca.Length, la.Length, gl.Count == va.Length, gll.Count == la.Length);
        g.Invalidate();
        o.Write("gen.invalid", g.lineCount, g.characterCount, g.vertexCount);
        var errGo = new GameObject("err");
        o.Write("gen.errors", g.PopulateWithErrors("Hello", s, errGo), g.PopulateWithErrors("", s, errGo));
        Object.Destroy(errGo);
        var eq1 = Set(font); var eq2 = Set(font); var eq3 = Set(font); eq3.fontSize = 20;
        o.Write("settings.equals", eq1.Equals(eq2), eq1.Equals(eq3));

        // TextMesh.
        var tmGo = new GameObject("tm");
        var tm = tmGo.AddComponent<TextMesh>();
        o.Write("tm.def", tm.text, tm.fontSize, (int)tm.fontStyle, tm.lineSpacing, (int)tm.anchor, (int)tm.alignment, tm.characterSize, tm.color, tm.richText, tm.tabSize, tm.offsetZ, tm.font == null);
        tm.text = "Hi"; tm.font = font; tm.fontSize = 20; tm.fontStyle = FontStyle.Bold; tm.lineSpacing = 1.5f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.characterSize = 0.5f;
        tm.color = new Color(1, 0.5f, 0.25f, 0.75f); tm.richText = true; tm.tabSize = 6; tm.offsetZ = 0.25f;
        yield return null;
        o.Write("tm.set", tm.text, tm.font == font, tm.fontSize, (int)tm.fontStyle, tm.lineSpacing, (int)tm.anchor, (int)tm.alignment, tm.characterSize, tm.color, tm.richText, tm.tabSize, tm.offsetZ);
        var mf = tmGo.GetComponent<MeshFilter>();
        var mr = tmGo.GetComponent<MeshRenderer>();
        o.Write("tm.parts", mf != null, mr != null);
        if (mf != null && mf.sharedMesh != null) o.Write("tm.mesh", mf.sharedMesh.vertexCount, mf.sharedMesh.subMeshCount);
        Object.Destroy(tmGo);
        yield return null;
    }
}
