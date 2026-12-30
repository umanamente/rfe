using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A smart hopper between a stockpile, a belt and goods on the floor. The assembler beside it uses what it holds.</summary>
internal sealed class HopperScene() : Scene(24, 13)
{
    private static readonly string[] Wares = ["Steel", "Cloth", "Component"];
    private static readonly IntVec3 Place0 = new(9, 0, 6);
    private static readonly CellRect Store = new(5, 7, 3, 3), Floor = new(5, 1, 8, 4);
    private Building_SmartHopper hopper;
    private Building_ProgrammableAssembler maker;
    private Building_BeltConveyor loop, gone;
    private int good, most = 75, range = 5, collected, held;
    private bool power = true, take = true;

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_OutputSettings")]
    private static extern OutputSettings Limits(Building_SmartHopper hopper);

    internal override void Build()
    {
        Fill(new(0, 0, 24, 13), Concrete);
        Fill(new(14, 0, 10, 13), Dark);
        Fill(Store, White);
        Zone(new Zone_Stockpile(), Store);
        Walls(new(0, 12, 24, 1));
        loop = Belt(0, 10, 23, 10);
        hopper = (Building_SmartHopper)Place("PRF_SmartHopper", Place0.x, Place0.z, 2);
        hopper.AllowStockpilePickup = hopper.AllowBeltPickup = true;
        maker = Machine("PRF_TypeOneAssembler_I", 11, 6, new(13, 0, 6), Wares.Select(w => Recipe("From" + w, 160, "Chip", 1, (w, 10))).ToArray());
        gone = Belt(13, 6, 23, 6);
        Decor("Rack", 2.2f, 5.4f, 3.2f, 1.6f);
        Decor("Barrels", 1.6f, 2.2f, 1.8f, 1.8f);
        Decor("Crates", 16.4f, 2.2f, 1.9f, 1.7f);
        Decor("BenchMachine", 20.4f, 2.4f, 3.4f, 1.2f);
        Decor("Cabinet", 16.4f, 8.2f, 1.6f, 1.6f);
        Decor("Rack", 20.4f, 8.3f, 3.4f, 1.6f);
        Decor("Barrels", 1.6f, 8.2f, 1.6f, 1.6f);
        Apply();
        for (int i = 0; i < 8; i++) { Drop(Floor, 5); Drop(Store, 3); }
    }
    private void Apply()
    {
        foreach (var b in Map.listerThings.AllThings.OfType<Building>()) if (b.GetComp<CompPowerTrader>() is { } p) p.PowerOn = power;
        maker.GetComp<CompPowerTrader>().PowerOn = power && take;
        var filter = hopper.GetStoreSettings().filter;
        filter.SetAllow(Goods.Get("Chip"), false);
        for (int i = 0; i < Wares.Length; i++) filter.SetAllow(Goods.Get(Wares[i]), good == 0 || good == i + 1);
        var limits = Limits(hopper);
        limits.UseMax = most < 75;
        limits.Max = most;
        var reach = hopper.GetComp<CompPowerWorkSetting>();
        reach.SupplyPowerForRange = (range - reach.Props.floatrange_Range.min) * reach.Props.powerPerStepRange;
    }
    private void Drop(CellRect rect, int most)
    {
        var free = rect.Cells.Where(c => c.GetFirstItem(Map) == null && c.GetFirst<Building>(Map) == null).ToList();
        if (rect.Area - free.Count < most) GenSpawn.Spawn(Goods.Make(Wares[Rand.Range(0, Wares.Length)], Rand.Range(2, 6) * 5), free[Rand.Range(0, free.Count)], Map);
    }
    internal override void Tick()
    {
        if (Now % 110 == 0) Drop(Floor, 6);
        if (Now % 170 == 0) Drop(Store, 4);
        if (Now % 90 == 0) Send(0, 10, Wares[Now / 90 % 3], 15);
        loop.GetThingBy()?.Destroy();
        gone.GetThingBy()?.Destroy();
        int now = Place0.GetFirstItem(Map)?.stackCount ?? 0;
        if (now > held) collected += now - held;
        held = now;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Edges(hopper.GetComp<CompPowerWorkSetting>().GetRangeCells().Where(c => c.InBounds(Map)).ToList(), new(1, 1, 1, .5f));
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "good": good = (int)value; break;
            case "range": range = (int)value; break;
            case "most": most = (int)value; break;
            case "ground": hopper.AllowGroundPickup = value > 0; break;
            case "stock": hopper.AllowStockpilePickup = value > 0; break;
            case "belt": hopper.AllowBeltPickup = value > 0; break;
            case "take": take = value > 0; break;
            case "power": power = value > 0; break;
        }
        Apply();
    }
    internal override void Pointer(string kind, float x, float z)
    {
        var c = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind == "down" && c.InBounds(Map) && !c.Impassable(Map) && c.GetFirstItem(Map) == null && c.GetFirst<Building>(Map) == null)
            GenSpawn.Spawn(Goods.Make(Wares[good == 0 ? Rand.Range(0, 3) : good - 1], 15), c, Map);
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("held", held);
        yield return ("collected", collected);
        yield return ("made", maker.Made.GetValueOrDefault(Goods.Get("Chip")));
        yield return ("watts", power ? -hopper.GetComp<CompPowerTrader>().PowerOutput : 0);
    }
}
