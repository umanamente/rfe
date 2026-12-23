using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Misc;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Light of lamps and of the sky. It spreads from cell to cell round walls, as in the game, and darkens the picture of a scene.</summary>
internal sealed class LightMap(Map map, int width, int height, Func<IntVec3, bool> roofed)
{
    private static readonly Material Look = new(new Shader("Light"));
    private readonly Mesh mesh = new();
    private readonly Vector3[] glow = new Vector3[width * height];
    // What the picture shows. It falls more evenly than the number that the rules use.
    private readonly Vector3[] shine = new Vector3[width * height];
    private readonly bool[] strong = new bool[width * height];
    private float sky = -1;
    internal bool Changed = true;

    internal static IEnumerable<(Building Lamp, CompGlower Light)> Lamps(Map map) =>
        map.listerThings.AllThings.OfType<Building>().Select(b => (b, b.GetComp<CompGlower>())).Where(l => l.Item2 != null);
    internal static bool Lit(Building lamp) => lamp.GetComp<CompPowerTrader>() is not { PowerOn: false } && lamp.GetComp<CompSchedule>() is not { Allowed: false };

    private int Index(IntVec3 c) => c.z * width + c.x;
    private bool Blocks(IntVec3 c) => c.GetThingList(map).Any(t => t.def.blockLight);

    /// <summary>Brightness of a cell from 0 to 1, by which crops grow and people see.</summary>
    internal float At(IntVec3 c)
    {
        if (!c.InBounds(map)) return 0;
        var light = glow[Index(c)];
        float lamps = strong[Index(c)] ? 1 : Math.Min(.5f, (light.x + light.y + light.z) / 3 * 3.6f);
        return Math.Max(lamps, roofed(c) ? 0 : Plant.Sun);
    }

    internal void Draw()
    {
        if (Changed || sky != Plant.Sun) Build();
        Graphics.DrawMesh(mesh, Matrix4x4.Translate(new(0, AltitudeLayer.MetaOverlays.AltitudeFor(), 0)), Look, 0);
    }

    internal void Update() { if (Changed || sky != Plant.Sun) Build(); }

    private void Build()
    {
        Changed = false;
        sky = Plant.Sun;
        Array.Clear(glow);
        Array.Clear(shine);
        Array.Clear(strong);
        var walls = new bool[glow.Length];
        for (int z = 0; z < height; z++) for (int x = 0; x < width; x++) walls[z * width + x] = Blocks(new(x, 0, z));
        foreach (var (lamp, light) in Lamps(map)) if (Lit(lamp)) Spread(lamp.Position, light, walls);
        Paint(walls);
    }

    /// <summary>Follows the light from cell to cell. The strength falls with the length of the way.</summary>
    private void Spread(IntVec3 from, CompGlower light, bool[] walls)
    {
        float radius = light.Props.glowRadius;
        var color = new Vector3(light.GlowColor.r, light.GlowColor.g, light.GlowColor.b) * (1 / 255f);
        var way = new Dictionary<IntVec3, float> { [from] = 1 };
        var open = new PriorityQueue<IntVec3, float>();
        open.Enqueue(from, 1);
        while (open.TryDequeue(out var c, out float d))
        {
            if (d > way[c]) continue;
            float strength = Mathf.Lerp(1 / (d * d), Math.Max(0, 1 - d / radius), .4f);
            glow[Index(c)] += color * strength;
            shine[Index(c)] += color * (1.25f * (1 - d / radius) * (1 - d / radius) + .35f / d);
            strong[Index(c)] |= d <= light.Props.overlightRadius;
            // A wall takes light but does not pass it on. A lamp inside a wall shines to all sides.
            if (walls[Index(c)] && c != from) continue;
            for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++)
            {
                var o = new IntVec3(c.x + x, 0, c.z + z);
                if (x == 0 && z == 0 || !o.InBounds(map)) continue;
                if (x != 0 && z != 0 && (walls[Index(new(c.x, 0, o.z))] || walls[Index(new(o.x, 0, c.z))])) continue;
                float far = d + (x != 0 && z != 0 ? 1.41f : 1);
                if (far > radius || way.TryGetValue(o, out float known) && known <= far) continue;
                way[o] = far;
                open.Enqueue(o, far);
            }
        }
    }

    private static readonly Vector3 Night = new(.17f, .21f, .34f), Indoors = new(.12f, .14f, .2f);

    /// <summary>One square for each cell. Corners take the mean of the cells around them, so that the light has no steps.</summary>
    private void Paint(bool[] walls)
    {
        var cells = new Vector3[glow.Length];
        for (int z = 0; z < height; z++) for (int x = 0; x < width; x++)
        {
            int i = z * width + x;
            bool inside = roofed(new(x, 0, z));
            var basis = inside ? Indoors : Vector3.Lerp(Night, Vector3.one, sky);
            // In full daylight a lamp adds nothing.
            var add = shine[i] * (inside ? 1 : 1 - sky);
            // Bright light keeps its tint.
            float most = Math.Max(1, Math.Max(add.x, Math.Max(add.y, add.z)));
            cells[i] = basis * Math.Max(.35f, 1 - add.magnitude) + add * (1 / most);
        }
        var points = new List<Vector3>();
        var colors = new List<Color32>();
        Vector3 Corner(int x, int z)
        {
            var sum = Vector3.zero;
            int count = 0;
            for (int pass = 0; pass < 2 && count == 0; pass++)
                for (int dz = -1; dz <= 0; dz++) for (int dx = -1; dx <= 0; dx++)
                {
                    int cx = x + dx, cz = z + dz;
                    if (cx < 0 || cz < 0 || cx >= width || cz >= height || pass == 0 && walls[cz * width + cx]) continue;
                    sum += cells[cz * width + cx];
                    count++;
                }
            return sum * (1f / count);
        }
        static byte Byte(float v) => (byte)(255 * Mathf.Clamp01(v));
        void Point(float x, float z, Vector3 c) { points.Add(new(x, 0, z)); colors.Add(new(Byte(c.x), Byte(c.y), Byte(c.z), 255)); }
        var triangles = new List<int>();
        for (int z = 0; z < height; z++) for (int x = 0; x < width; x++)
        {
            Vector3 a = Corner(x, z), b = Corner(x, z + 1), c = Corner(x + 1, z + 1), d = Corner(x + 1, z);
            int at = points.Count;
            Point(x, z, a); Point(x, z + 1, b); Point(x + 1, z + 1, c); Point(x + 1, z, d);
            Point(x + .5f, z + .5f, walls[z * width + x] ? (a + b + c + d) * .25f : cells[z * width + x] * .5f + (a + b + c + d) * .125f);
            triangles.AddRange([at, at + 1, at + 4, at + 1, at + 2, at + 4, at + 2, at + 3, at + 4, at + 3, at, at + 4]);
        }
        (mesh.vertices, mesh.colors, mesh.triangles, mesh.Sent) = ([.. points], [.. colors], [.. triangles], false);
    }
}
