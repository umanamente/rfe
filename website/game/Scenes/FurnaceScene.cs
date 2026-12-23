using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A smelting shop. One belt brings slag or old clothes to three furnaces, another one takes the steel away.</summary>
internal sealed class FurnaceScene() : Scene(28, 14)
{
    private readonly List<Building_ProgrammableAssembler> furnaces = new();
    private Building_BeltConveyor end, rest;
    private bool power = true, fuel = true, feed = true;
    private int good, steel, burnt;

    internal override void Build()
    {
        Fill(new(0, 0, 28, 14), Concrete);
        Fill(new(2, 3, 9, 8), Dark);
        Fill(new(11, 3, 16, 7), Dark);
        Fill(new(0, 2, 28, 1), Stripes);
        Walls(new(0, 13, 28, 1));
        for (int x = 0; x < 28; x++)
        {
            var belt = (Building_BeltConveyor)Place("PRF_Conveyor_Simple_II", x, 4, 1);
            if (x == 26) rest = belt;
        }
        for (int x = 9; x < 28; x++)
        {
            var belt = (Building_BeltConveyor)Place("PRF_Conveyor_Simple_II", x, 8, 1);
            if (x == 26) end = belt;
        }
        var slag = Recipe("ExtractMetalFromSlag", 400, ("Slag", 1), ("Steel", 15));
        var batch = Recipe("PRF_MetalFromSlagBulk", 1000, ("Slag", 3), ("Steel", 60));
        var burn = Recipe("BurnApparel", 200, ("Apparel", 1), (null, 0));
        Furnace("PRF_FurnaceI", 6, 7, new(9, 0, 8), slag, burn);
        Furnace("PRF_FurnaceII", 14, 6, new(14, 0, 8), batch, burn);
        Furnace("PRF_FurnaceIII", 21, 6, new(21, 0, 8), batch, burn);
        Decor("Rack", 12.4f, 11.6f, 3.6f, 1.8f);
        Decor("Cabinet", 15.8f, 11.7f, 1.7f, 1.7f);
        Decor("Rack", 19.4f, 11.6f, 3.6f, 1.8f);
        Decor("Crates", 24.8f, 11.3f, 2, 1.8f);
        Decor("Barrels", 22.6f, 11.3f, 1.6f, 1.6f);
        Decor("Barrels", 1.4f, 9.4f, 1.6f, 1.6f);
        Decor("Crates", 1.4f, 11.4f, 1.8f, 1.6f);
        foreach (var (x, z) in new[] { (10.6f, 6.2f), (11.4f, 6.4f), (17.4f, 5.9f), (17.9f, 6.6f), (11.1f, 5.6f) }) Decor("Logs", x, z, 1.1f, 1.1f);
        Decor("Crates", 25.2f, 6.3f, 1.8f, 1.6f);
        Decor("Barrels", 4.6f, 1, 1.5f, 1.5f);
        Decor("Cabinet", 20.6f, 1, 1.5f, 1.5f);
        Apply();
    }
    private static RecipeDef Recipe(string name, float work, (string Name, int Count) needs, (string Name, int Count) gives) => new()
    {
        defName = name, workAmount = work, Needs = [(Goods.Get(needs.Name), needs.Count)], Gives = (gives.Name == null ? null : Goods.Get(gives.Name), gives.Count),
    };
    private void Furnace(string def, int x, int z, IntVec3 to, params RecipeDef[] recipes)
    {
        var furnace = (Building_ProgrammableAssembler)Place(def, x, z);
        var output = furnace.GetComp<CompOutputAdjustable>();
        output.SetOutput(output.OutputCells.ToList().IndexOf(to));
        foreach (var recipe in recipes) furnace.BillStack.Bills.Add(new() { recipe = recipe });
        furnaces.Add(furnace);
    }
    private void Apply()
    {
        foreach (var f in furnaces)
        {
            if (f.GetComp<CompPowerTrader>() is { } line) line.PowerOn = power;
            if (f.GetComp<CompRefuelable>() is not { } tank) continue;
            if (fuel) tank.Refuel(50); else tank.ConsumeFuel(50);
        }
    }

    internal override void Tick()
    {
        if (end.GetThingBy() is { } taken) { steel += taken.stackCount; taken.Destroy(); }
        rest.GetThingBy()?.Destroy();
        if (Now % 300 == 0 && fuel) Apply();
        if (!feed || Now % 70 != 0) return;
        var start = new IntVec3(0, 0, 4).GetFirst<Building_BeltConveyor>(Map);
        var item = Goods.Make(good == 0 ? "Slag" : "Apparel");
        item.Position = start.Position;
        if (start.CanAcceptNow(item)) start.AcceptsThing(item);
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 4.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var f in furnaces)
        {
            if (!f.DisplayPowered || f.DisplayOrder == null) continue;
            float size = f.def.size.x + 3;
            Frame.Sprite("Site/Effects/Glow", f.DrawPos.x, f.DrawPos.z - f.def.size.z * .4f, AltitudeLayer.Filth.AltitudeFor(2), size, size * .8f, 0, new(1, .55f, .18f), .45f);
        }
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; break;
            case "fuel": fuel = value > 0; break;
            case "feed": feed = value > 0; return;
            case "good":
                if (good == (int)value) return;
                // The belt starts with the new load at once.
                good = (int)value;
                for (int x = 0; x < 28; x++) new IntVec3(x, 0, 4).GetFirst<Building_BeltConveyor>(Map).GetThingBy()?.Destroy();
                return;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("busy", furnaces.Count(f => f.DisplayPowered && f.DisplayOrder != null));
        yield return ("steel", steel);
        yield return ("batches", furnaces.Sum(f => f.Finished));
        yield return ("watts", power ? -furnaces.Sum(f => f.GetComp<CompPowerTrader>()?.PowerOutput ?? 0) : 0);
    }
}
