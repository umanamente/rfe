using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Web;

/// <summary>A workshop, a dining hall and a shore. Each has one drone station, and chores turn up all the time.</summary>
internal sealed class DroneScene() : Scene(26, 14)
{
    private static readonly CellRect Shop = new(1, 1, 10, 12), Hall = new(12, 1, 7, 12), Store = new(1, 1, 10, 2), Shore = new(20, 0, 2, 14);
    private static readonly string[] Wares = ["Steel", "Component", "Cloth", "Wood", "Plasteel"];
    private static readonly JobDef Fishing = new() { defName = "Fish" }, Beat = new() { defName = "BeatFire" }, Clean = new() { defName = "Clean" };
    private Building_DroneStationRefuelable shop, hall, pier;
    private readonly HashSet<IntVec3> blocked = new();
    private readonly List<Thing> stations = new();
    private int range = 5, hallRange = 5, tool, cleaned, hauled, caught, put;
    private int since;
    private bool power = true, recall;
    private static float Hour => (8 + Now / (float)GenDate.TicksPerHour) % 24;

    /// <summary>Dirt or fire on a cell.</summary>
    private sealed class Mess : Thing
    {
        internal static readonly ThingDef Dirt = new() { defName = "Dirt", label = "dirt", category = ThingCategory.Filth, thingClass = typeof(Mess), altitudeLayer = AltitudeLayer.Filth },
            Fire = new() { defName = "Fire", label = "fire", category = ThingCategory.Filth, thingClass = typeof(Mess), altitudeLayer = AltitudeLayer.Item };
        internal string Look = "Dirt1";
        internal float Size = 1;
        protected override void DrawAt(Vector3 at, bool flip = false)
        {
            if (def == Dirt) { Frame.Sprite("Site/Scenery/" + Look, at.x, at.z, AltitudeLayer.Filth.AltitudeFor(), 1.2f, 1.2f, thingIDNumber * 90 % 360, Color.white, .85f); return; }
            float t = Now * .13f + thingIDNumber;
            Frame.Sprite("Site/Effects/Glow", at.x, at.z, AltitudeLayer.MoteLow.AltitudeFor(), 3.4f * Size, 3.4f * Size, 0, new(1, .55f, .2f), .4f + .08f * MathF.Sin(t * 1.7f));
            Frame.Sprite("Site/Scenery/Flame", at.x + .03f * MathF.Sin(t * 2.1f), at.z + .15f, AltitudeLayer.Item.AltitudeFor() + .1f, Size * (1 + .07f * MathF.Sin(t * 1.3f)), Size * (1.1f + .1f * MathF.Sin(t)), 0, Color.white, 1);
        }
    }

    internal override void Build()
    {
        Fill(new(0, 0, 11, 14), Concrete);
        Fill(new(11, 0, 9, 14), Dark);
        foreach (var c in Hall.Cells) if ((c.x + c.z) % 2 == 0) Map.terrainGrid.Set(c, White);
        Fill(Store, White);
        Decor("Water", 23.5f, 7, 6, 14, 0, AltitudeLayer.Terrain);
        Walls(new(0, 13, 19, 1)); Walls(new(0, 0, 19, 1)); Walls(new(0, 1, 1, 12)); Walls(new(11, 1, 1, 12)); Walls(new(19, 0, 1, 5)); Walls(new(19, 9, 1, 5));
        Block("BenchMachine", 3, 11, 3, 1); Block("Rack", 8, 11, 2, 1); Block("Cabinet", 10, 8, 1, 1); Block("Barrels", 1, 6, 1, 1);
        Block("Table", 14, 3, 3, 2);
        Decor("Chair", 14.5f, 5.5f); Decor("Chair", 16.5f, 5.5f); Decor("Chair", 14.5f, 2.3f, 1, 1, 180); Decor("Chair", 16.5f, 2.3f, 1, 1, 180);
        Block("Stove", 14, 11, 2, 1);
        var goods = new Zone_Stockpile();
        Zone(goods, Store);
        shop = Station("PRF_MiniHelper", 5, 6);
        hall = Station("PRF_MiniDroneColumn", 15, 8);
        pier = Station("PRF_MiniHelperFishing", 20, 7);
        Building_WorkGiverDroneStation.Errands = Next;
        Ranges();
        for (int i = 0; i < 3; i++) { Drop(Shop); Soil(Shop); Soil(Hall); }
    }
    private void Block(string look, int x, int z, int w, int h)
    {
        Decor(look, x + w / 2f, z + h / 2f, w * 1.05f, look is "Table" ? 2 : Math.Max(h, 1.3f));
        foreach (var c in new CellRect(x, z, w, h).Cells) blocked.Add(c);
    }
    private Building_DroneStationRefuelable Station(string def, int x, int z)
    {
        var made = (Building_DroneStationRefuelable)Place(def, x, z);
        stations.Add(made);
        blocked.Add(new(x, 0, z));
        return made;
    }
    private void Ranges()
    {
        Reach(shop, range); Reach(hall, hallRange); Reach(pier, 3);
    }
    /// <summary>More range costs power, as the settings of the mod say.</summary>
    private static void Reach(Building_DroneStation station, float cells)
    {
        var comp = station.GetComp<CompPowerWorkSetting>();
        comp.SupplyPowerForRange = (cells - comp.Props.floatrange_Range.min) * comp.Props.powerPerStepRange;
    }
    private bool Free(IntVec3 c) => c.InBounds(Map) && !blocked.Contains(c) && !c.Impassable(Map) && c.GetFirst<Mess>(Map) == null;
    private IntVec3? Spot(CellRect room)
    {
        var free = room.Cells.Where(c => Free(c) && !Store.Contains(c) && !c.GetThingList(Map).Any(t => t.def.category == ThingCategory.Item)).ToList();
        return free.Count == 0 ? null : free[Rand.Range(0, free.Count)];
    }
    private void Drop(CellRect room, IntVec3? at = null)
    {
        if ((at ?? Spot(room)) is { } c) GenSpawn.Spawn(Goods.Make(Wares[Rand.Range(0, Wares.Length)], Rand.Range(1, 4) * 5), c, Map);
    }
    private void Soil(CellRect room, IntVec3? at = null, bool fire = false)
    {
        if ((at ?? Spot(room)) is { } c && Free(c)) GenSpawn.Spawn(new Mess { def = fire ? Mess.Fire : Mess.Dirt, Look = Rand.Value < .5f ? "Dirt1" : "Dirt2", Size = 1 }, c, Map);
    }

