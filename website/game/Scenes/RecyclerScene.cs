using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Industry.Machines;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>The spoils of a raid pass three recyclers. One takes the weapons, one the clothes and one the stone.</summary>
internal sealed class RecyclerScene() : Scene(24, 14)
{
    // Work is three times shorter than in the game.
    private const float Work = 1600 / 3f;
    private static readonly string[] Loads = ["Weapon", "Apparel", "Weapon", "Apparel", "ChunkGranite"];
    private readonly List<Building_ProgrammableAssembler> machines = new();
    private Building_BeltConveyor end, rest;
    private bool power = true, feed = true;
    private int load, next, steel, cloth;

    internal override void Build()
    {
        Fill(new(0, 0, 24, 14), Concrete);
        Fill(new(3, 4, 18, 4), Dark);
        Fill(new(0, 1, 24, 1), Stripes);
        Fill(new(0, 10, 7, 3), White);
        Walls(new(0, 13, 24, 1));
        rest = Belt(0, 4, 23, 4);
        end = Belt(4, 7, 23, 7);
        machines.Add(Machine("PRF_Recycler", 5, 5, new(5, 0, 7), Recipe("PRF_Recycle_Weapon", Work, "Steel", 15, ("Weapon", 1))));
        machines.Add(Machine("PRF_Recycler", 11, 5, new(11, 0, 7), Recipe("PRF_Recycle_Apparel", Work, "Cloth", 11, ("Apparel", 1))));
        // Crushed stone leaves nothing behind.
        machines.Add(Machine("PRF_Recycler", 17, 5, new(17, 0, 7), new RecipeDef { defName = "PRF_Destroy_Chunks", label = "destroy stone chunks", workAmount = 200, Needs = [(Goods.Get("ChunkGranite"), 1)], Gives = (null, 0) }));
        Decor("Crates", 1.6f, 11.6f, 2, 1.8f);
        Decor("Crates", 4, 11.4f, 1.8f, 1.6f);
        Decor("Rack", 9.4f, 11.6f, 3.6f, 1.8f);
        Decor("BenchTailor", 14, 11.6f, 3.4f, 1.2f);
        Decor("Cabinet", 17.4f, 11.6f, 1.7f, 1.7f);
        Decor("Rack", 21, 11.6f, 3.6f, 1.8f);
        foreach (float at in new[] { 8.9f, 14.9f, 20.9f }) Decor("Cabinet", at, 6, 1.3f, 1.3f);
        Decor("Barrels", 2.6f, 6.1f, 1.5f, 1.5f);
        Decor("Barrels", 6, 2.8f, 1.4f, 1.4f);
        Decor("Crates", 17.6f, 2.8f, 1.5f, 1.3f);
        foreach (var (name, x) in new[] { ("Weapon", 1), ("Weapon", 3), ("Apparel", 5) }) GenSpawn.Spawn(Goods.Make(name), new(x, 0, 10), Map, Rot4.North);
    }
    internal override void Tick()
    {
        if (end.GetThingBy() is { } made)
        {
            if (made.def == Goods.Get("Steel")) steel += made.stackCount; else cloth += made.stackCount;
            made.Destroy();
        }
        rest.GetThingBy()?.Destroy();
        if (feed && Now % 70 == 0 && Send(0, 4, load == 1 ? "Weapon" : load == 2 ? "Apparel" : load == 3 ? "ChunkGranite" : Loads[next % Loads.Length], 1)) next++;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 4.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var m in machines) if (m.DisplayPowered && m.DisplayOrder != null) Glow(m, new(1, .5f, .2f), .35f, 3.4f);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "load": load = (int)value; break;
            case "feed": feed = value > 0; break;
            case "power": power = value > 0; foreach (var m in machines) m.GetComp<CompPowerTrader>().PowerOn = power; break;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("busy", machines.Count(m => m.DisplayPowered && m.DisplayOrder != null));
        yield return ("steel", steel);
        yield return ("cloth", cloth);
        yield return ("watts", power ? -machines.Sum(m => m.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
