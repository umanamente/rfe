using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Web;

/// <summary>Drones drop goods into chutes. The chutes tip them onto a belt, and arms sort them into four crates.</summary>
internal sealed class CrateScene() : Scene(26, 13)
{
    private static readonly string[] Wares = ["Steel", "Cloth", "Component", "Wood", "Plasteel"];
    private static readonly CellRect Yard = new(1, 1, 6, 10);
    private static readonly (string Def, int X, int Z, int Arm, int Share)[] Row =
        [("PRF_WoodCrate_I", 10, 8, 10, 4), ("PRF_WoodCrate_II", 13, 7, 13, 9), ("PRF_SteelCrate_I", 16, 8, 16, 19), ("PRF_SteelCrate_II", 19, 7, 19, 41)];
    private readonly List<Building_Crate> crates = new();
    private readonly List<Building_ItemSlide> chutes = new();
    private readonly List<Building_ItemPuller> arms = new();
    private Building_DroneStationRefuelable station;
    private Building_BeltConveyor end;
    private int taken;
    private bool power = true, supply = true, take = true;

    internal override void Build()
    {
        Fill(new(0, 0, 26, 13), Concrete);
        Fill(Yard, White);
        Fill(new(9, 5, 13, 4), Dark);
        Walls(new(0, 12, 26, 1));
        Line(8, 3, 0, 7); Line(8, 10, 1, 18);
        end = new IntVec3(24, 0, 10).GetFirst<Building_BeltConveyor>(Map);
        foreach (int z in new[] { 3, 5, 7 }) chutes.Add((Building_ItemSlide)Place("PRF_ItemSlide", 7, z, 1));
        foreach (var (def, x, z, armX, share) in Row)
        {
            var crate = (Building_Crate)Place(def, x, z);
            crates.Add(crate);
            for (int i = 0; i < share; i++) Put(crate, Wares[i % Wares.Length]);
            var arm = (Building_ItemPuller)Place("PRF_SimplePuller_II", armX, 9, 2);
            arm.SetRoute(Rot4.North, Rot4.South);
            arm.ExtractionEnabled = true;
            arms.Add(arm);
        }
        station = (Building_DroneStationRefuelable)Place("PRF_MiniHelper", 3, 5);
        var reach = station.GetComp<ProjectRimFactory.Common.CompPowerWorkSetting>();
        reach.SupplyPowerForRange = 2 * reach.Props.powerPerStepRange;
        Building_WorkGiverDroneStation.Errands = Next;
        Decor("Rack", 12.6f, 2.4f, 3.4f, 1.6f);
        Decor("Rack", 16.6f, 2.4f, 3.4f, 1.6f);
        Decor("BenchMachine", 20.4f, 2.4f, 3.4f, 1.2f);
        Decor("Cabinet", 22.6f, 7.6f, 1.6f, 1.6f);
        Decor("Barrels", 9.9f, 1.8f, 1.6f, 1.6f);
        Decor("Barrels", 22.6f, 5.4f, 1.6f, 1.6f);
        for (int i = 0; i < 7; i++) Drop();
        Apply();
    }
    private void Line(int x, int z, int rot, int count)
    {
        for (; count > 0; count--, x += new Rot4(rot).FacingCell.x, z += new Rot4(rot).FacingCell.z) Place("PRF_Conveyor_Simple_II", x, z, rot);
    }
    /// <summary>Full stacks, so that every stack takes a place of its own.</summary>
    private void Put(Building_Crate crate, string good)
    {
        var item = Goods.Make(good, 75);
        item.Position = crate.Position;
        crate.HandleNewItem(item);
    }
    private void Apply()
    {
        foreach (var b in Map.listerThings.AllThings.OfType<Building>()) if (b.GetComp<CompPowerTrader>() is { } p) p.PowerOn = power;
    }
    private void Drop(IntVec3? at = null)
    {
        var free = Yard.Cells.Where(c => c.GetFirstItem(Map) == null && c.GetFirst<Building>(Map) == null && c.x < 6).ToList();
        if (at == null && free.Count < 38) return;
        GenSpawn.Spawn(Goods.Make(Wares[Rand.Range(0, Wares.Length)], 75), at ?? free[Rand.Range(0, free.Count)], Map);
    }
    private Job Next(Building_WorkGiverDroneStation from, Pawn_Drone drone)
    {
        var item = Yard.Cells.Select(c => c.GetFirstItem(Map)).Where(t => t != null && t.Position.x < 7 && !Pawn_Drone.Taken.Contains(t)).OrderBy(t => t.Position.DistanceToSquared(drone.Position)).FirstOrDefault();
        var chute = chutes.Where(c => c.StoredItemsCount < 3 && !Pawn_Drone.Taken.Contains(c)).OrderBy(c => c.StoredItemsCount * 9 + c.Position.DistanceToSquared(drone.Position)).FirstOrDefault();
        return item == null || chute == null ? null : new(JobDefOf.HaulToCell, item.Position) { Steps = d => Haul(d, item, chute) };
    }
    private static IEnumerable<int> Haul(Pawn_Drone d, Thing item, Building_ItemSlide chute)
    {
        if (!d.Take(item) || !d.Take(chute)) yield break;
        yield return d.GoTo(item.Position);
        if (!item.Spawned) yield break;
        d.PickUp(item);
        yield return 0;
        yield return d.GoTo(chute.Position + new IntVec3(-1, 0, 0));
        if (d.carryTracker.CarriedThing is { } held && chute.AcceptsThing(held)) d.carryTracker.innerContainer.Remove(held);
        yield return 10;
    }
    internal override void Tick()
    {
        if (supply && Now % 75 == 0) Drop();
        if (Now % 20 == 0) end.GetThingBy()?.Destroy();
        // Colonists help themselves from the crates.
        if (take && Now % 110 == 0) Remove(crates.RandomElementByWeight(c => c.StoredItemsCount), 1);
    }
    private void Remove(Building_Crate crate, int count)
    {
        for (; count > 0 && crate.StoredItemsCount > 0; count--) { taken++; crate.StoredItems[0].Destroy(); }
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "supply": supply = value > 0; break;
            case "take": take = value > 0; break;
            case "power": power = value > 0; Apply(); break;
        }
    }
    internal override void Pointer(string kind, float x, float z)
    {
        var c = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind != "down" || !c.InBounds(Map)) return;
        if (c.GetFirst<Building_Crate>(Map) is { } crate) Remove(crate, 99);
        else if (Yard.Contains(c) && c.x < 6 && c.GetFirstItem(Map) == null && c.GetFirst<Building>(Map) == null) Drop(c);
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("wood", crates[0].StoredItemsCount + crates[1].StoredItemsCount);
        yield return ("steel", crates[2].StoredItemsCount + crates[3].StoredItemsCount);
        yield return ("chutes", chutes.Sum(c => c.StoredItemsCount));
        yield return ("taken", taken);
    }
}
