using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Two short lines: carcasses become meat and leather, hops become wort and then beer.</summary>
internal sealed class BreweryScene() : Scene(28, 14)
{
    private readonly List<Building_ProgrammableAssembler> tanks = new();
    private Building_ProgrammableAssembler grinder, prepper;
    private Building_BeltConveyor meat, beer;
    private bool power = true, carcasses = true, hops = true, take = true;
    private int body;

    internal override void Build()
    {
        Fill(new(0, 0, 28, 14), Concrete);
        Fill(new(0, 8, 28, 5), White);
        Fill(new(7, 9, 5, 3), Dark);
        Fill(new(4, 2, 5, 5), Dark);
        Fill(new(10, 3, 13, 4), Dark);
        Fill(new(0, 7, 28, 1), Stripes);
        Walls(new(0, 13, 28, 1));
        Belt(0, 10, 7, 10);
        var butcher = Recipe("ButcherCorpseFlesh", 450, "Meat", 42, ("Carcass", 1));
        butcher.Also = [(Goods.Get("Leather"), 18)];
        grinder = Machine("PRF_MeatGrinder", 8, 9, new(10, 0, 10), butcher);
        meat = Belt(10, 10, 27, 10);
        Belt(0, 4, 4, 4);
        prepper = Machine("PRF_SelfPrepper", 5, 3, new(7, 0, 4), Recipe("Make_Wort", 240, "Wort", 10, ("Hops", 50)));
        Belt(7, 4, 21, 4);
        // Fermenting takes three days in the game. A day passes in three seconds here.
        var brew = Recipe("BrewBeer_sixpack", 1200, "Beer", 10, ("Wort", 10));
        for (int x = 11; x <= 19; x += 2) tanks.Add(Machine("PRF_FermentingBarrel", x, 5, new(x, 0, 6), brew));
        beer = Belt(11, 6, 27, 6);
        Decor("Rack", 2.4f, 11.9f, 3.4f, 1.6f);
        Decor("Barrels", 5.6f, 12, 1.4f, 1.4f);
        Decor("Rack", 15, 11.9f, 3.4f, 1.6f);
        Decor("Cabinet", 18.4f, 12, 1.5f, 1.5f);
        Decor("Crates", 21.4f, 11.9f, 1.8f, 1.5f);
        Decor("BenchMachine", 24.8f, 12, 3.4f, 1.2f);
        Decor("Barrels", 23.4f, 4, 1.7f, 1.7f);
        Decor("Barrels", 25.2f, 4, 1.7f, 1.7f);
        Decor("Barrels", 24.3f, 2.6f, 1.7f, 1.7f);
        Decor("Crates", 1.6f, 6.1f, 1.7f, 1.5f);
        Decor("Hay", 2.2f, 1.7f, 2, 1.8f);
        Decor("Crates", 12, 1.6f, 1.9f, 1.7f);
        Decor("Table", 17, 1.6f, 3, 2);
        Decor("Cabinet", 20.4f, 1.6f, 1.6f, 1.6f);
        Apply();
    }
    private IEnumerable<Building_ProgrammableAssembler> All => [grinder, prepper, .. tanks];
    private void Apply() { foreach (var m in All) m.GetComp<CompPowerTrader>().PowerOn = power; }
    internal override void Tick()
    {
        meat.GetThingBy()?.Destroy();
        if (take) beer.GetThingBy()?.Destroy();
        if (carcasses && Now % 150 == 0) Send(0, 10, "Carcass", 1);
        if (hops && Now % 100 == 0) Send(0, 4, "Hops", 25);
    }
    internal override void Draw()
    {
        base.Draw();
        foreach (float z in new[] { 10.5f, 4.5f }) Frame.Sprite("Site/Scenery/Chute", .1f, z, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var m in All) if (m.DisplayPowered) Glow(m, m.def.size.x > 1 ? new(.5f, .85f, .9f) : new(1, .72f, .3f), .3f, 2);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; Apply(); break;
            case "carcasses": carcasses = value > 0; break;
            case "hops": hops = value > 0; break;
            case "take": take = value > 0; break;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("meat", grinder.Made.GetValueOrDefault(Goods.Get("Meat")));
        yield return ("leather", grinder.Made.GetValueOrDefault(Goods.Get("Leather")));
        yield return ("beer", tanks.Sum(t => t.Made.GetValueOrDefault(Goods.Get("Beer"))));
        yield return ("watts", power ? -All.Sum(m => m.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
