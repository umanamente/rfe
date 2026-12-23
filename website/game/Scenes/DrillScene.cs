using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Industry;
using ProjectRimFactory.Industry.Drills;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A quarry under a cliff. Drills of every kind drop their finds on one belt.</summary>
internal sealed class DrillScene() : Scene(28, 14)
{
    /// <summary>Finds of a quarry come once in some hours. The scene runs this part of the quarries this many times faster.</summary>
    private const int Rush = 40;
    private static readonly string[] Rocks = ["Granite", "Sandstone", "Limestone", "Slate", "Marble"];
    private readonly List<Building_DeepQuarry> quarries = new();
    private readonly List<Building_BeltConveyor> ends = new();
    private readonly Dictionary<Thing, int> lying = new();
    private Building_Miner plasma;
    private bool power = true, fuel = true;
    private float speed;
    private int stone, metal, scrap;

    internal override void Build()
    {
        // What lies under the ground of this map. Amounts and frequencies are close to those of the game.
        foreach (string rock in Rocks) Ground("Chunk" + rock, 1, 0, 0, 0);
        Ground("Steel", 40, 1, 20, 40); Ground("Silver", 40, 1, 2, 6); Ground("Gold", 40, 1, 1, 4); Ground("Uranium", 40, 1, 1, 3); Ground("Jade", 40, 1, 1, 3); Ground("Plasteel", 40, .05f, 20, 40);
        Fill(new(0, 5, 28, 3), Dark);
        Fill(new(12, 8, 12, 4), Concrete);
        Fill(new(13, 0, 15, 5), Concrete);
        Fill(new(0, 12, 28, 2), Dark);
        for (int row = 0; row < 3; row++) for (int x = 0; x < 24; x++)
        {
            float at = x * 1.2f + row * .45f, z = 13.7f - row * .62f, size = 1.5f + (x * 5 + row * 3) % 4 * .14f;
            if (row == 0 || at is < 13.2f or > 17.7f) Decor("Rock" + (1 + (x * 5 + row * 2 + x / 3) % 3), at, z, size, size, (x * 47 + row * 31) % 40 - 20);
        }
        foreach (var (x, z, r) in new[] { (13.5f, 13.3f, 12), (14.8f, 13.5f, -15), (16.1f, 13.4f, 20), (17.3f, 13.2f, -8), (13.2f, 12.3f, 5), (17.8f, 12.4f, -20) }) Decor("Rock" + (1 + (int)(x * 3) % 3), x, z, 1.7f, 1.7f, r);
        Place("PRF_MineShaft", 15, 12, 0);

        for (int x = 0; x < 28; x++)
        {
            var belt = (Building_BeltConveyor)Place("PRF_Conveyor_Simple_II", x, 6, 1);
            if (x == 26) ends.Add(belt);
        }
        Quarry("PRF_DeepQuarry_mkI", 3, 8);
        Quarry("PRF_DeepQuarry_mkII", 9, 8);
        Quarry("PRF_DeepQuarry_mkII", 12, 8);
        Quarry("PRF_DeepQuarry_mkIII", 17, 8);
        Quarry("PRF_DeepQuarry_mkI", 5, 4);
        Quarry("PRF_DeepQuarry_mkI", 9, 4);
        Quarry("PRF_DeepQuarry_mkIII", 16, 4);
        plasma = (Building_Miner)Place("PRF_BillTypeMiner_I", 22, 8);
        Output(plasma);
        plasma.BillStack.Bills.Add(new() { recipe = new() { defName = "Mine" } });
        Order(0);
        Decor("Crates", 21.4f, 2.6f, 2, 1.8f);
        Decor("Barrels", 24.2f, 3.6f, 1.6f, 1.6f);
        Decor("Rack", 24, 1.2f, 3.4f, 1.6f);
        Decor("Cabinet", 24.9f, 10.9f, 1.6f, 1.6f);
        Decor("Barrels", 1.3f, 10.4f, 1.5f, 1.5f);
        Decor("Crates", 2.2f, 2, 1.8f, 1.6f);
        foreach (var (x, z, s) in new[] { (5.6f, 10.6f, .9f), (.9f, 4.2f, .8f), (11.5f, 1.4f, 1f), (7.4f, 1.9f, .9f), (11.2f, 10.9f, .8f) }) Decor("Grass" + (1 + (int)(x * 10) % 3), x, z, s, s, layer: AltitudeLayer.Filth);
        foreach (var (x, z, s, k) in new[] { (1.6f, 8.8f, .7f, 1), (6.9f, 10.2f, .8f, 2), (12, 3.4f, .8f, 3), (3.4f, .8f, .7f, 2) }) Decor("Rock" + k, x, z, s, s, layer: AltitudeLayer.Filth);
        Apply();
    }
    private static void Ground(string name, int yield, float commonality, int min, int max)
    {
        DefDatabase<ThingDef>.Add(new() { defName = "Mineable" + name, building = new()
        {
            isNaturalRock = true, isResourceRock = commonality > 0, mineableThing = Goods.Get(name), mineableYield = yield, mineableScatterCommonality = commonality, mineableScatterLumpSizeRange = new(min, max),
        } });
    }
    private void Quarry(string def, int x, int z)
    {
        // The given cell is the lower left one above the belt, or the upper left one below it.
        var size = DefDatabase<ThingDef>.GetNamed(def).size;
        var quarry = (Building_DeepQuarry)Place(def, x + (size.x - 1) / 2, (z > 6 ? z - 1 : z - size.z + 2) + (size.z - 1) / 2);
        Output(quarry);
        quarries.Add(quarry);
    }
    private static void Output(ThingWithComps machine)
    {
        var output = machine.GetComp<CompOutputAdjustable>();
        output.SetOutput(output.OutputCells.ToList().FindIndex(c => c.z == 6 && c.x == machine.Position.x));
    }
    private void Order(int kind)
    {
        // The mod takes 1000 units of work for each unit of value and at least 10000.
        var recipe = plasma.BillStack.Bills[0].recipe;
        recipe.Gives = kind == 0 ? (Goods.Get("Steel"), 40) : (Goods.Get("ChunkGranite"), 1);
        recipe.workAmount = kind == 0 ? 76000 : 10000;
    }
    private void Apply()
    {
        foreach (var t in Map.listerThings.AllThings.OfType<Building>())
        {
            if (t is not Building_BeltConveyor && t.GetComp<CompPowerTrader>() is { } line) line.PowerOn = power;
            if (t.GetComp<CompRefuelable>() is not { } tank) continue;
            if (fuel) tank.Refuel(100); else tank.ConsumeFuel(100);
        }
        var setting = plasma.GetComp<CompPowerWorkSetting>();
        setting.SupplyPowerForSpeed = speed * setting.MaxPowerForSpeed;
    }