    internal override void Tick()
    {
        Building_WorkGiverDroneStation.Hour = Hour;
        if (++since % 420 == 0)
        {
            int goods = Shop.Cells.Where(c => !Store.Contains(c)).Sum(c => c.GetThingList(Map).Count(t => t.def.category == ThingCategory.Item));
            if (goods < 5) Drop(Shop);
            if (Messes(Shop) < 5) Soil(Shop);
            if (Messes(Hall) < 6) Soil(Hall);
        }
        if (Now % 60 != 0) return;
        // Colonists take what the drones have stored.
        var stored = Store.Cells.SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToList();
        if (stored.Count > 11) stored.OrderBy(t => t.thingIDNumber).First().Destroy();
        var fish = Shore.Cells.SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToList();
        if (fish.Count > 5) fish.OrderByDescending(t => t.stackCount).First().Destroy();
        foreach (var fire in Map.listerThings.AllThings.OfType<Mess>().Where(m => m.def == Mess.Fire)) fire.Size = Math.Min(1.4f, fire.Size + .01f);
    }
    private int Messes(CellRect room) => room.Cells.Count(c => c.GetFirst<Mess>(Map) != null);

    // The order of the game: fire first, then hauling, then dirt.
    private Job Next(Building_WorkGiverDroneStation station, Pawn_Drone drone)
    {
        var cells = station.GrowingCoverage;
        float Far(IntVec3 c) => c.DistanceToSquared(drone.Position);
        IEnumerable<T> Near<T>(Func<T, bool> fits) where T : Thing => cells.SelectMany(c => c.GetThingList(Map)).OfType<T>().Where(t => fits(t) && !Pawn_Drone.Taken.Contains(t)).OrderBy(t => Far(t.Position));
        if (station == pier) return station.Does("VCEF_Fishing") ? new(Fishing, station.Position) { Steps = Fish } : null;
        if (station.Does("Firefighter") && Near<Mess>(m => m.def == Mess.Fire).FirstOrDefault() is { } fire) return new(Beat, fire.Position) { Steps = d => PutOut(d, fire) };
        if (station.Does("Hauling") && station == shop)
            foreach (var t in Near<Thing>(t => t.def.category == ThingCategory.Item && !Store.Contains(t.Position)))
            {
                var to = Store.Cells.Where(c => cells.Contains(c) && !Pawn_Drone.Taken.Contains(c) && c.GetThingList(Map).All(o => o.def.category != ThingCategory.Item || o.def == t.def && o.stackCount + t.stackCount <= t.def.stackLimit)).OrderBy(Far).FirstOrDefault(IntVec3.Invalid);
                if (!to.IsValid) break;
                return new(JobDefOf.HaulToCell, t.Position) { Steps = d => Haul(d, t, to) };
            }
        if (station.Does("Cleaning") && Near<Mess>(m => m.def == Mess.Dirt).FirstOrDefault() is { } dirt) return new(Clean, dirt.Position) { Steps = d => Sweep(d, dirt) };
        return null;
    }
    private IEnumerable<int> PutOut(Pawn_Drone d, Mess fire)
    {
        if (!d.Take(fire)) yield break;
        var beside = GenAdj.CellsAdjacent8Way(fire).Where(c => c.InBounds(Map) && !c.Impassable(Map)).OrderBy(c => c.DistanceToSquared(d.Position)).First();
        yield return d.GoTo(beside);
        while (!fire.Destroyed && (fire.Size -= .09f) > .3f) yield return 45;
        if (fire.Destroyed) yield break;
        var at = fire.Position;
        fire.Destroy();
        put++;
        GenSpawn.Spawn(new Mess { def = Mess.Dirt, Look = "Ash" }, at, Map);
    }
    private IEnumerable<int> Haul(Pawn_Drone d, Thing t, IntVec3 to)
    {
        if (!d.Take(t) || !d.Take(to)) yield break;
        yield return d.GoTo(t.Position);
        if (!t.Spawned) yield break;
        int count = t.stackCount;
        d.PickUp(t);
        yield return 0;
        yield return d.GoTo(to);
        if (d.Deliver(to)) hauled += count;
        yield return 0;
    }
    private IEnumerable<int> Sweep(Pawn_Drone d, Mess dirt)
    {
        if (!d.Take(dirt)) yield break;
        yield return d.GoTo(dirt.Position);
        yield return 90;
        if (dirt.Destroyed) yield break;
        dirt.Destroy();
        cleaned++;
    }
    private IEnumerable<int> Fish(Pawn_Drone d)
    {
        var spots = pier.GrowingCoverage.Where(c => c.x == 21).ToList();
        yield return d.GoTo(spots[Rand.Range(0, spots.Count)]);
        yield return 900;
        var fish = Goods.Make("Fish", Rand.Range(2, 5));
        caught += fish.stackCount;
        GenPlace.TryPlaceThing(fish, d.Position + new IntVec3(-1, 0, 0), Map, ThingPlaceMode.Near);
        yield return 30;
    }

