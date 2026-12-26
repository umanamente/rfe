// A very small map simulation with the names of the game API. It contains only what the listed mod sources call.
// The rules of the machines are never repeated here. They come from the mod.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;

namespace Verse;

public struct IntVec2(int x, int z) { public static IntVec2 One => new(1, 1); public int x = x, z = z; public readonly int Area => x * z; public readonly Vector2 ToVector2() => new(x, z); public static IntVec2 operator +(IntVec2 a, IntVec2 b) => new(a.x + b.x, a.z + b.z); }

public struct IntVec3(int x, int y, int z) : IEquatable<IntVec3>
{
    public int x = x, y = y, z = z;
    public static IntVec3 North => new(0, 0, 1);
    public static IntVec3 East => new(1, 0, 0);
    public static IntVec3 South => new(0, 0, -1);
    public static IntVec3 West => new(-1, 0, 0);
    public static IntVec3 Invalid => new(-1000, -1000, -1000);
    public readonly bool IsValid => y >= 0;
    public readonly Vector3 ToVector3() => new(x, y, z);
    public readonly Vector3 ToVector3Shifted() => new(x + .5f, y, z + .5f);
    public readonly bool AdjacentToCardinal(IntVec3 o) => Math.Abs(x - o.x) + Math.Abs(z - o.z) == 1;
    public static IntVec3 operator +(IntVec3 a, IntVec3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static IntVec3 operator -(IntVec3 a, IntVec3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static bool operator ==(IntVec3 a, IntVec3 b) => a.Equals(b);
    public static bool operator !=(IntVec3 a, IntVec3 b) => !a.Equals(b);
    public readonly bool Equals(IntVec3 o) => x == o.x && z == o.z && y == o.y;
    public override readonly bool Equals(object o) => o is IntVec3 v && Equals(v);
    public override readonly int GetHashCode() => x * 4099 + z;
    public override readonly string ToString() => $"({x}, {z})";
}

public enum RotationDirection { None, Clockwise, Counterclockwise }

public struct Rot4(int value) : IEquatable<Rot4>
{
    private sbyte value = (sbyte)(value < 0 ? value : value & 3);
    public readonly int AsInt => value;
    public readonly byte AsByte => (byte)value;
    public readonly float AsAngle => value * 90;
    public readonly bool IsValid => value >= 0;
    public readonly bool IsHorizontal => value is 1 or 3;
    public static Rot4 North => new(0);
    public static Rot4 East => new(1);
    public static Rot4 South => new(2);
    public static Rot4 West => new(3);
    public static Rot4 Invalid => new(-1);
    public static Rot4 Random => new(Rand.Range(0, 4));
    public readonly Rot4 Opposite => new(value + 2);
    public readonly IntVec3 FacingCell => value switch { 0 => new(0, 0, 1), 1 => new(1, 0, 0), 2 => new(0, 0, -1), _ => new(-1, 0, 0) };
    public void Rotate(RotationDirection d) => value = (sbyte)((value + (d == RotationDirection.Clockwise ? 1 : 3)) & 3);
    public static Rot4 FromIntVec3(IntVec3 v) => v.z > 0 ? North : v.x > 0 ? East : v.z < 0 ? South : West;
    public readonly string ToStringHuman() => value.ToString();
    public static bool operator ==(Rot4 a, Rot4 b) => a.value == b.value;
    public static bool operator !=(Rot4 a, Rot4 b) => a.value != b.value;
    public readonly bool Equals(Rot4 o) => value == o.value;
    public override readonly bool Equals(object o) => o is Rot4 r && r == this;
    public override readonly int GetHashCode() => value;
}

public struct CellRect(int minX, int minZ, int width, int height)
{
    public int minX = minX, minZ = minZ, Width = width, Height = height;
    public readonly int maxX => minX + Width - 1;
    public readonly int maxZ => minZ + Height - 1;
    public readonly IntVec3 CenterCell => new(minX + Width / 2, 0, minZ + Height / 2);
    public readonly CellRect ExpandedBy(int n) => new(minX - n, minZ - n, Width + 2 * n, Height + 2 * n);
    public readonly bool Contains(IntVec3 c) => c.x >= minX && c.x <= maxX && c.z >= minZ && c.z <= maxZ;
    public readonly IntVec3 ClosestCellTo(IntVec3 c) => new(Math.Clamp(c.x, minX, maxX), 0, Math.Clamp(c.z, minZ, maxZ));
    public readonly int Area => Width * Height;
    public readonly IEnumerator<IntVec3> GetEnumerator() => Cells.GetEnumerator();
    public readonly IEnumerable<IntVec3> Cells
    {
        get { for (int z = minZ; z <= maxZ; z++) for (int x = minX; x <= maxX; x++) yield return new(x, 0, z); }
    }
}

public struct IntRange(int min, int max) { public int min = min, max = max; public readonly float Average => (min + max) / 2f; }
public static class GenTicks { public const int TickRareInterval = 250, TickLongInterval = 2000; public static int TicksGame => Find.TickManager.TicksGame; }
public static class GenDate { public const int TicksPerDay = 60000, TicksPerHour = 2500, TicksPerTwelfth = 300000; }
public struct FloatRange(float min, float max) { public float min = min, max = max; public readonly float Span => max - min; }

public static class Rand
{
    private static readonly Random Source = new(7);
    public static float Value => Source.NextSingle();
    public static bool Chance(float chance) => Value < chance;
    public static void PushState(int seed) { }
    public static void PopState() { }
    public static bool MTBEventOccurs(float mtb, float unit, float duration) => Value < duration / (mtb * unit);
    public static int Range(int min, int max) => max <= min ? min : Source.Next(min, max);
    public static float Range(float min, float max) => min + (max - min) * Value;
    public static float ValueSeeded(int seed) => new Random(seed).NextSingle();
    public static int RangeSeeded(int min, int max, int seed) => new Random(seed).Next(min, max);
}
public static class GenMath { public static int RoundRandom(float v) => (int)MathF.Floor(v) + (Rand.Value < v - MathF.Floor(v) ? 1 : 0); }
public static class Gen { public static int HashCombineInt(int a, int b) => HashCode.Combine(a * 397, b); }

public static class CellMath { public static IntVec3 ToIntVec3(this Vector3 v) => new((int)MathF.Floor(v.x), 0, (int)MathF.Floor(v.z)); }
public static class GenAdj
{
    public static readonly IntVec3[] CardinalDirections = [new(0, 0, 1), new(1, 0, 0), new(0, 0, -1), new(-1, 0, 0)];
    public static CellRect Rect(IntVec3 center, Rot4 rot, IntVec2 size)
    {
        if (rot.IsHorizontal) size = new(size.z, size.x);
        // The game turns even sizes about the cell under the pointer.
        if (size.x % 2 == 0 && rot.AsInt is 2 or 3 && size.x > 1 && size.x % 2 == 0) center.x--;
        if (size.z % 2 == 0 && rot.AsInt is 1 or 2) center.z--;
        return new(center.x - (size.x - 1) / 2, center.z - (size.z - 1) / 2, size.x, size.z);
    }
    public static IEnumerable<IntVec3> CellsOccupiedBy(IntVec3 center, Rot4 rot, IntVec2 size) => Rect(center, rot, size).Cells;
    public static IEnumerable<IntVec3> CellsOccupiedBy(Thing t) => t.OccupiedRect().Cells;
    public static IEnumerable<IntVec3> CellsAdjacent8Way(Thing t)
    {
        var inner = t.OccupiedRect();
        // Clockwise from the south-west corner, like the list of the game.
        var r = inner.ExpandedBy(1);
        for (int x = r.minX; x < r.maxX; x++) yield return new(x, 0, r.minZ);
        for (int z = r.minZ; z < r.maxZ; z++) yield return new(r.maxX, 0, z);
        for (int x = r.maxX; x > r.minX; x--) yield return new(x, 0, r.maxZ);
        for (int z = r.maxZ; z > r.minZ; z--) yield return new(r.minX, 0, z);
    }
    public static IEnumerable<IntVec3> CellsAdjacentCardinal(Thing t) =>
        CellsAdjacent8Way(t).Where(c => { var r = t.OccupiedRect(); return c.x >= r.minX && c.x <= r.maxX || c.z >= r.minZ && c.z <= r.maxZ; });
}
public static class GenRadial
{
    /// <summary>Cells in the order of their distance, as the game keeps them.</summary>
    public static readonly IntVec3[] RadialPattern = Enumerable.Range(0, 41 * 41).Select(i => new IntVec3(i % 41 - 20, 0, i / 41 - 20)).OrderBy(c => c.x * c.x + c.z * c.z).Where(c => c.x * c.x + c.z * c.z <= 400).ToArray();
    public static int NumCellsInRadius(float radius) { int n = 0; while (n < RadialPattern.Length && RadialPattern[n].x * RadialPattern[n].x + RadialPattern[n].z * RadialPattern[n].z <= radius * radius) n++; return n; }
    public static IEnumerable<IntVec3> RadialCellsAround(IntVec3 c, float radius, bool center)
    {
        int n = (int)radius;
        for (int z = -n; z <= n; z++) for (int x = -n; x <= n; x++)
            if (x * x + z * z <= radius * radius && (center || x != 0 || z != 0)) yield return new(c.x + x, 0, c.z + z);
    }
}

public enum AltitudeLayer { Terrain, Filth, Floor = Filth, Shadows = Filth, Gas, Building, BuildingOnTop, Item, ItemImportant, LayingPawn, PawnRope, Pawn, PawnUnused, MoteLow, Projectile, MoteOverheadLow, MoteOverhead, MetaOverlays }
public static class Altitudes
{
    public const float AltInc = .0375f;
    public static float AltitudeFor(this AltitudeLayer layer, float inc = 0) => (int)layer * .4f + inc * AltInc;
}

public enum ThingCategory { None, Pawn, Item, Building, Plant, Filth, Mote }
public enum TickerType { Normal, Never, Rare, Long }
public enum Traversability { Standable, PassThroughOnly, Impassable }
public enum SurfaceType { None, Item, Eat }
public enum DestroyMode { Vanish, KillFinalize, Deconstruct }
public enum DrawerType { None, RealtimeOnly, MapMeshOnly, MapMeshAndRealTime }
public enum DrawPhase { EnsureInitialized, ParallelPreDraw, Draw }
public enum LookMode { Undefined, Value, Deep, Reference, Def }
public enum Gender { None, Male, Female }
[Flags] public enum LinkFlags { None = 0, Rock = 1, Wall = 2 }
public enum CameraZoomRange { Closest, Close, Middle, Far, Furthest }
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public class UnsavedAttribute : Attribute { }
[AttributeUsage(AttributeTargets.Class)] public class StaticConstructorOnStartup : Attribute { }

public class Def { public string defName, label; public ushort shortHash; public string LabelCap => label.CapitalizeFirst(); }
public class DefModExtension { }
public class GraphicData
{
    public string texPath;
    public ShaderTypeDef shaderType;
    public ShaderValues shaderParameters;
    public bool ignoreThingDrawColor;
    public sealed class ShaderValues { public float _Design; }
    public Type graphicClass;
    public Vector2 drawSize = Vector2.one;
    public LinkFlags linkFlags;
    public bool drawRotated = true;
    public Vector3 drawOffset;
    private Graphic graphic;
    public Graphic Graphic => graphic ??= Make();
    private Graphic Make()
    {
        if (graphicClass != null && graphicClass.Assembly == typeof(Graphic).Assembly && graphicClass.Namespace != "Verse")
        {
            var own = (Graphic)Activator.CreateInstance(graphicClass);
            own.Init(new() { graphicData = this, path = texPath, color = color, colorTwo = Color.white, drawSize = drawSize, shader = shaderType?.Shader });
            return own;
        }
        var made = graphicClass == typeof(Graphic_Multi) ? new Graphic_Multi() : (Graphic)(graphicClass == typeof(Graphic_Random) ? new Graphic_Random() : new Graphic_Single());
        (made.Path, made.data, made.drawSize, made.color) = (texPath, this, drawSize, color);
        return made;
    }
    public Color color = Color.white;
}
public class BuildingProperties
{
    public string groupingLabel;
    public StorageSettings fixedStorageSettings;
    public bool isNaturalRock, isResourceRock, IsMortar;
    public ThingDef mineableThing;
    public int mineableYield = 1;
    public float mineableScatterCommonality, mineableDropChance = 1;
    public IntRange mineableScatterLumpSizeRange;
}
public class ThingDef : BuildableDef
{
    public Type thingClass;
    public ThingCategory category = ThingCategory.Building;
    public IntVec2 size = new(1, 1);
    public IntVec2 Size => size;
    public AltitudeLayer altitudeLayer = AltitudeLayer.Building;
    public Traversability passability;
    public SurfaceType surfaceType;
    public string uiIconPath;
    public GraphicData graphicData = new();
    public int stackLimit = 1, maxHitPoints = 100;
    public BuildingProperties building;
    public BuildableDef entityDefToBuild;
    public List<CompProperties> comps = new();
    public List<DefModExtension> modExtensions = new();
    public RaceProperties race;
    public PlantProperties plant;
    public ThingDef blueprintDef;
    public int pathCost;
    public bool blockLight;
    /// <summary>Rules for the places where a building may stand.</summary>
    public List<Type> placeWorkers;
    private List<PlaceWorker> workers;
    public List<PlaceWorker> PlaceWorkers => workers ??= placeWorkers?.Where(t => t != null).Select(t => (PlaceWorker)Activator.CreateInstance(t)).ToList();
    public bool randomizeRotationOnSpawn, minifiedManualDraw;
    public Rot4 overrideMinifiedRot;
    public List<RimWorld.ThingCategoryDef> thingCategories;
    public float specialDisplayRadius, randomStyleChance;
    public List<ThingStyleDef> randomStyle;
    public StuffProperties stuffProps;
    public List<ThingDefCountClass> butcherProducts;
    public TickerType tickerType;
    public DrawerType drawerType = DrawerType.MapMeshOnly;
    private Texture2D icon;
    public Texture2D uiIcon => icon ??= new(graphicData.texPath);
    public Color uiIconColor => graphicData.color;
    public bool IsNutritionGivingIngestible, IsCorpse, IsAnimalProduct, IsStuff, MadeFromStuff;
    public bool IsIngestible => IsNutritionGivingIngestible;
    public List<RecipeDef> AllRecipes = new();
    public Graphic graphic => graphicData.Graphic;
    public bool Minifiable => true;
    public bool EverHaulable => category == ThingCategory.Item;
    public bool designateHaulable;
    public T GetModExtension<T>() where T : DefModExtension => modExtensions.OfType<T>().FirstOrDefault();
}
public class BuildableDef : Def { }
public abstract class PlaceWorker { public virtual AcceptanceReport AllowsPlacing(BuildableDef def, IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore = null, Thing thing = null) => true; }
public readonly struct AcceptanceReport(string reason)
{
    public readonly string Reason = reason;
    public readonly bool Accepted => Reason == null;
    public static AcceptanceReport WasAccepted => default;
    public static implicit operator AcceptanceReport(bool accepted) => accepted ? default : new("");
}
public class ThingStyleDef : Def { public Graphic Graphic => null; }
public class StuffProperties { public Color color; public string stuffAdjective; }
public class ShaderTypeDef : Def { public Shader Shader; }

public static class DefDatabase<T> where T : Def
{
    private static readonly Dictionary<string, T> Items = new();
    public static IEnumerable<T> AllDefs => Items.Values;
    public static List<T> AllDefsListForReading => Items.Values.ToList();
    internal static T Named(string name) => Items.GetValueOrDefault(name);
    public static T GetNamedSilentFail(string name) => Named(name);
    public static void Add(T def) => Items[def.defName] = def;
    public static T GetNamed(string name)
    {
        if (Items.TryGetValue(name, out var def)) return def;
        // Every shader of the mod is converted at import, so a name is enough here.
        if (typeof(T) == typeof(ShaderTypeDef)) Add(def = (T)(object)new ShaderTypeDef { defName = name, Shader = new Shader(name) });
        else throw new KeyNotFoundException($"{typeof(T).Name} {name}");
        return def;
    }
}

public static class ContentFinder<T> where T : class
{
    private static readonly Dictionary<string, T> Items = new();
    public static T Get(string path)
    {
        if (!Items.TryGetValue(path, out var item)) Items[path] = item = (T)(object)new Texture2D(path);
        return item;
    }
}
public static class ShaderDatabase
{
    public static readonly Shader Cutout = new("Cutout"), Transparent = new("Transparent"), Shadow = new("Shadow"), CutoutComplex = new("CutoutComplex");
    // Windows of the game show pictures with these. The scenes have no windows.
    public static bool TryGetUIShader(Shader shader, out Shader found) { found = null; return false; }
}
public static class ShaderTypeDefOf { public static ShaderTypeDef EdgeDetect => DefDatabase<ShaderTypeDef>.GetNamed("Transparent"); }
public static class MaterialPool
{
    private static readonly Dictionary<(string, Shader), Material> Items = new();
    public static Material MatFrom(MaterialRequest request) => null;
    public static bool TryGetRequestForMat(Material m, out MaterialRequest request) { request = default; return false; }
    public static Material MatFrom(Texture2D picture, Shader shader, Color color) => MatFrom(picture.Path, shader);
    public static Material MatFrom(string path, Shader shader)
    {
        if (!Items.TryGetValue((path, shader), out var m)) Items[(path, shader)] = m = new Material(shader) { mainTexture = ContentFinder<Texture2D>.Get(path) };
        return m;
    }
}
public static class SolidColorMaterials
{
    private static readonly Dictionary<Color, Material> Items = new();
    public static Material SimpleSolidColorMaterial(Color color)
    {
        if (!Items.TryGetValue(color, out var m)) Items[color] = m = new Material(ShaderDatabase.Transparent) { color = color };
        return m;
    }
}
public static class MeshPool
{
    public static readonly Mesh plane10 = Plane(1, 1), plane10Flip = Plane(-1, 1);
    public static Mesh Plane(float w, float h)
    {
        float x = w / 2, z = h / 2;
        return new Mesh { name = "plane", vertices = [new(-x, 0, -z), new(-x, 0, z), new(x, 0, z), new(x, 0, -z)], uv = [new(0, 0), new(0, 1), new(1, 1), new(1, 0)], triangles = [0, 1, 2, 0, 2, 3] };
    }
}
public static class BaseContent { public static readonly Graphic BadGraphic = new() { Path = "bad" }; public static readonly Material BadMat = new(ShaderDatabase.Cutout); public static readonly Texture2D BadTex = new("bad"), WhiteTex = new(""); }
public static class MaterialExtensions { public static bool NullOrBad(this Material m) => m == null || m.mainTexture == BaseContent.BadTex; }

public class Graphic
{
    public string Path;
    public string path { get => Path; set => Path = value; }
    public GraphicData data;
    public Vector2 drawSize = Vector2.one;
    public Color color = Color.white, colorTwo = Color.white;
    public Color Color => color;
    public Shader Shader = ShaderDatabase.Cutout;
    public virtual bool ShouldDrawRotated => true;
    public bool WestFlipped, EastFlipped;
    public Graphic ShadowGraphic => null;
    public virtual void Init(GraphicRequest req) => (data, Path, color, colorTwo, drawSize, Shader) = (req.graphicData, req.path, req.color, req.colorTwo, req.drawSize, req.shader ?? Shader);
    public float DrawRotatedExtraAngleOffset;
    public Graphic ExtractInnerGraphicFor(Thing t) => this;
    public Vector3 DrawOffset(Rot4 rot) => data?.drawOffset ?? default;
    public virtual Material MatSingleFor(Thing t) => masked ?? Plain(Path);
    private readonly Dictionary<string, Material> tinted = new();
    /// <summary>Colors that a definition gives to its picture.</summary>
    protected Material Plain(string path)
    {
        var tint = path.StartsWith("Site/Items/") ? color : path.StartsWith("Site/") ? Color.white : data?.color ?? Color.white;
        if (tint == Color.white) return MaterialPool.MatFrom(path, Shader);
        return tinted.TryGetValue(path, out var m) ? m : tinted[path] = new Material(Shader) { mainTexture = ContentFinder<Texture2D>.Get(path), color = tint };
    }
    private Dictionary<Color, Graphic> colored;
    private Material masked;
    /// <summary>The red channel of the mask picture marks the parts that take the color.</summary>
    public virtual Graphic GetColoredVersion(Shader shader, Color main, Color second)
    {
        colored ??= new();
        if (colored.TryGetValue(main, out var version)) return version;
        version = Copy();
        (version.Path, version.data, version.drawSize, version.color, version.colorTwo, version.Shader) = (Path, data, drawSize, main, second, shader);
        if (data?.shaderType?.defName == "CutoutComplex") version.Mask();
        return colored[main] = version;
    }
    protected virtual Graphic Copy() => new();
    protected virtual void Mask() => masked = Masked(Path, Path + "_m");
    protected Material Masked(string picture, string mask)
    {
        var material = new Material(ShaderDatabase.CutoutComplex) { mainTexture = ContentFinder<Texture2D>.Get(picture), color = color };
        material.SetTexture("_MaskTex", ContentFinder<Texture2D>.Get(mask));
        return material;
    }
    public virtual Material MatSingle => MatSingleFor(null);
    public virtual Material MatAt(Rot4 rot, Thing thing = null) => MatSingleFor(thing);
    public virtual Mesh MeshAt(Rot4 rot) => MeshPool.plane10;
    public virtual void Print(SectionLayer layer, Thing thing, float extra) { }
    public virtual void DrawWorker(Vector3 at, Rot4 rot, ThingDef def, Thing thing, float extra) => Draw(at, rot, thing, extra);
    protected static Quaternion QuatFromRot(Rot4 rot) => Quaternion.AngleAxis(rot.AsAngle, Vector3.up);
    public virtual void Draw(Vector3 at, Rot4 rot, Thing thing, float extra = 0) => Graphics.DrawMesh(MeshPool.plane10,
        Matrix4x4.TRS(at, Quaternion.AngleAxis(data is { drawRotated: false } ? 0 : rot.AsAngle, Vector3.up), new(drawSize.x, 1, drawSize.y)), MatAt(rot, thing), 0);
}
public struct GraphicRequest { public GraphicData graphicData; public string path; public Color color, colorTwo; public Vector2 drawSize; public Shader shader; }
[Flags] public enum LinkDirections { None = 0, Up = 1, Right = 2, Down = 4, Left = 8 }
public class Graphic_Single : Graphic
{
    private Material own;
    /// <summary>The picture with its own shader, colors and values. Only pictures that the mod draws itself use it.</summary>
    protected Material mat => own ??= Make();
    private Material Make()
    {
        var made = new Material(Shader) { mainTexture = ContentFinder<Texture2D>.Get(Path), color = color };
        if (data?.shaderType != null) made.SetTexture("_MaskTex", ContentFinder<Texture2D>.Get(Path + "_m"));
        if (data?.shaderParameters is { } values) made.SetFloat("_Design", values._Design);
        return made;
    }
    public override void Print(SectionLayer layer, Thing thing, float extra) =>
        Printer_Plane.PrintPlane(layer, thing.TrueCenter() + DrawOffset(thing.Rotation), drawSize, mat, extra);
}
/// <summary>One of several pictures: the letters A, B and C follow the name.</summary>
public class Graphic_Random : Graphic
{
    private Graphic[] parts;
    private Graphic[] Parts => parts ??= "ABC".Select(letter => (Graphic)new Graphic_Single { Path = Path + letter, data = data, drawSize = drawSize, color = color, Shader = Shader }).ToArray();
    public int SubGraphicsCount => Parts.Length;
    public Graphic SubGraphicAtIndex(int index) => Parts[index];
    protected override Graphic Copy() => new Graphic_Random();
    public override Material MatSingleFor(Thing t) => Parts[(t?.overrideGraphicIndex ?? t?.thingIDNumber ?? 0) % 3].MatSingleFor(t);
}
public class Graphic_Multi : Graphic
{
    private static readonly string[] Sides = ["_north", "_east", "_south", "_west"];
    private static readonly Mesh Plane = MeshPool.plane10;
    private Material[] masks;
    protected override Graphic Copy() => new Graphic_Multi();
    protected override void Mask() => masks = Sides.Select(s => Masked(Path + s, Path + s + "m")).ToArray();
    public override Material MatAt(Rot4 rot, Thing thing = null) => masks?[rot.AsInt] ?? Plain(Path + Sides[rot.AsInt]);
    public override void Draw(Vector3 at, Rot4 rot, Thing thing, float extra = 0) =>
        Graphics.DrawMesh(Plane, Matrix4x4.TRS(at, default, rot.IsHorizontal ? new(drawSize.y, 1, drawSize.x) : new(drawSize.x, 1, drawSize.y)), MatAt(rot, thing), 0);
}
public static class GraphicDatabase
{
    public static Graphic Get(Type type, string path, Shader shader, Vector2 size, Color a, Color b, GraphicData data = null, string mask = null)
    {
        var made = type == typeof(Graphic_Multi) ? new Graphic_Multi() : (Graphic)(type == typeof(Graphic_Random) ? new Graphic_Random() : new Graphic_Single());
        (made.Path, made.data, made.Shader, made.drawSize, made.color, made.colorTwo) = (path, data, shader, size, a, b);
        return made;
    }
    private static readonly Dictionary<(string, Color), Graphic> Own = new();
    /// <summary>Pictures that the mod draws itself, one for each color.</summary>
    public static Graphic Get<T>(string path, Shader shader, Vector2 size, Color color, Color second, GraphicData data) where T : Graphic, new()
    {
        if (Own.TryGetValue((path, color), out var made)) return made;
        made = new T();
        made.Init(new() { graphicData = data, path = path, shader = shader, drawSize = size, color = color, colorTwo = second });
        return Own[(path, color)] = made;
    }
    public static Graphic Get<T>(string path, Shader shader, Vector2 size, Color color, Color second) => Get(typeof(T), path, shader, size, color, second);
    public static Graphic Get<T>(string path, Shader shader, Vector2 size, Color color) => Get(typeof(T), path, shader, size, color, color);
}

public interface ILoadReferenceable { }
public interface IRenameable { string RenamableLabel { get; set; } string BaseLabel { get; } string InspectLabel { get; } }
public interface IExposable { void ExposeData(); }
public interface IThingHolder { IThingHolder ParentHolder => null; ThingOwner GetDirectlyHeldThings(); }

public class Thing : ILoadReferenceable
{
    private static int nextId = 1;
    public int thingIDNumber = nextId++;
    public ThingDef def;
    public int stackCount = 1, HitPoints = 100;
    public ThingOwner holdingOwner;
    public Map Map { get; internal set; }
    public Map MapHeld => Map ?? (holdingOwner?.owner as Thing)?.Map;
    public bool Spawned { get; internal set; }
    public bool Destroyed { get; private set; }
    public int TickDeSpawned => -1;
    public int? overrideGraphicIndex;
    public ThingDef Stuff { get; internal set; }
    public virtual Color DrawColor => Stuff?.stuffProps?.color ?? def.graphicData.color;
    public int MaxHitPoints => def.maxHitPoints;
    public Faction Faction => Faction.OfPlayer;
    public object ParentHolder => holdingOwner?.owner;
    private IntVec3 position;
    public IntVec3 Position
    {
        get => position;
        set
        {
            if (position == value) return;
            if (!Spawned) { position = value; return; }
            var store = def.category == ThingCategory.Item ? position.GetFirst<ProjectRimFactory.Storage.Building_MassStorageUnit>(Map) : null;
            Map.thingGrid.Deregister(this);
            position = value;
            Map.thingGrid.Register(this);
            // The mod tells a storage unit about a stack that is moved away.
            if (store != null && store.Position != value) store.Notify_LostThing(this);
        }
    }
    public Rot4 Rotation { get; set; }
    public IntVec2 RotatedSize => Rotation.IsHorizontal ? new(def.size.z, def.size.x) : def.size;
    public string Label => def.label;
    public string LabelCap => def.label;
    public string LabelCapNoCount => def.label;
    private Graphic graphic;
    public virtual Graphic Graphic => graphic ??= Stuff == null ? def.graphicData.Graphic : def.graphicData.Graphic.GetColoredVersion(def.graphicData.shaderType?.Shader ?? ShaderDatabase.Cutout, DrawColor, Color.white);
    public virtual Vector3 DrawPos => this.TrueCenter();
    public virtual void Notify_ThingSelected() { }
    public virtual void Notify_MyMapRemoved() { }
    public virtual string LabelIndefinite() => def.label;
    public IntVec3 InteractionCell { get { var r = this.OccupiedRect(); return r.CenterCell + (Rotation.AsInt switch { 0 => new IntVec3(0, 0, -(r.Height / 2) - 1), 1 => new(-(r.Width / 2) - 1, 0, 0), 2 => new(0, 0, r.Height / 2 + 1), _ => new(r.Width / 2 + 1, 0, 0) }); } }
    public CellRect OccupiedRect() => GenAdj.Rect(Position, Rotation, def.size);
    internal bool BeingTransportedOnGravship => false;
    public virtual void PostMake() { }
    public virtual void PostMapInit() { }
    public virtual void ExposeData() { }
    public virtual void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        Map = map;
        Spawned = true;
        map.thingGrid.Register(this);
        map.listerThings.Add(this);
        if (def.category == ThingCategory.Building) map.mapDrawer.MapMeshDirty(Position, 0);
        if (def.category == ThingCategory.Item) Position.GetFirst<Building_Storage>(map)?.Notify_ReceivedThing(this);
    }
    public virtual void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        var storage = def.category == ThingCategory.Item ? Position.GetFirst<Building_Storage>(Map) : null;
        Map.thingGrid.Deregister(this);
        Map.listerThings.Remove(this);
        if (def.category == ThingCategory.Building) Map.mapDrawer.MapMeshDirty(Position, 0);
        Spawned = false;
        Map = null;
        storage?.Notify_LostThing(this);
    }
    public virtual void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (Spawned) DeSpawn(mode);
        holdingOwner?.Remove(this);
        Destroyed = true;
    }
    protected virtual void Tick() { }
    public virtual void TickRare() { }
    public virtual void TickLong() { }
    internal void DoTick()
    {
        if (def.tickerType == TickerType.Long) return; // the scenes grow the crops themselves
        if (def.tickerType != TickerType.Rare) Tick();
        else if (this.IsHashIntervalTick(250)) TickRare();
    }
    public virtual void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false) { if (phase == DrawPhase.Draw) DrawAt(drawLoc, flip); }
    protected virtual void DrawAt(Vector3 drawLoc, bool flip = false) => Graphic.Draw(drawLoc, Rotation, this);
    public virtual void DrawNowAt(Vector3 at) => Graphic.Draw(at, Rotation, this);
    public virtual void DrawGUIOverlay() { }
    public virtual void Print(SectionLayer layer) { }
    public virtual void DrawExtraSelectionOverlays() { }
    public virtual string GetInspectString() => "";
    public virtual IEnumerable<Gizmo> GetGizmos() => [];
    public virtual string DescriptionDetailed => "";
    public virtual string DescriptionFlavor => "";
    public virtual bool CanStackWith(Thing other) => def == other.def && !Destroyed && !other.Destroyed;
    public Thing SplitOff(int count)
    {
        if (count >= stackCount)
        {
            if (Spawned) DeSpawn();
            holdingOwner?.Remove(this);
            return this;
        }
        var part = ThingMaker.MakeThing(def);
        part.stackCount = count;
        stackCount -= count;
        return part;
    }
    public virtual bool TryAbsorbStack(Thing other, bool respectLimit)
    {
        if (!CanStackWith(other)) return false;
        int n = Math.Min(other.stackCount, def.stackLimit - stackCount);
        if (n <= 0) return false;
        stackCount += n;
        if ((other.stackCount -= n) > 0) return false;
        other.Destroy();
        return true;
    }
}

