using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>
/// Every transfer arm at work. Two arms empty stockpiles onto belts, one turns a corner, a growzone puller collects a
/// harvest, and three arms in a wall sort the common belt into a cold room.
/// </summary>
internal sealed class PullerScene() : Scene(26, 14)
{
    private static readonly string[] Sorts = ["Steel", "Cloth", "Corn"];
    private readonly List<(CellRect Rect, string Good, int Every)> supplies = new();
    private readonly List<CellRect> stores = new();
    private readonly List<Building_ItemPuller> arms = new();
    private readonly List<Building_ItemPuller> sorters = new();
    private readonly Queue<int> times = new();
    private int delivered;
    private bool filters = true, supply = true, power = true;
    private float overclock;

    internal override void Build()
    {
        Fill(new(0, 0, 26, 14), Concrete);
        Fill(new(0, 0, 6, 4), Soil);
        Fill(new(18, 0, 8, 14), Dark);
        Fill(new(13, 0, 4, 12), Dark);
        Walls(new(17, 0, 1, 14));

        Supply(new(1, 9, 4, 3), "Steel", 130);
        Supply(new(1, 5, 4, 3), "Cloth", 170);
        var field = new CellRect(0, 0, 6, 4);
        Zone(new Zone_Growing(), field);
        supplies.Add((field, "Corn", 150));
        for (int i = 0; i < 18; i++) Decor("CornPlant", .55f + i % 6 * .98f, 3.6f - i / 6 * 1.25f, 1.25f, 1.35f, layer: AltitudeLayer.Filth);

        Arm("PRF_SimplePuller_II", 5, 10, Rot4.West, Rot4.East);
        Line(6, 10, 1, 10);
        // The common belt runs in a loop, so a stack that an arm misses comes round again.
        Line(16, 10, 2, 9);
        Line(16, 1, 3, 2);
        Line(14, 1, 0, 9);
        Arm("PRF_SimplePuller_I", 5, 6, Rot4.West, Rot4.East);
        Line(6, 6, 1, 8);
        Arm("PRF_GrowzonePuller_I", 6, 2, Rot4.West, Rot4.East);
        Line(7, 2, 1, 4);
        Arm("PRF_SimplePuller_II_Side", 11, 2, Rot4.West, Rot4.North);
        Line(11, 3, 0, 3);

        foreach (int z in new[] { 9, 6, 3 })
        {
            sorters.Add(Arm("PRF_SimplePuller_II_Wall", 17, z, Rot4.West, Rot4.East));
            var store = new CellRect(18, z - 1, 4, 3);
            Fill(store, White);
            Zone(new Zone_Stockpile(), store);
            stores.Add(store);
        }
        Decor("Rack", 24, 9.2f, 3.4f, 1.7f);
        Decor("Rack", 24, 6.2f, 3.4f, 1.7f);
        Decor("Rack", 24, 3.2f, 3.4f, 1.7f);
        Decor("Cabinet", 19.1f, 12.3f, 1.7f, 1.7f);
        Decor("Barrels", 23.4f, 12.2f, 1.6f, 1.6f);
        Decor("Cabinet", 8.2f, 12.4f, 1.7f, 1.7f);
        Decor("Crates", 11.4f, 12.3f, 1.8f, 1.6f);
        Decor("Barrels", 9.2f, 4.3f, 1.6f, 1.6f);
        Apply();
        for (int i = 0; i < 3; i++) foreach (var s in supplies) Refill(s.Rect, s.Good);
    }
    private void Supply(CellRect rect, string good, int every)
    {
        Fill(rect, White);
        Zone(new Zone_Stockpile(), rect);
        supplies.Add((rect, good, every));
    }
    private Building_ItemPuller Arm(string def, int x, int z, Rot4 from, Rot4 to)
    {
        var arm = (Building_ItemPuller)Place(def, x, z, from.Opposite.AsInt);
        arm.SetRoute(from, to);
        arm.ExtractionEnabled = true;
        arms.Add(arm);
        return arm;
    }
    private void Line(int x, int z, int rot, int count)
    {
        for (; count > 0; count--, x += new Rot4(rot).FacingCell.x, z += new Rot4(rot).FacingCell.z) Place("PRF_Conveyor_Simple_II", x, z, rot);
    }
    private void Apply()
    {
        foreach (var arm in arms)
        {
            arm.GetComp<CompPowerTrader>().PowerOn = power;
            var setting = arm.GetComp<CompPowerWorkSetting>();
            setting.SupplyPowerForSpeed = overclock * setting.MaxPowerForSpeed;
        }
        foreach (var belt in Map.listerThings.AllThings.OfType<Building_BeltConveyor>()) belt.GetComp<CompPowerTrader>().PowerOn = power;
        for (int i = 0; i < sorters.Count; i++)
            foreach (string good in Sorts) sorters[i].GetStoreSettings().filter.SetAllow(Goods.Get(good), !filters || good == Sorts[i]);
    }
    private List<Thing> Items(CellRect rect) => rect.Cells.SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToList();
    private void Refill(CellRect rect, string good)
    {
        var free = rect.Cells.Where(c => c.GetFirstItem(Map) == null && c.GetFirst<Building>(Map) == null).ToList();
        if (free.Count > rect.Area - 9) GenSpawn.Spawn(Goods.Make(good, Rand.Range(2, 5) * 5), free[Rand.Range(0, free.Count)], Map);
    }

    internal override void Tick()
    {
        if (supply) foreach (var (rect, good, every) in supplies) if (Now % every == 0) Refill(rect, good);
        if (Now % 30 != 0) return;
        foreach (var rect in stores)
        {
            var stacks = Items(rect);
            if (stacks.Count < 6) continue;
            var pick = stacks.OrderByDescending(s => s.stackCount).First();
            delivered += pick.stackCount;
            pick.Destroy();
        }
    }

    internal override void Draw()
    {
        base.Draw();
        foreach (var arm in arms) if (!arm.ExtractionEnabled) Frame.Edges([arm.Position], new(1, .45f, .3f));
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "speed": overclock = value; break;
            case "single": foreach (var arm in arms) arm.TakeSingleItems = value > 0; break;
            case "filters": filters = value > 0; break;
            case "supply": supply = value > 0; break;
            case "power": power = value > 0; break;
        }
        Apply();
    }
    // Turns one arm on or off, as the Operation switch in its window does.
    internal override void Pointer(string kind, float x, float z)
    {
        var cell = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind == "down" && cell.InBounds(Map) && cell.GetFirst<Building_ItemPuller>(Map) is { } arm) arm.ExtractionEnabled = !arm.ExtractionEnabled;
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("moved", delivered + stores.Sum(s => Items(s).Sum(t => t.stackCount)));
        yield return ("busy", arms.Count(a => a.ArmCargo != null));
        yield return ("off", arms.Count(a => !a.ExtractionEnabled));
        yield return ("watts", power ? -arms.Sum(a => a.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
