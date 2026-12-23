using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.CultivatorTools;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Misc;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Two farms of one size. Drones work on the left one, a nano cultivator on the right one.</summary>
internal sealed class CultivatorScene() : Scene(26, 14)
{
    private static readonly string[] Drones = ["PRF_DroneCultivator_I", "PRF_DroneCultivator_II", "PRF_DroneCultivator_II_sun", "PRF_DroneCultivator_III"],
        Nanos = ["PRF_OldTypeCultivator_I", "PRF_OldTypeCultivator_Sun", "PRF_OldTypeCultivator_Xl"];
    private static readonly IntVec3 Dock = new(6, 0, 6), Nano = new(19, 0, 6);
    private readonly Zone_Growing left = new(), right = new();
    private readonly Zone_Stockpile stock = new();
    private readonly Dictionary<Thing, int> loose = new();
    private Building_DroneCultivator dock;
    private Building_Cultivator nano;
    private Building_BeltConveyor belt;
    private FarmErrands errands;
    private int drones = 1, model, crop, stored, sent;
    private bool power = true, roof;

    internal override void Build()
    {
        Plant.Hour = 12;
        Fill(new(0, 0, 26, 1), Concrete);
        Fill(new(0, 12, 26, 2), Concrete);
        Fill(new(0, 0, 1, 14), Concrete);
        Fill(new(12, 0, 2, 14), Concrete);
        Fill(new(25, 0, 1, 14), Concrete);
        Field(new(1, 1, 10, 11));
        Field(new(14, 1, 11, 11));
        Fill(new(11, 1, 1, 11), White);
        Fill(new(20, 6, 6, 1), Concrete);
        Zone(left, new(1, 1, 10, 11));
        Zone(right, new(14, 1, 11, 11));
        Zone(stock, new(11, 1, 1, 11));
        left.cells.Remove(Dock);
        right.cells.RemoveAll(c => c.z == 6 && c.x >= 19);
        belt = Belt(20, 6, 25, 6);
        errands = new(Map, left, stock);
        Building_WorkGiverDroneStation.Errands = errands.Next;
        Decor("Barrels", 13f, 1.6f, 1.5f, 1.5f);
        Decor("Crates", 13f, 10.2f, 1.7f, 1.5f);
        Decor("Cabinet", 13f, 4.4f, 1.5f, 1.5f);
        Decor("Lamp", 2.5f, 12.9f, .9f, .9f);
        Decor("Lamp", 23.5f, 12.9f, .9f, .9f);
        Install();
        Sow();
    }
    private void Install()
    {
        if (dock?.def.defName != Drones[drones])
        {
            dock?.Destroy();
            dock = (Building_DroneCultivator)Place(Drones[drones], Dock.x, Dock.z);
        }
        if (nano?.def.defName != Nanos[model])
        {
            nano?.Destroy();
            nano = (Building_Cultivator)Place(Nanos[model], Nano.x, Nano.z);
            Output(nano, new(20, 0, 6));
        }
        dock.GetComp<CompPowerTrader>().PowerOn = nano.GetComp<CompPowerTrader>().PowerOn = power;
    }
    private void Sow()
    {
        foreach (var t in Map.listerThings.AllThings.Where(t => t is Plant || t.def.category == ThingCategory.Item).ToList()) if (t.Spawned) t.Destroy();
        left.Crop = right.Crop = Crops.All[crop];
        // Cells ripen one after another, so that there is always something to do.
        foreach (var zone in new[] { left, right })
            foreach (var c in zone.cells) Crops.Sow(zone.Crop, c, Map, Mathf.Clamp(.04f + .94f * ((c.x * 7 + c.z * 13) % 20 / 20f) + Rand.Value * .04f, 0, 1));
        errands.Harvested = errands.Sown = stored = sent = 0;
    }
    private static bool Lit(Building b) => b.GetComp<CompPowerTrader>().PowerOn && b.def.GetCompProperties<CompProperties_Glower_ColorPick>() != null;