public class ThingWithComps : Thing
{
    private readonly List<ThingComp> comps = new();
    public IReadOnlyList<ThingComp> AllComps => comps;
    internal void Attach(ThingComp comp) { comp.parent = this; comps.Add(comp); }
    public T GetComp<T>() where T : class { foreach (var c in comps) if (c is T t) return t; return null; }
    public override void PostMake()
    {
        base.PostMake();
        foreach (var p in def.comps)
        {
            var comp = (ThingComp)Activator.CreateInstance(p.compClass);
            comp.props = p;
            comp.parent = this;
            comps.Add(comp);
            comp.Initialize(p);
        }
    }
    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        foreach (var c in comps) c.PostSpawnSetup(respawningAfterLoad);
    }
    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        var map = Map;
        base.DeSpawn(mode);
        foreach (var c in comps) c.PostDeSpawn(map, mode);
    }
    protected override void Tick() { foreach (var c in comps) c.CompTick(); }
    public override void TickRare() { foreach (var c in comps) c.CompTickRare(); }
    protected virtual void ReceiveCompSignal(string signal) { }
    public void BroadcastCompSignal(string signal) { ReceiveCompSignal(signal); foreach (var c in comps) c.ReceiveCompSignal(signal); }
    protected override void DrawAt(Vector3 at, bool flip = false) { if (!comps.Any(c => c.DontDrawParent())) base.DrawAt(at, flip); Comps_DrawAt(at, flip); }
    protected void Comps_DrawAt(Vector3 at, bool flip) { foreach (var c in comps) c.DrawAt(at, flip); }
    protected void Comps_PostDraw() { }
}
public class CompProperties
{
    public Type compClass;
    public virtual void DrawGhost(IntVec3 center, Rot4 rot, ThingDef thingDef, Color ghostCol, AltitudeLayer drawAltitude, Thing thing = null) { }
}
public class ThingComp
{
    public CompProperties props;
    public ThingWithComps parent;
    public virtual void Initialize(CompProperties properties) => props = properties;
    public virtual void DrawAt(Vector3 at, bool flip = false) { }
    public virtual void PostSpawnSetup(bool respawningAfterLoad) { }
    public virtual void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish) { }
    public virtual void ReceiveCompSignal(string signal) { }
    public virtual bool DontDrawParent() => false;
    public virtual void PostPrintOnto(SectionLayer layer) { }
    public virtual void CompTick() { }
    public virtual void CompTickRare() { }
    public virtual void PostExposeData() { }
    public virtual void PostDrawExtraSelectionOverlays() { }
    public virtual IEnumerable<Gizmo> CompGetGizmosExtra() => [];
}

