using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Industry.Aquaculture;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Both fish farms on one line. Food comes past them at the front, and the fish leave at the back.</summary>
internal sealed class FishScene() : Scene(30, 18)
{
    private Building_ProgrammableAssembler fresh, salt;
    private Building_BeltConveyor fish;
    private bool power = true, feed = true, take = true;

    internal override void Build()
    {
        Map.Add(new FishTankRenderer(Map));
        Fill(new(0, 0, 30, 18), Concrete);
        Fill(new(8, 7, 13, 5), Dark);
        Fill(new(14, 7, 1, 5), White);
        Fill(new(0, 5, 30, 1), Stripes);
        Fill(new(0, 13, 30, 1), Stripes);
        Fill(new(23, 7, 5, 4), White);
        Walls(new(0, 17, 30, 1));
        Belt(0, 6, 21, 6);
        // The mod leaves the kinds of fish to Odyssey and the fishing mods.
        fresh = Machine("PRF_T1_Aquaculture", 11, 9, new(11, 0, 12), Recipe("PRF_FreshwaterFish", 3000, "Fish", 2, ("PRF_FishFood", 10)));
        salt = Machine("PRF_T2_Aquaculture", 17, 9, new(17, 0, 12), Recipe("PRF_OceanwaterFish", 4000, "Fish", 2, ("PRF_FishFood", 15)));
        fish = Belt(11, 12, 29, 12);
        Decor("Barrels", 14.5f, 10.8f, 1, 1);
        Decor("Cabinet", 14.5f, 9, .95f, .95f);
        Decor("Barrels", 14.5f, 7.5f, 1, 1);
        // Seen on tall screens and in the view from afar.
        Decor("Barrels", 6.4f, 9.2f, 1.8f, 1.8f);
        Decor("Crates", 3.6f, 9.4f, 2, 1.8f);
        Decor("Cabinet", 1.4f, 9.3f, 1.7f, 1.7f);
        Decor("Crates", 24.4f, 9.6f, 1.9f, 1.7f);
        Decor("Barrels", 26.4f, 8.6f, 1.7f, 1.7f);
        Decor("Rack", 3, 15.4f, 3.4f, 1.7f);
        Decor("Rack", 8.6f, 15.4f, 3.4f, 1.7f);
        Decor("Crates", 12.6f, 15.2f, 1.9f, 1.7f);
        Decor("BenchMachine", 17.4f, 15.4f, 3.4f, 1.2f);
        Decor("Cabinet", 21.4f, 15.4f, 1.6f, 1.6f);
        Decor("Rack", 25.6f, 15.4f, 3.4f, 1.7f);
        Decor("Crates", 3, 2.6f, 1.9f, 1.7f);
        Decor("Table", 10, 2.6f, 3.2f, 2.1f);
        Decor("Crates", 15, 2.6f, 1.9f, 1.7f);
        Decor("Barrels", 18.4f, 2.6f, 1.7f, 1.7f);
        Decor("Rack", 24.6f, 2.8f, 3.4f, 1.7f);
    }
    internal override void Tick()
    {
        if (feed && Now % 40 == 0) Send(0, 6, "PRF_FishFood", 5);
        if (take && Now % 20 == 0) fish.GetThingBy()?.Destroy();
    }
    internal override void Draw()
    {
        base.Draw();
        if (!power) return;
        foreach (var tank in new[] { fresh, salt }) Glow(tank, new(.45f, .78f, .81f), .5f, 4);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "feed": feed = value > 0; break;
            case "take": take = value > 0; break;
            case "power": power = value > 0; fresh.GetComp<CompPowerTrader>().PowerOn = salt.GetComp<CompPowerTrader>().PowerOn = power; break;
        }
    }
    private static int Made(Building_ProgrammableAssembler tank) => tank.Made.GetValueOrDefault(Goods.Get("Fish"));
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("fresh", Made(fresh));
        yield return ("salt", Made(salt));
        yield return ("freshWorks", fresh.DisplayOrder != null ? 1 : 0);
        yield return ("saltWorks", salt.DisplayOrder != null ? 1 : 0);
        yield return ("watts", power ? -fresh.GetComp<CompPowerTrader>().PowerOutput - salt.GetComp<CompPowerTrader>().PowerOutput : 0);
    }
}