    internal override void Tick()
    {
        // Fields of the game take days. Here every crop is ready after six minutes.
        float haste = 8 * Crops.All[crop].plant.growDays / 3;
        if (Now % 10 == 0) foreach (var (zone, lamp) in new[] { (left, Lit(dock)), (right, Lit(nano)) })
            foreach (var c in zone.cells)
                if (c.GetPlant(Map) is { } p && (lamp || !roof)) p.Grow(10 * haste, lamp);

        if (Now % 30 != 0) return;
        // A colonist takes full stacks from the stockpile, and whatever lies about where no drone carries it.
        var full = stock.cells.SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToList();
        if (full.Count > 8) { var t = full.OrderByDescending(t => t.stackCount).First(); if (!Pawn_Drone.Taken.Contains(t.Position)) { stored += t.stackCount; t.Destroy(); } }
        foreach (var t in left.cells.Append(Dock).SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToList()) loose.TryAdd(t, Now);
        foreach (var (t, since) in loose.ToList())
        {
            if (!t.Spawned) loose.Remove(t);
            else if (!dock.Does("Hauling") && Now - since > 1500) { t.Destroy(); loose.Remove(t); }
        }
        if (belt.GetThingBy() is { } gone) { sent += gone.stackCount; gone.Destroy(); }
    }
    internal override void Draw()
    {
        base.Draw();
        var reach = dock.GrowingCoverage;
        if (reach != null) Frame.Edges(reach.Where(c => c.InBounds(Map)).ToList(), new(1, 1, 1, .5f));
        int side = nano.def.defName.EndsWith("Xl") ? 11 : 5;
        Frame.Edges(new CellRect(Nano.x - side, Nano.z - side, side * 2 + 1, side * 2 + 1).Cells.Where(c => c.InBounds(Map)).ToList(), new(1, 1, 1, .5f));
        float dark = roof ? .85f : 1 - Plant.Sun;
        if (dark > 0) for (float x = 0; x < 26; x += .2f)
        {
            // A lamp keeps the dark away from its own half.
            float far = Math.Min(Lit(dock) ? Math.Abs(x + .1f - 6.5f) : 99, Lit(nano) ? Math.Abs(x + .1f - 19.5f) : 99);
            Frame.Sprite("", x + .1f, 7, AltitudeLayer.MoteOverhead.AltitudeFor(), .2f, 14, 0, new(.04f, .06f, .14f), dark * .6f * Mathf.Clamp01((far - 5) / 3 + .12f));
        }
        foreach (var (lamp, at) in new[] { ((Building)dock, Dock), (nano, Nano) })
        {
            if (!Lit(lamp)) continue;
            var props = lamp.def.GetCompProperties<CompProperties_Glower_ColorPick>();
            var color = props.glowColor;
            float most = Math.Max(color.r, Math.Max(color.g, color.b));
            Frame.Sprite("Site/Effects/Glow", at.x + .5f, at.z + .5f, AltitudeLayer.MetaOverlays.AltitudeFor(), props.glowRadius * 1.9f, props.glowRadius * 1.9f, 0, new(color.r / most, color.g / most * .96f, color.b / most * .84f), .08f + .14f * dark);
        }
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "drones": drones = (int)value; Install(); break;
            case "nano": model = (int)value; Install(); break;
            case "crop": if (crop != (int)value) { crop = (int)value; Sow(); } break;
            case "hour": Plant.Hour = Building_WorkGiverDroneStation.Hour = value; break;
            case "roof": roof = value > 0; break;
            case "sow": Sow(); break;
            case "power": power = value > 0; Install(); break;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("out", dock.Out);
        yield return ("home", dock.Home);
        yield return ("sleep", dock.IsSleeping ? 1 : 0);
        yield return ("byDrones", errands.Harvested);
        yield return ("sown", errands.Sown);
        yield return ("byNano", sent);
        yield return ("ripeLeft", left.cells.Count(c => c.GetPlant(Map) is { Growth: > .999f }));
        yield return ("ripeRight", right.cells.Count(c => c.GetPlant(Map) is { Growth: > .999f }));
        yield return ("watts", power ? -dock.GetComp<CompPowerTrader>().PowerOutput - nano.GetComp<CompPowerTrader>().PowerOutput : 0);
    }
}
