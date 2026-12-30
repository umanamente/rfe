using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A row of workbenches. A S.A.L assembler stands where a colonist would work.</summary>
internal sealed class WorkbenchScene() : Scene(28, 14)
{
    private static readonly string[] Supplies = ["Leather", "Steel", "Wood", "Stone", "Rice"];
    private readonly List<(Building_AutoMachineTool Machine, Building_WorkTable Bench)> places = new();
    private Building_BeltConveyor end, rest;
    private bool power = true, feed = true, benches = true, zone;
    private float range = 1;
    private int next;

    internal override void Build()
    {
        Fill(new(0, 0, 28, 14), Concrete);
        Fill(new(1, 8, 26, 4), Dark);
        Fill(new(0, 2, 28, 1), Stripes);
        Walls(new(0, 13, 28, 1));
        end = Belt(2, 7, 27, 7);
        rest = Belt(0, 5, 27, 5);
        Seat("PRF_AutoCrafterSimple", 4, "BenchTailor", Recipe("Make_Apparel", 420, "Apparel", 1, ("Leather", 30)), 3);
        Seat("PRF_AutoCrafter", 9, "BenchMachine", Recipe("Make_ComponentIndustrial", 900, "Component", 1, ("Steel", 12)), 8);
        Seat("PRF_TheArtMachine", 14, "BenchArt", Recipe("Make_SculptureSmall", 700, "SculptureSmall", 1, ("Wood", 40)), 5);
        Seat("PRF_OverclockedAutoAssembler", 19, "BenchStone", Recipe("Make_StoneBlocks", 1600, "Blocks", 20, ("Stone", 1)), 0);
        Seat("PRF_SALAutoCooker", 24, "Stove", Recipe("CookMealSimple", 300, "MealSimple", 1, ("Rice", 10)), 6);
        foreach (float x in new[] { 1.6f, 6.5f, 11.5f, 16.5f, 21.5f }) Decor("Barrels", x, 11.9f, 1.2f, 1.2f);
        Decor("Rack", 4, 11.9f, 3.2f, 1.5f);
        Decor("Rack", 14, 11.9f, 3.2f, 1.5f);
        Decor("Rack", 24, 11.9f, 3.2f, 1.5f);
        Decor("Crates", 9, 11.8f, 1.7f, 1.5f);
        Decor("Cabinet", 19, 11.9f, 1.5f, 1.5f);
        Decor("Crates", 4, 1, 1.8f, 1.6f);
        Decor("Barrels", 13.6f, 1, 1.5f, 1.5f);
        Decor("Cabinet", 22.6f, 1, 1.5f, 1.5f);
        Apply();
    }
    private void Seat(string def, int x, string picture, RecipeDef recipe, int skill)
    {
        var bench = new ThingDef
        {
            defName = picture, label = picture, thingClass = typeof(Building_WorkTable), size = new(3, 1), passability = Traversability.PassThroughOnly,
            graphicData = new() { texPath = "Site/Scenery/" + picture, drawSize = new(3.5f, 1.17f) }, comps = [new CompProperties_Breakdownable()],
        };
        recipe.Skill = skill;
        recipe.workSkill = new() { defName = def.EndsWith("Cooker") ? "Cooking" : def.Contains("Art") ? "Artistic" : "Crafting" };
        var table = (Building_WorkTable)GenSpawn.Spawn(ThingMaker.MakeThing(bench), new(x, 0, 9), Map, Rot4.North);
        table.billStack.Bills.Add(new() { recipe = recipe });
        // One cell below the middle of the bench, with the arrow towards it.
        var machine = (Building_AutoMachineTool)Place(def, x, 8);
        Output(machine, new(x + 1, 0, 7));
        places.Add((machine, table));
    }
    private void Apply()
    {
        foreach (var (machine, bench) in places)
        {
            machine.GetComp<CompPowerTrader>().PowerOn = power;
            var setting = machine.GetComp<CompPowerWorkSetting>();
            setting.SupplyPowerForRange = range * setting.MaxPowerForRange;
            var part = bench.GetComp<CompBreakdownable>();
            if (part.BrokenDown != benches) continue;
            if (benches) part.Repair(); else part.DoBreakdown();
            // The mod learns about a fault from a patch of the game. The site tells the machine itself.
            machine.NotifyBenchConditionChanged();
        }
    }
    internal override void Tick()
    {
        end.GetThingBy()?.Destroy();
        rest.GetThingBy()?.Destroy();
        if (feed && Now % 45 == 0 && Send(0, 5, Supplies[next % 5], Supplies[next % 5] == "Stone" ? 1 : 40)) next++;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 5.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var (machine, _) in places)
        {
            if (power) Glow(machine, new(.45f, .85f, 1), .3f, 2);
            if (zone) machine.GetComp<CompPowerWorkSetting>().PostDrawExtraSelectionOverlays();
        }
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; break;
            case "feed": feed = value > 0; return;
            case "benches": benches = value > 0; break;
            case "zone": zone = value > 0; return;
            case "range": range = value; break;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("busy", places.Count(p => power && benches && p.Machine.TransitRate > 0));
        yield return ("made", places.Sum(p => p.Bench.Finished));
        yield return ("cells", places[0].Machine.GetAllTargetCells().Count());
        yield return ("watts", power ? -places.Sum(p => p.Machine.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
