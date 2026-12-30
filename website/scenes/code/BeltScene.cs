using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A sorting hall: three belts of different speed, a turntable, a tunnel and three stockpiles.</summary>
internal sealed class BeltScene() : Scene(26, 14)
{
    private static readonly ThingDef[] Sorts = [Goods.Get("Steel"), Goods.Get("Wood"), Goods.Get("Cloth")];
    private readonly List<(IntVec3 Cell, int Good, int Every)> sources = new();
    private readonly List<(CellRect Rect, int Good)> stores = new();
    private Building_BeltSplitter table;
    private BeltStroke stroke;
    private string tool = "belt";
    private int tier = 1, good, delivered;
    private bool feed = true, haul = true, sort = true, tunnels, power = true;
    private readonly Queue<int> times = new();

    internal override void Build()
    {
        Fill(new(0, 0, 26, 14), Concrete);
        Fill(new(0, 0, 3, 14), Dark);
        Fill(new(3, 0, 1, 14), Yellow);
        Walls(new(14, 0, 1, 9));
        Walls(new(14, 12, 1, 2));
        foreach (var (z, i) in new[] { (10, 1), (6, 0), (2, 2) })
        {
            Fill(new(21, z - 1, 5, 3), White);
            var store = new CellRect(22, z - 1, 4, 3);
            Zone(new Zone_Stockpile(), store);
            stores.Add((store, i));
        }
        Fill(new(20, 1, 1, 11), Stripes);
        OverlayDrawHandler_UGConveyor.ShowNetwork = false;
        Line(1, 0, 11, 1, 5);
        Line(1, 5, 11, 2, 5);
        Line(2, 0, 6, 1, 9);
        Line(3, 0, 2, 1, 5);
        Line(3, 5, 2, 0, 4);
        table = (Building_BeltSplitter)Place("PRF_Conveyor_Splitter_I", 9, 6);
        Line(2, 9, 7, 0, 3);
        Line(2, 9, 10, 1, 13);
        Line(2, 9, 5, 2, 3);
        Line(2, 9, 2, 1, 4);
        Tunnel(13, 2, 15);
        Line(2, 16, 2, 1, 6);
        Line(2, 10, 6, 1, 2);
        Tunnel(12, 6, 17);
        Line(2, 18, 6, 1, 4);
        // The first tunnel starts one cell before the wall.
        sources.Add((new(0, 0, 11), 1, 110));
        sources.Add((new(0, 0, 6), 0, 60));
        sources.Add((new(0, 0, 2), 2, 45));
        for (int z = 1; z < 14; z += 4) Decor("Crates", 1.5f, z + (z == 9 ? .2f : -.3f), 1.8f, 1.6f);
        Decor("Cabinet", 12.2f, 12.4f, 1.7f, 1.7f);
        Decor("Barrels", 6.8f, 12.6f, 1.6f, 1.6f);
        Decor("Barrels", 16.4f, 12.6f, 1.6f, 1.6f);
        Decor("Crates", 11.6f, 4.1f, 1.7f, 1.5f);
        Decor("Cabinet", 17.2f, 4.2f, 1.7f, 1.7f);
        Filters();
    }
    private void Line(int mark, int x, int z, int rot, int count)
    {
        for (; count > 0; count--, x += new Rot4(rot).FacingCell.x, z += new Rot4(rot).FacingCell.z) Belt(mark, x, z, rot);
    }
    private void Belt(int mark, int x, int z, int rot)
    {
        var belt = (Building_BeltConveyor)Place(mark switch { 1 => "PRF_Conveyor_Simple_I", 2 => "PRF_Conveyor_Simple_II", _ => "PRF_Conveyor_Simple_III" }, x, z, rot);
        belt.OutputToEntireStockpile = haul;
    }
    private void Tunnel(int from, int z, int to)
    {
        Place("PRF_Conveyor_Connector_To_UG", from, z, 1);
        for (int x = from + 1; x < to; x++) Place("PRF_Conveyor_UG_I", x, z, 1);
        Place("PRF_Conveyor_Connector_To_Floor", to, z, 1);
    }
    private void Filters()
    {
        if (table is not { Spawned: true }) return;
        foreach (var (side, i) in new[] { (Rot4.North, 1), (Rot4.East, 0), (Rot4.South, 2) })
            if (table.OutputLinks.TryGetValue(side, out var link))
                for (int g = 0; g < 3; g++) link.Filter.SetAllow(Sorts[g], !sort || g == i);
    }

