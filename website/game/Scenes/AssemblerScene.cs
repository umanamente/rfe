using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Four assemblers on one supply belt, and a recipe database that learns from a workbench.</summary>
internal sealed class AssemblerScene() : Scene(28, 14)
{
    private static readonly string[] Supplies = ["Steel", "Component", "Plasteel", "Gold"];
    private readonly List<Building_ProgrammableAssembler> machines = new();
    private Building_RecipeHolder database;
    private RecipeDef[] orders;
    private Building_BeltConveyor end, rest;
    private bool power = true, feed = true;
    private float speed;
    private int next, order;

    internal override void Build()
    {
        Fill(new(0, 0, 28, 14), Concrete);
        Fill(new(2, 4, 24, 5), Dark);
        Fill(new(0, 1, 28, 1), Stripes);
        Fill(new(9, 10, 9, 3), White);
        Walls(new(0, 13, 28, 1));
        rest = Belt(0, 4, 27, 4);
        end = Belt(2, 8, 27, 8);
        orders =
        [
            Recipe("Make_ComponentIndustrial", 900, "Component", 1, ("Steel", 12)),
            Recipe("Make_PRF_ElectronicChip_I", 1200, "PRF_ElectronicChip_I", 1, ("Gold", 5), ("Component", 1)),
            Recipe("Make_Apparel_PowerArmorHelmet", 1500, "Helmet", 1, ("Plasteel", 20), ("Component", 1)),
        ];
        int x = 4;
        foreach (var name in new[] { "PRF_TypeOneAssembler_I", "PRF_TypeTwoAssembler_I", "PRF_TypeTwoAssembler_II", "PRF_TypeTwoAssembler_III" })
        {
            var machine = Machine(name, x, 6, new(x, 0, 8), orders);
            // An hour of practice takes a second here, so that the lamps of experience light up while somebody looks.
            if (machine is Building_Assembler_Learning pupil) pupil.Lessons = name.EndsWith("_II") ? 45 : name.EndsWith("_III") ? 350 : 200;
            machines.Add(machine);
            x += 6;
        }
        var bench = new ThingDef
        {
            defName = "TableMachining", label = "machining table", thingClass = typeof(Building_WorkTable), size = new(3, 1), passability = Traversability.PassThroughOnly,
            graphicData = new() { texPath = "Site/Scenery/BenchMachine", drawSize = new(3.4f, 1.13f) }, AllRecipes = [.. orders],
        };
        GenSpawn.Spawn(ThingMaker.MakeThing(bench), new(12, 0, 11), Map, Rot4.North);
        database = (Building_RecipeHolder)Place("PRF_RecipeDatabase", 15, 11, 2);
        database.QueuedRecipes = database.LearnableRecipes;
        Decor("Rack", 2.6f, 11.6f, 3.6f, 1.8f);
        Decor("Cabinet", 6, 11.7f, 1.7f, 1.7f);
        Decor("Crates", 8, 11.4f, 1.8f, 1.6f);
        Decor("Rack", 20, 11.6f, 3.6f, 1.8f);
        Decor("Crates", 23.4f, 11.3f, 2, 1.8f);
        Decor("Barrels", 25.6f, 11.4f, 1.6f, 1.6f);
        foreach (float at in new[] { 7.4f, 13.4f, 19.4f }) Decor("Cabinet", at, 6.3f, 1.4f, 1.4f);
        Decor("Barrels", 25.4f, 6.3f, 1.5f, 1.5f);
        Decor("Crates", 3.4f, 2.8f, 1.5f, 1.3f);
        Order(0);
        Apply();
    }
    private void Order(int number)
    {
        order = number;
        foreach (var m in machines) for (int i = 0; i < orders.Length; i++) m.BillStack.Bills[i].suspended = i != number;
    }
    private void Apply()
    {
        foreach (var t in machines.Cast<Building>().Append(database)) t.GetComp<CompPowerTrader>().PowerOn = power;
        var setting = machines[3].GetComp<CompPowerWorkSetting>();
        setting.SupplyPowerForSpeed = speed * setting.MaxPowerForSpeed;
    }
    internal override void Tick()
    {
        end.GetThingBy()?.Destroy();
        rest.GetThingBy()?.Destroy();
        // After the last recipe the case forgets everything and starts again.
        if (database.Recipes.Count == orders.Length && Now % 1200 == 0) { database.Recipes.Clear(); database.QueuedRecipes = database.LearnableRecipes; }
        if (feed && Now % 30 == 0 && Send(0, 4, Supplies[next % 4], Supplies[next % 4] == "Component" ? 2 : 25)) next++;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 4.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var m in machines) if (m.DisplayPowered && m.DisplayOrder != null) Glow(m, m == machines[3] ? new(1, .5f, .3f) : new(.45f, .85f, 1), .3f);
        if (power) Glow(database, new(.45f, .78f, .8f), .3f, 3);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; break;
            case "feed": feed = value > 0; return;
            case "order": Order((int)value); return;
            case "speed": speed = value; break;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("made", machines.Sum(m => m.Finished));
        yield return ("adaptive", System.Math.Min(5, machines[1].EffectiveSpeed));
        yield return ("overclocked", machines[3].EffectiveSpeed);
        yield return ("watts", power ? -machines.Sum(m => m.GetComp<CompPowerTrader>().PowerOutput) - database.GetComp<CompPowerTrader>().PowerOutput : 0);
    }
}
