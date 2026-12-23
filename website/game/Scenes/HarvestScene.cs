using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AnimalStation;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>
/// One pasture with a shearer, a milker and the large harvester. Hay in the stations brings the animals to them. Belts
/// carry wool, milk and chemfuel out of the pasture.
/// </summary>
internal sealed class HarvestScene() : Scene(31, 14)
{
    private const int Most = 16;
    private static readonly CellRect Pasture = new(3, 1, 15, 12);
    private static readonly ThingDef[] Species = [Goods.Animal("Sheep"), Goods.Animal("Cow"), Goods.Animal("Boomer")];
    private Building_CompHarvester shearer, milker;
    private Building_GenericBodyResourceGatherer large;
    private Building_CompHarvester[] Stations => [shearer, milker, large];
    private readonly List<Building_BeltConveyor> ends = new();
    private readonly Dictionary<Pawn, int> meals = new();
    private readonly Dictionary<Thing, int> lying = new();
    private readonly Dictionary<string, int> yields = new() { ["Wool"] = 0, ["Milk"] = 0, ["Chemfuel"] = 0 };
    private bool feed = true, zone, power = true;
    private float range;

    internal override void Build()
    {
        Fill(new(18, 0, 13, 14), Concrete);
        Fill(new(21, 0, 10, 14), Dark);
        Fill(new(18, 1, 1, 12), Stripes);
        Walls(new(21, 0, 1, 3)); Walls(new(21, 4, 1, 2)); Walls(new(21, 7, 1, 2)); Walls(new(21, 10, 1, 4));
        Pawn_PathFollower.Pen = c => Pasture.Contains(c) && Stations.All(s => s == null || !s.OccupiedRect().Contains(c));
        shearer = Station("PRF_Shearer", 7, 9, 9);
        milker = Station("PRF_Milker", 7, 3, 3);
        large = (Building_GenericBodyResourceGatherer)Station("PRF_GenericAnimalHarvester_II", 13, 6, 6);
        for (int x = 2; x < 18; x++) { Rail(x, 13.35f, false); Rail(x, .75f, true); }
        for (int z = 1; z < 13; z++)
        {
            Decor("RailSide", 2.6f, z + .2f, 1, 1.2f);
            if (z is not (3 or 6 or 9)) Decor("RailSide", 18.35f, z + .2f, 1, 1.2f, layer: AltitudeLayer.PawnUnused);
        }
        Decor("Trough", 4.8f, 12, 2.6f, 1.3f);
        Decor("Hay", 16.4f, 12.1f, 1.7f, 1.7f);
        Decor("Hay", 16.7f, 1.7f, 1.6f, 1.6f);
        Decor("Barrels", 19.9f, 11.6f, 1.6f, 1.6f);
        Decor("Crates", 19.9f, 1.5f, 1.7f, 1.5f);
        Decor("Rack", 24.4f, 11.3f, 3.6f, 1.8f);
        Decor("Rack", 24.4f, 4.5f, 3.4f, 1.6f);
        Decor("Cabinet", 23.4f, 1.4f, 1.7f, 1.7f);
        foreach (var (x, z, s) in new[] { (4.3f, 7.4f, 1.1f), (10.6f, 1.7f, .9f), (11.2f, 11.4f, 1f), (6.1f, 6.3f, .9f), (15.6f, 9.4f, .8f), (4.1f, 2.6f, .9f), (10.9f, 7.7f, .8f), (14.2f, 3.6f, 1f) })
            Decor("Grass" + (1 + (int)(x * 10) % 3), x, z, s, s, layer: AltitudeLayer.Filth);
        Apply();
        foreach (int kind in new[] { 0, 1, 0, 1, 2, 0, 2, 0, 1 }) Add(kind);
    }
    private void Rail(int x, float z, bool front) => Decor("Rail", x + .5f, z, layer: front ? AltitudeLayer.PawnUnused : AltitudeLayer.Building);
    private Building_CompHarvester Station(string def, int x, int z, int line)
    {
        var station = (Building_CompHarvester)Place(def, x, z);
        int right = station.OccupiedRect().maxX + 1;
        var output = station.GetComp<CompOutputAdjustable>();
        output.SetOutput(output.OutputCells.ToList().IndexOf(new(right, 0, line)));
        for (int i = right; i < 30; i++)
        {
            var belt = (Building_BeltConveyor)Place("PRF_Conveyor_Simple_II", i, line, 1);
            if (i == 29) ends.Add(belt);
        }
        foreach (var c in station.OccupiedRect().Cells) GenSpawn.Spawn(Goods.Make("Hay", 75), c, Map);
        return station;
    }
    private void Apply()
    {
        foreach (var s in Stations) s.GetComp<CompPowerTrader>().PowerOn = power;
        var setting = large.GetComp<CompPowerWorkSetting>();
        setting.SupplyPowerForRange = range * setting.MaxPowerForRange;
    }
    private Pawn Add(int kind, IntVec3? at = null)
    {
        if (meals.Count >= Most) return null;
        var free = Pasture.Cells.Where(c => Pawn_PathFollower.Pen(c) && !c.GetThingList(Map).Any(t => t is Pawn)).ToList();
        var pawn = (Pawn)ThingMaker.MakeThing(Species[kind]);
        CompHasGatherableBodyResource body = kind == 0 ? new CompShearable { Product = Goods.Get("Wool"), Amount = 45, Ticks = 2400 }
            : new CompMilkable { Product = Goods.Get(kind == 1 ? "Milk" : "Chemfuel"), Amount = kind == 1 ? 14 : 11, Ticks = 1800 };
        pawn.Attach(body);
        body.Start(Rand.Range(.5f, 1));
        pawn.gender = Gender.Female;
        pawn.pather.Home = Pawn_PathFollower.Pen;
        GenSpawn.Spawn(pawn, at ?? free[Rand.Range(0, free.Count)], Map, Rot4.Random);
        meals[pawn] = Now + Rand.Range(0, 600);
        return pawn;
    }