public class Building : ThingWithComps
{
    /// <summary>The cell where a worker stands: in front of the middle of a workbench.</summary>
}
public class Building_Door : Building { }
public class Blueprint_Build : ThingWithComps { }
public class Frame : ThingWithComps { }
public class MinifiedThing : Thing { public const float MaxMinifiedGraphicSize = 1.1f, CrateToGraphicScale = 1.16f; public Thing InnerThing; }

public class ThingOwner
{
    public IThingHolder owner;
    protected readonly List<Thing> items = new();
    public List<Thing> InnerListForReading => items;
    public int Count => items.Count;
    public bool Any => items.Count > 0;
    public Thing this[int i] => items[i];
    public bool Contains(Thing t) => t != null && t.holdingOwner == this;
    public virtual bool TryAdd(Thing t, bool merge = true)
    {
        if (t.holdingOwner != null || Contains(t)) return false;
        t.holdingOwner = this;
        items.Add(t);
        return true;
    }
    public virtual bool Remove(Thing t)
    {
        if (!Contains(t)) return false;
        t.holdingOwner = null;
        items.Remove(t);
        return true;
    }
    public Thing Take(Thing t) => Remove(t) ? t : null;
    public bool TryDrop(Thing t, IntVec3 at, Map map, ThingPlaceMode mode, out Thing dropped, Predicate<IntVec3> nearPlaceValidator = null)
    {
        dropped = t;
        if (!Remove(t)) return false;
        if (GenPlace.TryPlaceThing(t, at, map, mode, null, nearPlaceValidator)) return true;
        if (!t.Destroyed) TryAdd(t);
        return false;
    }
    internal void DropAll(IntVec3 at, Map map) { for (int i = items.Count - 1; i >= 0; i--) TryDrop(items[i], at, map, ThingPlaceMode.Near, out _); }
    public void Clear() { for (int i = items.Count - 1; i >= 0; i--) Remove(items[i]); }
}
public class ThingOwner<T> : ThingOwner where T : Thing { public ThingOwner(IThingHolder owner, bool oneStackOnly = false) => this.owner = owner; }

