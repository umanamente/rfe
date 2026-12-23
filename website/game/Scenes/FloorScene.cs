using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A workshop whose floor the visitor paints.</summary>
internal sealed class FloorScene() : Scene(26, 14)
{
    private static TerrainDef[] Colors => [Yellow, Black, Dark, White, Stripes, StripesLeft, Soil];
    private readonly List<Building_BeltConveyor> ends = new();
    private int tool = 4;
    private bool changed;
    private Vector2? last;

    /// <summary>Walks along the light path.</summary>
    private sealed class Visitor : Walker
    {
        internal IntVec3[] Stops;
        private int stop, wait = 30;
        protected override void Tick()
        {
            if (Walk() || --wait > 0) return;
            wait = Rand.Range(60, 240);
            stop = (stop + 1) % Stops.Length;
            pather.StartPath(Stops[stop]);
        }
    }

    internal override void Build()
    {
        Plan();
        foreach (int x in new[] { 6, 13 })
        {
            Machine("PRF_TypeOneAssembler_I", x, 9, new(x, 0, 11), Recipe(x == 6 ? "Component" : "Steel", 160, x == 6 ? "Component" : "Steel", 5));
            ends.Add(Belt(x, 11, x == 6 ? 12 : 21, 11));
        }
        // The first belt runs into the second one.
        ends.RemoveAt(0);
        Decor("Crates", 19.1f, 8.6f, 1.9f, 1.7f);
        Decor("Crates", 21.2f, 8.4f, 1.9f, 1.7f);
        Decor("Barrels", 19.2f, 6.9f, 1.5f, 1.5f);
        Decor("Rack", 21.3f, 6.9f, 2, 1.8f);
        Decor("Cabinet", 3.7f, 6.8f, 1.4f, 1.4f);
        Decor("Plant", 3.2f, 12, 1.2f, 1.2f);
        Decor("Grass1", 1, 7.4f, 1.3f, 1.1f);
        Decor("Grass3", 24.9f, 4.8f, 1.3f, 1.1f);
        Decor("Rock2", 24.7f, 11.6f, 1.3f, 1.2f);
        Walker.Make<Visitor>("ScientistA", new(2, 0, 3), Map).Stops = [new(8, 0, 4), new(23, 0, 3), new(16, 0, 4), new(16, 0, 9), new(16, 0, 3), new(0, 0, 3)];
        Walker.Make<Visitor>("ScientistB", new(18, 0, 4), Map).Stops = [new(6, 0, 3), new(9, 0, 9), new(9, 0, 4), new(20, 0, 4), new(18, 0, 3)];
    }
    private void Plan()
    {
        Fill(new(0, 0, 26, 14), Soil);
        Fill(new(2, 2, 22, 11), Dark);
        Fill(new(0, 3, 26, 2), White);
        Fill(new(2, 2, 22, 1), Yellow);
        Fill(new(2, 5, 22, 1), Yellow);
        Fill(new(18, 6, 5, 4), Black);
        // Slopes meet in the middle of each side and at the corners.
        foreach (int x in new[] { 6, 13 })
            foreach (var c in new CellRect(x - 2, 7, 5, 5).Cells) Map.terrainGrid.Set(c, c.x < x == c.z < 9 ? Stripes : StripesLeft);
        changed = true;
    }
    internal override void Tick()
    {
        if (Now % 5 == 0) foreach (var belt in ends) belt.GetThingBy()?.Destroy();
    }
    internal override void Draw()
    {
        if (changed) { changed = false; Map.Floor.Build(); }
        base.Draw();
    }
    internal override void Pointer(string kind, float x, float z)
    {
        if (kind is "up" or "cancel") { last = null; return; }
        if (kind == "move" && last == null) return;
        // A quick stroke skips cells between two messages.
        Vector2 to = new(x, z), from = last ?? to;
        int steps = 1 + (int)(3 * Math.Max(Math.Abs(to.x - from.x), Math.Abs(to.y - from.y)));
        for (int i = 0; i <= steps; i++)
        {
            var at = from + (to - from) * (i / (float)steps);
            var c = new IntVec3((int)MathF.Floor(at.x), 0, (int)MathF.Floor(at.y));
            if (!c.InBounds(Map) || Map.terrainGrid.TerrainAt(c) == Colors[tool]) continue;
            Map.terrainGrid.Set(c, Colors[tool]);
            changed = true;
        }
        last = to;
    }
    internal override void Set(string name, float value)
    {
        if (name == "paint") tool = (int)value;
        if (name == "plan") { if (value > 0) Fill(new(0, 0, 26, 14), Soil); else Plan(); changed = true; }
    }
    internal override IEnumerable<(string, float)> State()
    {
        var cells = Map.terrainGrid.Cells.Where(c => c != Soil).ToList();
        yield return ("concrete", cells.Count(c => c.costList.Steel == 1));
        yield return ("striped", cells.Count(c => c.costList.Steel > 1));
        yield return ("steel", cells.Sum(c => c.costList.Steel));
    }
}