    private static List<Thing> Hay(Building_CompHarvester s) => s.OccupiedRect().Cells.SelectMany(c => c.GetThingList(s.Map)).Where(t => t.def.defName == "Hay").ToList();
    internal override void Tick()
    {
        // The barn takes the products off the ends of the belts.
        foreach (var end in ends) if (end.GetThingBy() is { } taken) { yields[taken.def.defName] += taken.stackCount; taken.Destroy(); }
        if (Now % 20 != 0) return;
        // Several yields at once do not fit on one belt cell. A hand picks up the rest after ten seconds.
        foreach (var item in Map.listerThings.AllThings.Where(t => t.def.category == ThingCategory.Item && t.def.defName != "Hay").ToList())
            if (!lying.TryAdd(item, Now) && Now - lying[item] > 600) { lying.Remove(item); yields[item.def.defName] += item.stackCount; item.Destroy(); }
        foreach (var (pawn, due) in meals.ToList())
        {
            if (Now < due || pawn.pather.Moving) continue;
            // A hungry animal goes to a station with food. It eats, and the station works on its own schedule.
            var at = Stations.FirstOrDefault(s => s.OccupiedRect().ExpandedBy(1).Contains(pawn.Position) && Hay(s).Count > 0);
            if (at != null)
            {
                var stack = Hay(at)[0];
                stack.SplitOff(Math.Min(6, stack.stackCount)).Destroy();
                at.FeedSampleTick = -1;
                meals[pawn] = Now + Rand.Range(700, 1500);
                continue;
            }
            var full = Stations.Where(s => Hay(s).Count > 0).ToList();
            if (full.Count == 0) continue;
            var goal = full[Rand.Range(0, full.Count)];
            var ring = goal.OccupiedRect().ExpandedBy(1).Cells.Where(c => Pawn_PathFollower.Pen(c) && !c.GetThingList(Map).Any(t => t is Pawn or Building)).ToList();
            if (ring.Count == 0) continue;
            pawn.pather.Send(ring[Rand.Range(0, ring.Count)]);
            meals[pawn] = Now + 260;
        }
        if (!feed || Now % 600 != 0) return;
        foreach (var s in Stations) foreach (var c in s.OccupiedRect().Cells)
        {
            if (c.GetThingList(Map).FirstOrDefault(t => t.def.defName == "Hay") is { } stack) stack.stackCount = 75;
            else GenSpawn.Spawn(Goods.Make("Hay", 75), c, Map);
            s.FeedSampleTick = -1;
        }
    }

    internal override void Draw()
    {
        base.Draw();
        if (zone) large.GetComp<CompPowerWorkSetting>().PostDrawExtraSelectionOverlays();
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "range": range = value; break;
            case "zone": zone = value > 0; break;
            case "power": power = value > 0; break;
            case "mode": large.HarvestMode = value switch { 1 => AnimalHarvestMode.Shearing, 2 => AnimalHarvestMode.Milking, _ => AnimalHarvestMode.Both }; break;
            case "add": Add((int)value); break;
            case "feed":
                feed = value > 0;
                foreach (var s in Stations) foreach (var hay in Hay(s)) if (!feed) hay.Destroy();
                break;
        }
        Apply();
    }
    // Calls the nearest animals to the point.
    internal override void Pointer(string kind, float x, float z)
    {
        var cell = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind != "down" || !Pawn_PathFollower.Pen(cell)) return;
        foreach (var pawn in meals.Keys.OrderBy(p => (p.DrawPos - new Vector3(x, p.DrawPos.y, z)).magnitude).Take(4))
        {
            pawn.pather.Send(cell);
            meals[pawn] = Now + 400;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("wool", yields["Wool"]);
        yield return ("milk", yields["Milk"]);
        yield return ("fuel", yields["Chemfuel"]);
        yield return ("animals", meals.Count);
        yield return ("watts", power ? -Stations.Sum(s => s.GetComp<CompPowerTrader>().PowerOutput) : 0);
        yield return ("cells", large.GetComp<CompPowerWorkSetting>().GetRange());
    }
}