public class MapComponent(Map map)
{
    public Map map = map;
    public virtual void MapComponentTick() { }
    public virtual void MapComponentUpdate() { }
    public virtual void ExposeData() { }
    public virtual void FinalizeInit() { }
    public virtual void MapRemoved() { }
}

public class ThingGrid(Map map)
{
    private readonly List<Thing>[] cells = Enumerable.Range(0, map.Width * map.Height).Select(_ => new List<Thing>()).ToArray();
    private static readonly List<Thing> Empty = new();
    public List<Thing> ThingsListAt(IntVec3 c) => c.InBounds(map) ? cells[c.z * map.Width + c.x] : Empty;
    internal void Register(Thing t) { foreach (var c in t.OccupiedRect().Cells) if (c.InBounds(map)) ThingsListAt(c).Add(t); }
    internal void Deregister(Thing t) { foreach (var c in t.OccupiedRect().Cells) if (c.InBounds(map)) ThingsListAt(c).Remove(t); }
}
public class ListerThings
{
    private readonly Dictionary<ThingDef, List<Thing>> byDef = new();
    public readonly List<Thing> AllThings = new();
    public List<Thing> ThingsOfDef(ThingDef d) => byDef.TryGetValue(d, out var l) ? l : byDef[d] = new();
    internal void Add(Thing t) { AllThings.Add(t); ThingsOfDef(t.def).Add(t); }
    internal void Remove(Thing t) { AllThings.Remove(t); ThingsOfDef(t.def).Remove(t); }
}
public class RecipeDef : Def
{
    public List<IngredientCount> ingredients = new();
    public float workAmount;
    public ThingDef UIIconThing => Gives.Def;
    public Texture2D UIIcon => null;
    public ThingDef ProducedThingDef => Gives.Def;
    public float workSkillLearnFactor = 1;
    public SkillDef workSkill;
    internal int Skill;
    public bool AvailableNow => true;
    public bool mechResurrection => false;
    public int gestationCycles => 0;
    public List<ThingDefCountClass> products => Gives.Def == null ? null : [new() { thingDef = Gives.Def, count = Gives.Count }];
    public float WorkAmountTotal(Thing material) => workAmount;
    public float WorkAmountForStuff(ThingDef material) => workAmount;
    // The scenes state these two directly. The site has no database of recipes.
    internal (ThingDef Def, int Count)[] Needs = [];
    internal (ThingDef Def, int Count) Gives;
    internal (ThingDef Def, int Count)[] Also = [];
}
public class ThingDefCountClass { public ThingDef thingDef; public int count; }
public class IngredientCount { public ThingFilter filter = new(); }

