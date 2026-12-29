// Lists the public runtime API of UnityEngine: names, parameters and defaults only. No Unity code and no documentation text.
// tools/inventory/run writes api/unity/api.json.
using System.Reflection; using System.Runtime.Loader; using System.Text.Json;
var dir = args[0]; var data = Path.GetFullPath(Path.Combine(dir, "../.."));
var roots = new[] { dir, Path.Combine(data, "NetStandard/ref/2.1.0"), Path.Combine(data, "MonoBleedingEdge/lib/mono/unityjit-linux") };
AssemblyLoadContext.Default.Resolving += (c, n) => roots.Select(r => Path.Combine(r, n.Name + ".dll")).Where(File.Exists).Select(c.LoadFromAssemblyPath).FirstOrDefault();
static bool Old(MemberInfo m) { try { return m.CustomAttributes.Any(a => a.AttributeType.Name == "ObsoleteAttribute"); } catch { return false; } }
static bool Hidden(MemberInfo m) { try { return m.CustomAttributes.Any(a => a.AttributeType.Name == "EditorBrowsableAttribute"); } catch { return false; } }
static string T(Type t) { try { if (t.IsByRef) t = t.GetElementType(); if (t.IsArray) return T(t.GetElementType()) + "[]"; if (t.IsGenericType) return t.Name.Split('`')[0] + "<" + string.Join(",", t.GetGenericArguments().Select(T)) + ">"; return t.Name; } catch { return "?"; } }
static string P(ParameterInfo p) => (p.IsOut ? "out " : p.ParameterType.IsByRef ? "ref " : p.CustomAttributes.Any(a => a.AttributeType.Name == "ParamArrayAttribute") ? "..." : "") + p.Name + (p.IsOptional ? "?" : "") + ":" + T(p.ParameterType);
var all = new List<object>(); const BindingFlags F = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
foreach (var file in Directory.GetFiles(dir, "UnityEngine.*Module.dll").OrderBy(f => f)) {
  Type[] types; try { types = AssemblyLoadContext.Default.LoadFromAssemblyPath(file).GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
  var module = Path.GetFileNameWithoutExtension(file).Replace("UnityEngine.", "").Replace("Module", "");
  foreach (var t in types.Where(t => t.IsVisible && (t.Namespace ?? "").StartsWith("UnityEngine")).OrderBy(t => t.FullName)) try {
    if (Old(t)) continue;
    var m = new SortedDictionary<string, object>(StringComparer.Ordinal);
    if (t.IsEnum) foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => !Old(f))) m[f.Name] = new { k = "value", v = f.GetRawConstantValue().ToString() };
    else {
      foreach (var g in t.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Where(c => !Old(c)).GroupBy(c => "new")) m["new"] = new { k = "new", s = g.Select(c => string.Join(", ", c.GetParameters().Select(P))).ToArray() };
      foreach (var p in t.GetProperties(F).Where(p => !Old(p) && !Hidden(p))) { var a = p.GetGetMethod() ?? p.GetSetMethod(); m[p.GetIndexParameters().Length > 0 ? "this[]" : p.Name] = new { k = "property", st = a.IsStatic, w = p.GetSetMethod() != null, t = T(p.PropertyType) }; }
      foreach (var f in t.GetFields(F).Where(f => !Old(f) && !Hidden(f))) m[f.Name] = new { k = "field", st = f.IsStatic, w = !f.IsInitOnly && !f.IsLiteral, t = T(f.FieldType) };
      foreach (var e in t.GetEvents(F).Where(e => !Old(e))) m[e.Name] = new { k = "event", st = e.GetAddMethod().IsStatic, t = T(e.EventHandlerType) };
      foreach (var g in t.GetMethods(F).Where(x => (!x.IsSpecialName || x.Name.StartsWith("op_")) && !Old(x) && !Hidden(x) && !(x.IsVirtual && x.GetBaseDefinition() != x && x.Name is "Equals" or "GetHashCode" or "ToString" or "Finalize")).GroupBy(x => x.Name))
        m[g.Key] = new { k = "method", st = g.First().IsStatic, r = T(g.First().ReturnType), s = g.Select(x => (x.IsGenericMethodDefinition ? "<" + string.Join(",", x.GetGenericArguments().Select(a => a.Name)) + ">" : "") + string.Join(", ", x.GetParameters().Select(P))).Distinct().ToArray() };
    }
    all.Add(new { name = t.FullName.Replace('+', '.').Split('`')[0], module, kind = t.IsEnum ? "enum" : t.IsInterface ? "interface" : t.IsValueType ? "struct" : typeof(Delegate).IsAssignableFrom(t) ? "delegate" : "class", @base = t.BaseType == null ? null : T(t.BaseType), members = m });
  } catch (Exception e) { Console.Error.WriteLine($"{t.FullName}: {e.GetType().Name} {e.Message.Split('\n')[0]}"); }
}
File.WriteAllText(args[1], JsonSerializer.Serialize(all));
