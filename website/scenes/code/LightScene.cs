using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Misc;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A small base by day and by night: a greenhouse, a corridor, a hall and the road in front of them.</summary>
internal sealed class LightScene() : Scene(26, 14)
{
    private static readonly string[] Tools = ["PRF_Floorspotlight", "PRF_WallLight", "PRF_IndustrialLamp", "PRF_SunWallLight"];
    // The game offers any colour for a lamp. These are the ones on the page, the first is the lamp's own.
    private static readonly ColorInt?[] Colors = [null, new(255, 255, 255, 0), new(255, 70, 60, 0), new(90, 235, 110, 0), new(80, 130, 255, 0), new(255, 80, 230, 0)];
    private static readonly CellRect House = new(1, 4, 24, 10), Green = new(2, 5, 8, 8);
    private ProjectRimFactory.AutoMachineTool.Building_BeltConveyor belt;
    private LightMap light;
    private Watchman watchman;
    private int tool, color, pink;
    private bool power = true;

    /// <summary>Walks round the base. In the dark people are slower.</summary>
    private sealed class Watchman : Walker
    {
        internal Func<IntVec3, float> Light;
        internal bool Slow;
        private int stop, wait = 60;
        private static readonly IntVec3[] Round = [new(2, 0, 1), new(12, 0, 2), new(12, 0, 11), new(12, 0, 7), new(17, 0, 7), new(17, 0, 11), new(22, 0, 6), new(12, 0, 5), new(23, 0, 1), new(12, 0, 2), new(9, 0, 1)];
        protected override void Tick()
        {
            Slow = Light(Position) < .3f;
            if (Slow && Find.TickManager.TicksGame % 5 == 0) return;
            if (Walk() || --wait > 0) return;
            wait = Rand.Range(50, 160);
            stop = (stop + 1) % Round.Length;
            pather.StartPath(Round[stop]);
        }
    }

    internal override void Build()
    {
        Plant.Hour = 22;
        Fill(new(0, 1, 26, 2), Concrete);
        Fill(House, Concrete);
        Fill(new(11, 3, 3, 1), Concrete);
        Fill(new(15, 5, 9, 8), White);
        Fill(new(11, 5, 3, 8), White);
        Field(Green);
        for (int x = House.minX; x <= House.maxX; x++) { if (x != 12) Walls(new(x, 4, 1, 1)); Walls(new(x, 13, 1, 1)); }
        foreach (int x in new[] { 1, 10, 14, 24 }) Walls(new(x, 5, 1, 8));
        foreach (var door in new IntVec3[] { new(14, 0, 7), new(10, 0, 10) }) door.GetFirst<Wall>(Map).Destroy();
        light = new(Map, 26, 14, House.Contains);
        Plant.Light = light.At;

        foreach (var c in Green.Cells) if (c.z != 10) Crops.Sow(Crops.All[(c.x - 2) / 3], c, Map, Mathf.Clamp(.3f + (c.x * 7 + c.z * 13) % 20 * .034f, 0, 1));
        Fill(new(2, 10, 8, 1), Concrete);

        Put("PRF_SunWallLight", 5, 13);
        Put("PRF_WallLight", 14, 10);
        Put("PRF_WallLight", 9, 4);
        Put("PRF_IndustrialLamp", 19, 8);
        foreach (int x in new[] { 3, 9, 16, 22 }) Put("PRF_Floorspotlight", x, 3);

        belt = Belt(15, 10, 23, 10);
        Decor("Crates", 16.2f, 11.9f, 1.8f, 1.6f);
        Decor("Rack", 22.6f, 5.8f, 2, 1.8f);
        Decor("BenchMachine", 17.5f, 5.7f, 3, 1.5f);
        Decor("Cabinet", 11.6f, 12.1f, 1.3f, 1.3f);
        Decor("Plant", 13.4f, 5.6f, 1.1f, 1.1f);
        Decor("Barrels", 24.6f, 2.6f, 1.5f, 1.5f);
        Decor("Grass1", 6.5f, 3.4f, 1.4f, 1.2f);
        Decor("Grass2", 19.4f, 3.4f, 1.4f, 1.2f);
        watchman = Walker.Make<Watchman>("ScientistB", new(8, 0, 1), Map);
        watchman.Light = light.At;
        Paint();
    }
    /// <summary>Builds a lamp if the rules of the mod allow the place.</summary>
    private bool Put(string def, int x, int z)
    {
        var rules = DefDatabase<ThingDef>.GetNamed(def);
        var at = new IntVec3(x, 0, z);
        if (rules.PlaceWorkers?.All(p => p.AllowsPlacing(rules, at, Rot4.North, Map).Accepted) == false) return false;
        if (rules.PlaceWorkers == null && (at.Impassable(Map) || rules.passability != Traversability.Standable && at == watchman?.Position)) return false;
        Place(def, x, z);
        light.Changed = true;
        return true;
    }
    private void Paint()
    {
        foreach (var (lamp, glow) in LightMap.Lamps(Map))
        {
            lamp.GetComp<CompPowerTrader>().PowerOn = power;
            // The sun lamp has its own list of colours in the mod.
            glow.GlowColor = glow.Props is CompProperties_Glower_ColorPick sun ? pink > 0 ? sun.moreColors[0].color : sun.glowColor : Colors[color] ?? glow.Props.glowColor;
        }
        light.Changed = true;
    }
    internal override void Tick()
    {
        if (Now % 10 != 0) return;
        light.Update();
        if (Now % 90 == 0) Send(15, 10, Now % 180 == 0 ? "Steel" : "Component", 25);
        belt.GetThingBy()?.Destroy();
        foreach (var c in Green.Cells) if (c.GetPlant(Map) is { } p) { p.Grow(80 * p.def.plant.growDays / 3); if (p.Growth >= 1) p.Growth = .05f; }
    }
    internal override void Draw()
    {
        base.Draw();
        light.Draw();
    }
    internal override void Pointer(string kind, float x, float z)
    {
        if (kind != "down") return;
        var at = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (!at.InBounds(Map)) return;
        if (LightMap.Lamps(Map).Select(l => l.Lamp).FirstOrDefault(l => l.Position == at) is { } old) { old.Destroy(); light.Changed = true; return; }
        if (Put(Tools[tool], at.x, at.z)) Paint();
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "hour": Plant.Hour = value; light.Changed = true; break;
            case "lamp": tool = (int)value; break;
            case "color": color = (int)value; Paint(); break;
            case "pink": pink = (int)value; Paint(); break;
            case "power": power = value > 0; Paint(); break;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        var lamps = LightMap.Lamps(Map).Select(l => l.Lamp).Where(LightMap.Lit).ToList();
        var floor = House.Cells.Where(c => !c.Impassable(Map)).ToList();
        yield return ("lamps", lamps.Count);
        yield return ("watts", lamps.Sum(l => Math.Abs(l.GetComp<CompPowerTrader>().PowerOutput)));
        yield return ("bright", floor.Count(c => light.At(c) >= .3f) / (float)floor.Count);
        yield return ("grow", Green.Cells.Count(c => c.GetPlant(Map) is { GrowthRate: > 0 }));
        yield return ("rest", new Plant { def = Crops.All[0] }.Resting ? 1 : 0);
        yield return ("slow", watchman.Slow ? 1 : 0);
    }
}