public class Zone
{
    private static int next;
    public readonly int ID = next++;
    public Map Map;
    public List<IntVec3> cells = new();
    public int CellCount => cells.Count;
    public IEnumerable<Thing> AllContainedThings => cells.SelectMany(c => c.GetThingList(Map));
}
public class Zone_Stockpile : Zone, ISlotGroupParent
{
    private SlotGroup slots;
    public SlotGroup GetSlotGroup() => slots ??= new() { parent = this, Map = Map, CellsList = cells };
    public string SlotYielderLabel() => "stockpile";
    public bool Accepts(Thing t) => true;
}
public class MapPawns(Map map) { public IEnumerable<Pawn> SpawnedPawnsInFaction(Faction f) => map.listerThings.AllThings.OfType<Pawn>(); }
public class Section(Map map) { public Map map = map; public CellRect CellRect = new(0, 0, map.Width, map.Height); }
public class SectionLayer(Section section)
{
    private static readonly Dictionary<Material, LayerSubMesh> Parts = new();
    /// <summary>A mesh that the mod builds point by point. It is drawn with the printed squares.</summary>
    public LayerSubMesh GetSubMesh(Material material) => Parts.TryGetValue(material, out var part) ? part : Parts[material] = new() { material = material, Mesh = new() };
    internal static void Clear() { foreach (var p in Parts.Values) { p.verts.Clear(); p.colors.Clear(); p.tris.Clear(); } }
    internal static void Finish() { foreach (var p in Parts.Values) (p.Mesh.vertices, p.Mesh.colors, p.Mesh.triangles, p.Mesh.Sent) = ([.. p.verts], [.. p.colors], [.. p.tris], false); }
    internal static void Draw() { foreach (var p in Parts.Values) if (p.tris.Count > 0) Graphics.DrawMesh(p.Mesh, Matrix4x4.identity, p.material, 0); }
    protected Section section = section;
    public ulong relevantChangeTypes;
    protected bool requireAddToMapMesh;
    public virtual CellRect GetBoundaryRect() => section.CellRect;
    public virtual void Regenerate() { }
    public virtual void DrawLayer() { }
}
public class SectionLayer_ThingsGeneral(Section section) : SectionLayer(section) { }
public class SectionLayer_Things(Section section) : SectionLayer(section)
{
    public override void Regenerate() { foreach (var t in section.map.listerThings.AllThings) TakePrintFrom(t); }
    protected virtual void TakePrintFrom(Thing t) { }
}
/// <summary>Housings that the game bakes into the map mesh.</summary>
public static class Printer_Plane
{
    internal static readonly List<(Vector3 At, Vector2 Size, float Turn, Material Look, Mesh Mesh)> Sheets = new();
    // Meshes with their own data are used again when the section is printed anew.
    private static readonly List<Mesh> Own = new();
    private static int used;
    internal static void Clear() { Sheets.Clear(); used = 0; }
    public static void PrintPlane(SectionLayer layer, Vector3 center, Vector2 size, Material mat, float rot = 0, bool flipUv = false, Vector2[] uvs = null, Color32[] colors = null,
        float topVerticesAltitudeBias = .01f, float uvzPayload = 0)
    {
        if (uvs == null && colors == null) { Sheets.Add((center, size, rot, mat, MeshPool.plane10)); return; }
        if (used == Own.Count) Own.Add(new() { vertices = MeshPool.plane10.vertices, triangles = MeshPool.plane10.triangles });
        var mesh = Own[used++];
        var white = new Color32(255, 255, 255, 255);
        (mesh.uv, mesh.colors, mesh.uvz, mesh.Sent) = ([.. uvs ?? MeshPool.plane10.uv], [.. colors ?? [white, white, white, white]], uvzPayload, false);
        Sheets.Add((center, size, rot, mat, mesh));
    }
    internal static void Draw() { foreach (var s in Sheets) Graphics.DrawMesh(s.Mesh, Matrix4x4.TRS(s.At, Quaternion.AngleAxis(s.Turn, Vector3.up), new(s.Size.x, 1, s.Size.y)), s.Look, 0); }
}
/// <summary>Lights that machines register themselves. The scenes draw the glow of machines on their own, see LightMap for lamps.</summary>
public class GlowGrid
{
    private int next;
    public int RegisterCustomGlower(IntVec3 cell, float radius, ColorInt color) => ++next;
    public void DeregisterCustomGlower(int id) { }
}
public class MapDrawer
{
    private static readonly SectionLayer General = new SectionLayer_ThingsGeneral(null);
    internal bool Dirty = true;
    internal readonly List<SectionLayer> Layers = new();
    public void MapMeshDirty(IntVec3 c, ulong flags) => Dirty = true;
    internal void Draw()
    {
        if (Dirty)
        {
            Dirty = false;
            foreach (var l in Layers) l.Regenerate();
            Printer_Plane.Clear();
            SectionLayer.Clear();
            var things = Find.CurrentMap.listerThings.AllThings.OfType<ThingWithComps>().ToList();
            foreach (var t in things) t.Print(General);
            foreach (var t in things) foreach (var c in t.AllComps) c.PostPrintOnto(null);
            SectionLayer.Finish();
        }
        SectionLayer.Draw();
        Printer_Plane.Draw();
        foreach (var l in Layers) l.DrawLayer();
    }
}
public class ReservationManager
{
    public class Reservation { public LocalTargetInfo Target; public Pawn Claimant; public AI.Job Job; }
    public List<Reservation> ReservationsReadOnly { get; } = new();
    public bool IsReserved(LocalTargetInfo t) => false;
}
public struct LocalTargetInfo { public Thing Thing; public static implicit operator LocalTargetInfo(Thing t) => new() { Thing = t }; public static implicit operator LocalTargetInfo(IntVec3 c) => new() { Cell = c }; public IntVec3 Cell; }
public struct TargetInfo(IntVec3 cell, Map map)
{
    public Thing Thing;
    public IntVec3 Cell = cell;
    public Map Map = map;
    public static TargetInfo Invalid => new(IntVec3.Invalid, null);
    public static implicit operator TargetInfo(Thing t) => new(t.Position, t.Map) { Thing = t };
}
public class DynamicDrawManager { public HashSet<Thing> DrawThings { get; } = new(); public void RegisterDrawable(Thing t) { } public void DeRegisterDrawable(Thing t) { } }
public class ListerBuildingsRepairable { public void Notify_BuildingTookDamage(Building b) { } }
public class DesignationManager
{
    private readonly HashSet<Thing> marks = new();
    public Designation DesignationOn(Thing t, DesignationDef d) => marks.Contains(t) ? new(t, d) : null;
    public void TryRemoveDesignationOn(Thing t, DesignationDef d) => marks.Remove(t);
    public void AddDesignation(Designation d) => marks.Add(d.target);
}
public class DesignationDef : Def { }
public class Designation(Thing target, DesignationDef def) { public Thing target = target; public DesignationDef def = def; }