    internal override void Tick()
    {
        foreach (var end in ends) if (end.GetThingBy() is { } taken) Count(taken);
        for (int i = 0; i < quarries.Count; i++) if ((Now + i * 37) % (GenTicks.TickLongInterval / Rush) == 0) quarries[i].TickLong();
        if (Now % 30 != 0) return;
        if (fuel) foreach (var q in quarries) if (q.GetComp<CompRefuelable>() is { FuelPercentOfMax: < .5f } tank) tank.Refuel(50);
        foreach (var item in Map.listerThings.AllThings.Where(t => t.def.category == ThingCategory.Item).ToList())
            if (!lying.TryAdd(item, Now) && Now - lying[item] > 600) { lying.Remove(item); Count(item); }
    }
    private void Count(Thing item)
    {
        if (item.def.defName == "ChunkSlagSteel") scrap++;
        else if (item.def.defName.StartsWith("Chunk")) stone++;
        else metal += item.stackCount;
        item.Destroy();
    }
    internal override void Draw()
    {
        base.Draw();
        foreach (var t in Map.listerThings.AllThings.OfType<Building>())
        {
            if (t.GetComp<CompDrillDisplay>() is not { } drill || (drill.LightCommand & 1 << 14) == 0) continue;
            var c = ((CompProperties_DrillDisplay)drill.props).glowColor;
            float top = Math.Max(c.r, Math.Max(c.g, c.b)), size = t.def.size.x + 2.6f;
            Frame.Sprite("Site/Effects/Glow", t.DrawPos.x, t.DrawPos.z, AltitudeLayer.Filth.AltitudeFor(2), size, size, 0, new(c.r / top, c.g / top, c.b / top), .5f);
        }
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; break;
            case "fuel": fuel = value > 0; break;
            case "speed": speed = value; break;
            case "order": Order((int)value); return;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        foreach (var q in quarries) yield return ("q" + q.Position.x, (Map.listerThings.AllThings.Contains(q) ? 1 : 0) + 10 * int.Parse(new string(q.GetInspectString().Where(char.IsDigit).DefaultIfEmpty('0').ToArray())));
        yield return ("stone", stone);
        yield return ("metal", metal);
        yield return ("scrap", scrap);
        yield return ("watts", power ? -Map.listerThings.AllThings.OfType<Building>().Where(t => t is not Building_BeltConveyor).Sum(t => t.GetComp<CompPowerTrader>()?.PowerOutput ?? 0) : 0);
    }
}
