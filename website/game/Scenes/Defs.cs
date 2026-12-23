// Fills definition objects from the building data of the mod.
using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

internal static partial class Defs
{
    private sealed record Node(string Name, string Class, string Value, Node[] Children);
    private static Node N(string name, string type, string value, params Node[] children) => new(name, type, value, children);

    internal static void Load()
    {
        foreach (var node in Data())
        {
            if (node.Name != "ThingDef")
            {
                // Other definitions of the mod, such as the color of a milking product.
                var type = Find(node.Name);
                var other = Fill(Activator.CreateInstance(type), node);
                typeof(DefDatabase<>).MakeGenericType(type).GetMethod("Add").Invoke(null, [other]);
                continue;
            }
            var def = (ThingDef)Fill(new ThingDef(), node);
            def.maxHitPoints = (int)float.Parse(node.Children.First(c => c.Name == "statBases").Children.First(c => c.Name == "MaxHitPoints").Value, CultureInfo.InvariantCulture);
            DefDatabase<ThingDef>.Add(def);
        }
    }

    private static object Fill(object target, Node node)
    {
        foreach (var c in node.Children)
            if (target.GetType().GetField(c.Name, (BindingFlags)52) is { } field && !(c.Value == "" && c.Children.Length == 0))
                field.SetValue(target, Read(field.FieldType, c));
        return target;
    }

    private static object Read(Type type, Node n)
    {
        string s = n.Value;
        if (type == typeof(string)) return s;
        if (type == typeof(int)) return int.Parse(s, CultureInfo.InvariantCulture);
        if (type == typeof(float)) return float.Parse(s, CultureInfo.InvariantCulture);
        if (type == typeof(bool)) return bool.Parse(s);
        if (type.IsEnum) return Enum.TryParse(type, s, out object value) ? value : Activator.CreateInstance(type);
        if (type == typeof(Type)) return Find(s);
        if (type == typeof(Shader)) return new Shader(s);
        if (type == typeof(ThingDef)) return Goods.Get(s);
        if (type == typeof(WorkTypeDef)) { if (DefDatabase<WorkTypeDef>.Named(s) == null) DefDatabase<WorkTypeDef>.Add(new() { defName = s, label = s }); return DefDatabase<WorkTypeDef>.Named(s); }
        if (type == typeof(ShaderTypeDef)) return DefDatabase<ShaderTypeDef>.GetNamed(s);
        if (typeof(BuildableDef).IsAssignableFrom(type)) return null;
        if (type == typeof(FloatRange)) { var v = Numbers(s); return new FloatRange(v[0], v[^1]); }
        if (type == typeof(IntVec2)) { var v = Numbers(s); return new IntVec2((int)v[0], (int)v[1]); }
        if (type == typeof(Vector2)) { var v = Numbers(s); return new Vector2(v[0], v[^1]); }
        if (type == typeof(Vector3)) { var v = Numbers(s); return new Vector3(v[0], v[1], v[2]); }
        if (type == typeof(Color)) { var v = Numbers(s); if (v.Any(p => p > 1)) v = v.Select(p => Math.Min(1, p / 255)).ToArray(); return new Color(v[0], v[1], v[2], v.Length > 3 ? v[3] : 1); }
        if (type == typeof(ColorInt)) { var v = Numbers(s); return new ColorInt((int)v[0], (int)v[1], (int)v[2], (int)v[3]); }
        if (type == typeof(ProjectRimFactory.Common.BonusYieldList)) return new ProjectRimFactory.Common.BonusYieldList(
            float.Parse(n.Children.First(c => c.Name == "Chance").Value, CultureInfo.InvariantCulture), n.Children.Where(c => c.Name != "Chance").Select(c => (Goods.Get(c.Name),
                float.Parse(c.Children.First(a => a.Name == "Weight").Value, CultureInfo.InvariantCulture), int.Parse(c.Children.First(a => a.Name == "Count").Value))).ToArray());
        if (typeof(IList).IsAssignableFrom(type))
        {
            var list = (IList)Activator.CreateInstance(type);
            var item = type.GetGenericArguments()[0];
            foreach (var li in n.Children)
            {
                string name = li.Class ?? li.Children.FirstOrDefault(c => c.Name == "compClass")?.Value;
                if (name != null && Unused.Contains(name.Split('.').Last())) continue;
                if (li.Name != "li" && item.GetField("name") is { } title)
                {
                    // Some lists of the mod use the element name as a key.
                    var entry = Fill(Activator.CreateInstance(item), li);
                    title.SetValue(entry, li.Name);
                    list.Add(entry);
                    continue;
                }
                list.Add(li.Class != null ? Fill(Activator.CreateInstance(Find(li.Class)), li) : li.Children.Length > 0 ? Fill(Activator.CreateInstance(item), li) : Read(item, li));
            }
            return list;
        }
        return Fill(Activator.CreateInstance(type), n);
    }
    private static float[] Numbers(string s) => s.Trim('(', ')').Split(',', '~').Select(p => float.Parse(p, CultureInfo.InvariantCulture)).ToArray();

    // The game accepts names without a namespace for its own types.
    private static Type Find(string name)
    {
        var assembly = typeof(Defs).Assembly;
        var type = assembly.GetType(name) ?? assembly.GetType("RimWorld." + name) ?? assembly.GetType("Verse." + name);
        if (type == null && name.Split('.').Last().StartsWith("Graphic_")) return typeof(Graphic);
        // Only the site's own scenes build anything, so most rules for building sites are not needed.
        if (type == null && name.Split('.').Last().StartsWith("PlaceWorker_")) return null;
        return type ?? throw new TypeLoadException($"The scene has no {name}. Add it to sources.json or to its unusedParts.");
    }
}