public class Map
{
    public BiomeDef Biome { get; } = new();
    /// <summary>Cells under a roof, if the scene has any.</summary>
    internal Func<IntVec3, bool> Covered;
    public readonly int Width, Height;
    public readonly ThingGrid thingGrid;
    public readonly ListerThings listerThings = new();
    public readonly MapPawns mapPawns;
    public readonly MapDrawer mapDrawer = new();
    public readonly ReservationManager reservationManager = new(), physicalInteractionReservationManager = new();
    public readonly DesignationManager designationManager = new();
    public readonly AutoSlaughterManager autoSlaughterManager = new();
    public readonly ListerBuildingsRepairable listerBuildingsRepairable = new();
    public readonly FleckManager flecks = new();
    public readonly TerrainGrid terrainGrid;
    internal readonly SectionLayer_Terrain Floor;
    public readonly GasGrid gasGrid;
    public readonly GlowGrid glowGrid = new();
    public readonly AreaManager areaManager;
    public readonly OverlayDrawer overlayDrawer = new();
    public readonly HaulDestinationManager haulDestinationManager = new();
    public readonly ResourceCounter resourceCounter = new();
    public readonly DynamicDrawManager dynamicDrawManager = new();
    private readonly List<MapComponent> components = new();
    internal readonly List<Zone> Zones = new();
    public Map(int width, int height)
    {
        Width = width; Height = height;
        thingGrid = new(this); mapPawns = new(this); gasGrid = new(this); terrainGrid = new(this); Floor = new(this); areaManager = new(this);
    }
    public void Add(MapComponent c) => components.Add(c);
    public T GetComponent<T>() where T : MapComponent { foreach (var c in components) if (c is T t) return t; return null; }
    internal void Tick()
    {
        Current.Game.GetComponent<ProjectRimFactory.PRFGameComponent>().GameComponentTick();
        foreach (var c in components) c.MapComponentTick();
        foreach (var t in listerThings.AllThings.ToArray()) if (t.Spawned) t.DoTick();
    }
    internal void Draw()
    {
        Time.frameCount++;
        foreach (var c in components) c.MapComponentUpdate();
        Floor.Draw();
        mapDrawer.Draw();
        var hidden = GetComponent<ProjectRimFactory.Common.PRFMapComponent>();
        var things = listerThings.AllThings.Where(t => t.def.category != ThingCategory.Item || !hidden.ShouldHideItemsAtPos(t.Position)).ToList();
        for (var phase = DrawPhase.EnsureInitialized; phase <= DrawPhase.Draw; phase++)
            foreach (var t in things)
            {
                var type = t is Pawn ? typeof(Pawn) : t is ProjectRimFactory.AutoMachineTool.Building_BeltConveyor ? typeof(ProjectRimFactory.AutoMachineTool.Building_BeltConveyor) : null;
                if (type != null && !Patches.Prefix(type, "DynamicDrawPhaseAt", t, ("phase", phase), ("drawLoc", t.DrawPos), ("flip", false))) continue;
                t.DynamicDrawPhaseAt(phase, t.DrawPos);
            }
    }
}

