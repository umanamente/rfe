using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Drones;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Web;

/// <summary>Errands for drones on a farm: harvest what is ripe, sow what is empty, carry the harvest to a stockpile.</summary>
internal sealed class FarmErrands(Map map, Zone_Growing field, Zone_Stockpile stock)
{
    private static readonly JobDef Harvest = new() { defName = "Harvest" }, Sowing = new() { defName = "Sow" };
    internal int Harvested, Sown;
    private static float Speed(Building_WorkGiverDroneStation s) => .08f + .115f * (s.ModExtensionDroneSkills?.BaseSkill ?? 10);

    internal Job Next(Building_WorkGiverDroneStation station, Pawn_Drone drone)
    {
        var cells = station.GrowingCoverage;
        float Far(IntVec3 c) => c.DistanceToSquared(drone.Position);
        if (station.Does("Growing"))
        {
            foreach (var c in cells.Where(c => field.cells.Contains(c)).OrderBy(Far))
            {
                if (Pawn_Drone.Taken.Contains(c)) continue;
                var plant = c.GetPlant(map);
                if (plant != null && plant.def == field.Crop && plant.Growth < 1 || station.Position == c) continue;
                int work = (int)((plant != null ? 200 : 170) / Speed(station));
                return new(plant != null ? Harvest : Sowing, c) { Steps = d => plant != null ? Reap(d, plant, work) : Sow(d, c, work) };
            }
        }
        if (station.Does("Hauling") && stock != null)
            foreach (var t in cells.SelectMany(c => c.GetThingList(map)).Where(t => t.def.category == ThingCategory.Item && !stock.cells.Contains(t.Position)).OrderBy(t => Far(t.Position)))
            {
                if (Pawn_Drone.Taken.Contains(t)) continue;
                if (Room(t) is not { } to) break;
                return new(JobDefOf.HaulToCell, t.Position) { Steps = d => Haul(d, t, to) };
            }
        return null;
    }
    private IntVec3? Room(Thing t)
    {
        foreach (var c in stock.cells.OrderBy(c => c.DistanceToSquared(t.Position)))
        {
            if (Pawn_Drone.Taken.Contains(c)) continue;
            var lying = c.GetThingList(map).FirstOrDefault(o => o.def.category == ThingCategory.Item);
            if (lying == null || lying.def == t.def && lying.stackCount + t.stackCount <= t.def.stackLimit) return c;
        }
        return null;
    }
    private IEnumerable<int> Reap(Pawn_Drone d, Plant plant, int work)
    {
        var c = plant.Position;
        if (!d.Take(c)) yield break;
        yield return d.GoTo(c);
        yield return work;
        if (plant.Destroyed) yield break;
        int count = plant.YieldNow();
        plant.PlantCollected(d, PlantDestructionMode.Cut);
        if (count == 0) yield break;
        var crop = ThingMaker.MakeThing(plant.def.plant.harvestedThingDef);
        crop.stackCount = count;
        Harvested += count;
        GenPlace.TryPlaceThing(crop, c, map, ThingPlaceMode.Near);
    }
    private IEnumerable<int> Sow(Pawn_Drone d, IntVec3 c, int work)
    {
        if (!d.Take(c)) yield break;
        yield return d.GoTo(c);
        yield return work;
        if (c.GetPlant(map) != null) yield break;
        Crops.Sow(field.Crop, c, map, .0001f);
        Sown++;
    }
    private static IEnumerable<int> Haul(Pawn_Drone d, Thing t, IntVec3 to)
    {
        if (!d.Take(t) || !d.Take(to)) yield break;
        yield return d.GoTo(t.Position);
        if (t.Destroyed || !t.Spawned) yield break;
        d.PickUp(t);
        yield return 0;
        yield return d.GoTo(to);
        d.Deliver(to);
        yield return 0;
    }
}