    internal override void Draw()
    {
        base.Draw();
        foreach (var s in stations.Cast<Building_WorkGiverDroneStation>()) if (s.GrowingCoverage != null) Frame.Edges(s.GrowingCoverage.Where(c => c.x < 25).ToList(), new(1, 1, 1, .4f));
        if (power) Glow(hall, new(1, .78f, .55f), .4f, 9);
        foreach (var d in Map.listerThings.AllThings.OfType<Pawn_Drone>())
            if (d.CurJobDef == Fishing && !d.pather.MovingNow && d.Position.x == 21)
            {
                float bob = MathF.Sin(Now * .06f) * .04f;
                Frame.Sprite("", 22.35f, d.DrawPos.z + .02f, AltitudeLayer.MoteLow.AltitudeFor(), 1.5f, .035f, 0, new(.95f, .95f, .9f), .7f);
                Frame.Sprite("Site/Effects/Glow", 23.1f, d.DrawPos.z + bob, AltitudeLayer.MoteLow.AltitudeFor() + .01f, .5f, .5f, 0, new(1, .35f, .25f), 1);
            }
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "range": range = (int)value; Ranges(); break;
            case "hallRange": hallRange = (int)value; Ranges(); break;
            case "brush": tool = (int)value; break;
            case "haul": Allow("Hauling", value > 0); break;
            case "clean": Allow("Cleaning", value > 0); break;
            case "fight": Allow("Firefighter", value > 0); break;
            case "fire": Soil(Shop, null, true); Soil(Hall, null, true); break;
            case "recall": recall = value > 0; foreach (var s in stations.Cast<Building_DroneStation>()) s.SetDroneLockdown(recall); break;
            case "power": power = value > 0; foreach (var s in stations.Cast<Building>()) s.GetComp<CompPowerTrader>().PowerOn = power; break;
        }
    }
    private void Allow(string work, bool allowed)
    {
        foreach (var s in stations.Cast<Building_DroneStation>())
            foreach (var key in s.GetWorkSettings.Keys.Where(k => k.defName == work).ToList()) s.GetWorkSettings[key] = allowed;
    }
    internal override void Pointer(string kind, float x, float z)
    {
        var c = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind != "down" || !Shop.Contains(c) && !Hall.Contains(c) || !Free(c)) return;
        if (tool == 1 && Shop.Contains(c)) Drop(Shop, c); else Soil(Shop, c, tool == 2);
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("out", stations.Cast<Building_WorkGiverDroneStation>().Sum(s => s.Out));
        yield return ("home", stations.Cast<Building_WorkGiverDroneStation>().Sum(s => s.Home));
        yield return ("hour", Hour);
        yield return ("rest", pier.IsSleeping ? 1 : 0);
        yield return ("hauled", hauled);
        yield return ("cleaned", cleaned);
        yield return ("caught", caught);
        yield return ("fires", put);
        yield return ("watts", power ? -stations.Cast<Building>().Sum(s => s.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