public static class MapExtensions
{
    public static bool InBounds(this IntVec3 c, Map map) => c.x >= 0 && c.z >= 0 && c.x < map.Width && c.z < map.Height;
    public static List<Thing> GetThingList(this IntVec3 c, Map map) => map.thingGrid.ThingsListAt(c);
    public static Zone GetZone(this IntVec3 c, Map map) => map.Zones.Find(z => z.cells.Contains(c));
    public static T GetFirst<T>(this IntVec3 c, Map map) where T : class => c.GetThingList(map).OfType<T>().FirstOrDefault();
    public static bool Impassable(this IntVec3 c, Map map) => c.GetThingList(map).Any(t => t.def.passability == Traversability.Impassable);
    public static bool WalkableByAny(this IntVec3 c, Map map) => !c.Impassable(map);
    public static Building GetEdifice(this IntVec3 c, Map map) => c.GetThingList(map).OfType<Building>().FirstOrDefault();
    public static SlotGroup GetSlotGroup(this IntVec3 c, Map map) => c.GetFirst<Building_Storage>(map)?.GetSlotGroup() ?? (c.GetZone(map) as Zone_Stockpile)?.GetSlotGroup();
    public static SlotGroup GetSlotGroup(this Thing t) => t.Spawned ? t.Position.GetSlotGroup(t.Map) : null;
    // Nothing is forbidden, reserved or on fire in the scenes.
    public static bool IsForbidden(this Thing t, object who) => false;
    public static bool IsInValidStorage(this Thing t) => false;
    public static bool IsForbidden(this IntVec3 c, object who) => false;
    public static bool IsBurning(this Thing t) => false;
    public static bool NullOrEmpty(this string s) => string.IsNullOrEmpty(s);
    public static Rot4 RotateAsNew(this Rot4 r, RotationDirection d) { r.Rotate(d); return r; }
    public static bool IsValidStorageFor(this IntVec3 c, Map map, Thing t) => true;
    public static Vector3 TrueCenter(this Thing t)
    {
        var r = t.OccupiedRect();
        return new(r.minX + r.Width / 2f, t.def.altitudeLayer.AltitudeFor(), r.minZ + r.Height / 2f);
    }
    public static void Uninstall(this Thing t) { }
    public static bool ShouldSpawnMotesAt(this Vector3 v, Map map, bool drawOffscreen) => true;
    public static string ToStringWorkAmount(this float work) => work.ToString("0");
    public static T TryGetComp<T>(this Thing t) where T : ThingComp => (t as ThingWithComps)?.GetComp<T>();
    public static bool IsBrokenDown(this Thing t) => t.TryGetComp<CompBreakdownable>() is { BrokenDown: true };
    public static bool IsHashIntervalTick(this Thing t, int interval) => (Find.TickManager.TicksGame + t.thingIDNumber) % interval == 0;
    public static Thing GetFirstItem(this IntVec3 c, Map map) => c.GetThingList(map).FirstOrDefault(t => t.def.category == ThingCategory.Item);
    public static void SetForbidden(this Thing t, bool value, bool warn = true) { }
    public static T RandomElementByWeight<T>(this IEnumerable<T> list, Func<T, float> weight)
    {
        var all = list.ToList();
        float at = Rand.Value * all.Sum(weight);
        foreach (var item in all) if ((at -= weight(item)) <= 0) return item;
        return all[^1];
    }
    public static string TrimEndNewlines(this string s) => s.TrimEnd('\n', '\r');
    public static bool Any<T>(this List<T> list, Predicate<T> match) => list.Exists(match);
    public static bool NullOrEmpty<T>(this IList<T> list) => list == null || list.Count == 0;
    public static V TryGetValue<K, V>(this Dictionary<K, V> d, K key, V fallback) => d.TryGetValue(key, out var v) ? v : fallback;
    public static Vector2 MapToUIPosition(this Vector3 v) => default;
    public static string ToStringCached(this int n) => n.ToString();
    public static TaggedString Translate(this string key, params object[] _) => new(Web.Words.English.GetValueOrDefault(key, key));
}
/// <summary>A value for a translated text. The words of the scenes have no places for values.</summary>
public readonly struct NamedArgument
{
    public static implicit operator NamedArgument(int value) => default;
    public static implicit operator NamedArgument(string value) => default;
    public static implicit operator NamedArgument(TaggedString value) => default;
}
public readonly struct TaggedString(string text)
{
    private readonly string text = text;
    public static implicit operator TaggedString(string s) => new(s);
    public static implicit operator string(TaggedString t) => t.text;
    public static string operator +(TaggedString a, string b) => a.text + b;
    public static string operator +(string a, TaggedString b) => a + b.text;
    public override string ToString() => text;
}

public enum ThingPlaceMode { Direct, Near }
public static class GenPlace
{
    public static bool TryPlaceThing(Thing t, IntVec3 cell, Map map, ThingPlaceMode mode, Action<Thing, int> placed = null, Predicate<IntVec3> valid = null)
    {
        IEnumerable<IntVec3> cells = mode == ThingPlaceMode.Direct ? [cell] : GenRadial.RadialCellsAround(cell, 6, true).OrderBy(c => (c - cell).x * (c - cell).x + (c - cell).z * (c - cell).z);
        foreach (var c in cells)
        {
            if (!c.InBounds(map) || c.Impassable(map) || valid != null && !valid(c)) continue;
            var other = c.GetThingList(map).FirstOrDefault(o => o.def.category == ThingCategory.Item);
            if (other != null) { if (other.TryAbsorbStack(t, true)) return true; continue; }
            GenSpawn.Spawn(t, c, map);
            return true;
        }
        return false;
    }
}
public static class GenSpawn
{
    public static Thing Spawn(Thing t, IntVec3 c, Map map, Rot4 rot = default)
    {
        t.Position = c;
        t.Rotation = rot;
        t.SpawnSetup(map, false);
        return t;
    }
}
public static class ThingMaker
{
    public static Thing MakeThing(ThingDef def, ThingDef stuff = null)
    {
        var t = (Thing)Activator.CreateInstance(def.thingClass);
        t.Stuff = stuff;
        t.def = def;
        t.HitPoints = def.maxHitPoints;
        t.PostMake();
        return t;
    }
}