    private static Building_BeltConveyor Surface(IntVec3 c, Map map) => c.GetThingList(map).OfType<Building_BeltConveyor>().FirstOrDefault(b => !b.IsUnderground);
    internal override void Tick()
    {
        if (feed) foreach (var (cell, i, every) in sources)
            if (Now % every == 0) Feed(cell, i, 5);
        if (Now % 30 != 0) return;
        foreach (var (rect, _) in stores)
        {
            var stacks = rect.Cells.SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToList();
            if (haul && stacks.Count > 0 && stacks.Sum(s => s.stackCount) > 30)
            {
                var pick = stacks.OrderByDescending(s => s.stackCount).First();
                delivered += pick.stackCount;
                times.Enqueue(Now); times.Enqueue(pick.stackCount);
                pick.Destroy();
            }
        }
    }
    private bool Feed(IntVec3 cell, int i, int count)
    {
        if (Surface(cell, Map) is not { } belt) return false;
        var item = ThingMaker.MakeThing(Sorts[i]);
        item.stackCount = count;
        item.Position = cell;
        return belt.CanAcceptNow(item) && belt.AcceptsThing(item);
    }

    internal override void Draw()
    {
        base.Draw();
        foreach (var (cell, _, _) in sources) Frame.Sprite("Site/Scenery/Chute", cell.x + .1f, cell.z + .5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        if (stroke == null) return;
        for (int i = 0; i < stroke.Count; i++)
            Frame.Sprite("Transit/Belt" + tier, stroke[i].X + .5f, stroke[i].Z + .5f, AltitudeLayer.MetaOverlays.AltitudeFor(), 1, 1, stroke.Direction(i) * 90, new(.75f, 1, .85f), .65f);
        if (stroke.Blocked is { } b) Frame.Edges([new(b.X, 0, b.Z)], Color.red);
    }

    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "tool": tool = value switch { 1 => "erase", 2 => "item", 3 => "table", _ => "belt" }; stroke = null; break;
            case "tier": tier = (int)value; break;
            case "good": good = (int)value; break;
            case "feed": feed = value > 0; break;
            case "haul":
                haul = value > 0;
                // Mixed goods need the whole stockpile. Without hauling only the cell in front fills up, so the queue comes soon.
                foreach (var belt in Map.listerThings.AllThings.OfType<Building_BeltConveyor>()) belt.OutputToEntireStockpile = haul;
                break;
            case "sort": sort = value > 0; Filters(); break;
            case "tunnels": OverlayDrawHandler_UGConveyor.ShowNetwork = value > 0; break;
            case "power":
                power = value > 0;
                foreach (var b in Map.listerThings.AllThings.OfType<Building_BeltConveyor>().ToList()) b.GetComp<CompPowerTrader>().PowerOn = power;
                break;
        }
    }
    private BeltSpace Inspect(BeltCell cell, int direction)
    {
        var c = new IntVec3(cell.X, 0, cell.Z);
        if (!c.InBounds(Map) || c.GetFirst<Wall>(Map) != null) return BeltSpace.Blocked;
        return Surface(c, Map) != null ? BeltSpace.OccupiedBelt : BeltSpace.Free;
    }
    internal override void Pointer(string kind, float x, float z)
    {
        var c = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind == "cancel") { stroke = null; return; }
        if (!c.InBounds(Map)) return;
        switch (tool)
        {
            case "belt":
                if (kind == "down" && Inspect(new(c.x, c.z), 0) != BeltSpace.Blocked) stroke = new(x, z, 1, null, Inspect);
                else if (kind == "move") stroke?.Move(x, z);
                else if (kind == "up" && stroke != null)
                {
                    for (int i = 0; i < stroke.Count; i++)
                    {
                        var at = new IntVec3(stroke[i].X, 0, stroke[i].Z);
                        var old = Surface(at, Map);
                        if (old is Building_BeltSplitter or Building_BeltConveyorUGConnector || old != null && stroke.Count == 1) continue;
                        Remove(at, false);
                        Belt(tier, at.x, at.z, stroke.Direction(i));
                        Surface(at, Map).GetComp<CompPowerTrader>().PowerOn = power;
                    }
                    stroke = null;
                }
                break;
            case "erase": if (kind is "down" or "move") Remove(c, true); break;
            case "table":
                if (kind != "down" || Inspect(new(c.x, c.z), 0) == BeltSpace.Blocked || Surface(c, Map) is Building_BeltSplitter) break;
                Remove(c, false);
                Place("PRF_Conveyor_Splitter_I", c.x, c.z).TryGetComp<CompPowerTrader>().PowerOn = power;
                break;
            case "item": if (kind == "down") Feed(c, good, 1); break;
        }
    }
    private void Remove(IntVec3 c, bool floor)
    {
        var things = c.GetThingList(Map).Where(t => t is Building_BeltConveyor { IsUnderground: false } || floor && t.def.category == ThingCategory.Item).ToList();
        foreach (var t in things) t.Destroy();
        if (table is { Destroyed: true }) table = null;
    }
    internal override IEnumerable<(string, float)> State()
    {
        var belts = Map.listerThings.AllThings.OfType<Building_BeltConveyor>().ToList();
        while (times.Count > 0 && times.Peek() < Now - 1800) { times.Dequeue(); times.Dequeue(); }
        yield return ("belts", belts.Count);
        yield return ("cargo", belts.Count(b => b.GetDirectlyHeldThings().Any));
        yield return ("delivered", delivered);
        yield return ("jam", belts.Count(b => b.IsStuck));
        yield return ("watts", power ? belts.Sum(b => -b.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