public class TickManager
{
    internal float realTimeToTickThrough;
    internal Action Ticked;
    public int TicksGame { get; private set; }
    public int TicksAbs => TicksGame;
    public float TickRateMultiplier = 1;
    public bool Paused => TickRateMultiplier <= 0;
    /// <summary>Like the game, runs at most one tick ahead of real time and drops the rest of a slow frame.</summary>
    internal void Update(float seconds, Map map)
    {
        Time.unscaledDeltaTime = seconds;
        Time.realtimeSinceStartup += seconds;
        if (Paused) return;
        float perTick = 1 / (60 * TickRateMultiplier);
        realTimeToTickThrough += Math.Min(seconds, .1f);
        for (int i = 0; realTimeToTickThrough > 0 && i < 60; i++)
        {
            TicksGame++;
            map.Tick();
            Ticked?.Invoke();
            realTimeToTickThrough -= perTick;
        }
        if (realTimeToTickThrough > 0) realTimeToTickThrough = 0;
    }
    /// <summary>Lets the clock run ahead of the map. The scene decides who works in that time.</summary>
    internal void Lapse(int ticks, Action each) { for (; ticks > 0; ticks--) { TicksGame++; each(); } }
    internal void Step(int ticks, Map map) { for (int i = 0; i < ticks; i++) { TicksGame++; map.Tick(); Ticked?.Invoke(); } realTimeToTickThrough = 0; }
}

public static class Find
{
    public static TickManager TickManager = new();
    public static readonly WindowStack WindowStack = new();
    public static readonly Selector Selector = new();
    public static readonly CameraDriver CameraDriver = new();
    public static readonly Camera Camera = new();
    public static readonly MainTabsRoot MainTabsRoot = new();
    public static Map CurrentMap;
    public static Gravship CurrentGravship => null;
}
public enum ProgramState { Entry, Playing }
public static class Current
{
    public static ProgramState ProgramState => ProgramState.Playing;
    public static readonly CameraDriver CameraDriver = new();
    public static Game Game = new();
}
public class GameComponent { public virtual void GameComponentTick() { } }
public class Game
{
    private readonly ProjectRimFactory.PRFGameComponent part = new();
    public T GetComponent<T>() where T : GameComponent => (T)(object)part;
}
public class Window { }
public class FloatMenu(List<FloatMenuOption> options) : Window { }
public class FloatMenuOption(string label, Action action) { }
public class WindowStack { public void Add(Window w) { } public bool IsOpen<T>() => false; public T WindowOfType<T>() where T : class => null; }
public class Selector { public List<object> SelectedObjects = new(); public object FirstSelectedObject; public Thing SingleSelectedThing; public void ClearSelection() { } public void Select(object o) { } }
public class CameraDriver { public CameraZoomRange CurrentZoom => CameraZoomRange.Close; public float CellSizePixels => 48; public CellRect CurrentViewRect => new(-99, -99, 999, 999); }
public class Camera { public Vector2 WorldToScreenPoint(Vector3 v) => default; }
public class MainTabsRoot { public MainButtonDef OpenTab; }
public class MainButtonDef : Def { public object TabWindow; }
public static class Prefs { public static float UIScale => 1; public static bool DevMode => false; }
public static class TexUI { public static Texture2D RotRightTex; }
public static class KeyBindingDefOf { public static object Misc1, Misc2; }
public static class InspectPaneUtility { public static void OpenTab(Type t) { } }
public static class UI { public static int screenHeight => 0; }
public static class GenMapUI { public static Vector2 LabelDrawPosFor(Thing t, float z) => default; public static Color DefaultThingLabelColor; public static void DrawThingLabel(Vector2 at, string text, Color c) { } public static void DrawThingLabel(Thing t, string text) { } }
public static class GenDraw { public static void DrawFieldEdges(List<IntVec3> cells) => DrawFieldEdges(cells, Color.white); public static void DrawFieldEdges(List<IntVec3> cells, Color c, int renderQueue = 2900) => Web.Frame.Edges(cells, c); }
public static class DebugViewSettings { public static bool drawThingsPrinted = true, drawShadows = true; }
public class Gizmo { }
public class Command_Action : Gizmo { public string defaultLabel, defaultDesc; public Texture2D icon; public Action action; public Color defaultIconColor; public object hotKey; }
public class Command_Toggle : Gizmo { public string defaultLabel, defaultDesc; public Texture2D icon; public Func<bool> isActive; public Action toggleAction; }
public class WidgetRow { public void ToggleableIcon(ref bool v, Texture2D icon, string tip, object sound) { } }
public class PlaySettings { public void DoPlaySettingsGlobalControls(WidgetRow row, bool worldView) { } }
public class Listing_Standard { public void CheckboxLabeled(string label, ref bool value, string tip) { } }

public static class Log
{
    private static readonly HashSet<int> Once = new();
    public static void Message(string s) => Console.WriteLine(s);
    public static void Warning(string s) => Console.WriteLine(s);
    public static void Error(string s) => Console.Error.WriteLine(s);
    public static void WarningOnce(string s, int key) { if (Once.Add(key)) Warning(s); }
    public static void ErrorOnce(string s, int key) { if (Once.Add(key)) Error(s); }
}
public enum LoadSaveMode { Inactive, Saving, LoadingVars, PostLoadInit }
public static class Scribe { public static LoadSaveMode mode; }
public static class Scribe_Values { public static void Look<T>(ref T v, string n, T d = default, bool forceSave = false) { } }
public static class Scribe_Defs { public static void Look<T>(ref T v, string n) { } }
public static class Scribe_References { public static void Look<T>(ref T v, string n, bool save = false) { } }
public static class Scribe_Deep { public static void Look<T>(ref T v, string n, params object[] a) { } }
public static class Scribe_Collections
{
    public static void Look<T>(ref List<T> v, string n, LookMode m = default) { }
    public static void Look<K, V>(ref Dictionary<K, V> v, string n, LookMode a = default, LookMode b = default) { }
}
public class ThingFilter
{
    private readonly HashSet<ThingDef> denied = new();
    // Only the kinds that a scene has switched off are known here.
    public int AllowedDefCount => int.MaxValue;
    public bool OnlySpecialFilters => false;
    public bool Allows(ThingDef d) => !denied.Contains(d);
    public bool Allows(Thing t) => !denied.Contains(t.def);
    public void SetAllowAll(ThingFilter parent) => denied.Clear();
    public void SetAllow(ThingDef d, bool allow) { if (allow) denied.Remove(d); else denied.Add(d); }
    public void CopyAllowancesFrom(ThingFilter o) { denied.Clear(); denied.UnionWith(o.denied); }
}
public static class ThingFilterUI { public class UIState { } public static void DoThingFilterConfigWindow(Rect r, UIState s, ThingFilter f, ThingFilter p) { } }
public class Effecter { public List<object> children; public void Cleanup() { } public void EffectTick(TargetInfo a, TargetInfo b) { } }
public class EffecterDef : Def { public Effecter Spawn() => null; }
public class SubEffecter_ProgressBar { public object mote; }
public static class SilhouetteUtility { public static bool ShouldDrawSilhouette(Thing t) => false; }
public static class ModsConfig { public static bool BiotechActive = true, OdysseyActive, IdeologyActive; }

public class CompForbiddable : ThingComp { }
public class Hediff { }
public class HediffComp { }
public class HediffWithComps : Hediff { public List<HediffComp> comps; }
public class HediffDef : Def { }
public class HediffSet { public List<Hediff> hediffs = new(); public Hediff GetFirstHediffOfDef(HediffDef d, bool visible = false) => null; }
public struct DamageInfo(DamageDef def, float amount) { public DamageDef Def = def; public float Amount = amount; }
public class DamageDef : Def { }

public sealed class LoadedLanguage { public bool HaveTextForKey(string key) => false; }
public static class LanguageDatabase { public static readonly LoadedLanguage activeLanguage = new(); }
public static class Capitals { public static string CapitalizeFirst(this string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..]; }
public static class MatBases { public static readonly Material EdgeShadow = new(new Shader("EdgeShadow")); }
public class BiomeDef : Def { public bool disableShadows; }
public static class RoofExtensions { public static bool Roofed(this IntVec3 c, Map map) => map.Covered?.Invoke(c) ?? false; }
public struct MaterialRequest { public Shader shader; }
