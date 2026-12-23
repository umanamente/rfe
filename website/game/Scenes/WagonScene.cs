using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>
/// Two building sites on both sides of a ridge and a store on the left. The mod plans and drives every trip. The scene
/// only says where the wagon should go and lets two colonists build walls from its cargo.
/// </summary>
internal sealed class WagonScene() : Scene(30, 16)
{
    private const int Portion = 4, Work = 100;
    private static readonly string[] Wares = ["Steel", "Wood", "BlocksGranite"];
    private static readonly IntVec3 Depot = new(3, 0, 6);
    private readonly byte[] ground = new byte[30 * 16];
    private readonly Dictionary<int, float> trees = new();
    private readonly List<(IntVec3 Cell, int Due)> stumps = new();
    private readonly List<Drone> drones = new();
    private readonly List<Vector3> way = new();
    private Site[] sites;
    private Building_MassStorageUnitPowered store;
    private Wagon wagon;
    private WagonTransit trip;
    private int model = 1, steering, engine, bay, arrived, supplied, flash, built, trips, lost, ware;
    private bool auto = true, cutter;

    /// <summary>The outline of a house. Each part is a plan first, then a scaffold and at last a wall.</summary>
    private sealed class Site(CellRect house, IntVec3 park)
    {
        internal readonly CellRect House = house;
        internal readonly IntVec3 Park = park;
        internal readonly List<IntVec3> Cells = house.Cells.Where(c => c.x == house.minX || c.x == house.maxX || c.z == house.minZ || c.z == house.maxZ).ToList();
        internal readonly Dictionary<IntVec3, int> Started = new();
        internal readonly HashSet<IntVec3> Built = new();
        internal int Finished;
        internal Builder Builder;
        internal bool Done => Built.Count == Cells.Count;
        internal IntVec3? Next(IntVec3 from)
        {
            var open = Cells.Where(c => !Started.ContainsKey(c)).ToList();
            return open.Count == 0 ? null : open.MinBy(c => c.DistanceToSquared(from));
        }
        /// <summary>A free cell outside the house, next to the part.</summary>
        internal IntVec3 Beside(IntVec3 c) =>
            c + (c.x == House.minX ? new IntVec3(-1, 0, 0) : c.x == House.maxX ? new(1, 0, 0) : c.z == House.minZ ? new(0, 0, -1) : new(0, 0, 1));
    }

    /// <summary>Takes a load from the wagon and builds with it, part by part.</summary>
    private sealed class Builder : Walker
    {
        internal WagonScene Scene;
        internal Site Site;
        internal int Load;
        private IntVec3? part;
        private bool fetching;
        protected override void Tick()
        {
            if (Walk()) return;
            if (part is { } cell)
            {
                var way = cell - Position;
                Rotation = way.x != 0 ? way.x > 0 ? Rot4.East : Rot4.West : way.z > 0 ? Rot4.North : Rot4.South;
                if (++Site.Started[cell] < Work) return;
                Scene.Finish(Site, cell);
                part = null;
                Load--;
            }
            if (Load > 0)
            {
                part = Site.Next(Position);
                if (part is not { } next) return;
                Site.Started[next] = 0;
                pather.StartPath(Site.Beside(next));
                return;
            }
            if (!Scene.Serves(Site) || Site.Next(Position) == null) { fetching = false; return; }
            if (!fetching) { fetching = true; pather.StartPath(Scene.Beside(Position)); return; }
            fetching = false;
            if (Scene.Take()) Load = Portion;
        }
    }

    /// <summary>A small helper from the drone bay. It carries one part at a time.</summary>
    private sealed class Drone
    {
        internal Site Site;
        internal IntVec3 Cell;
        internal Vector3 At;
        internal int Working;
        internal bool Home;
    }

    internal override void Build()
    {
        Fill(new(0, 3, 6, 7), Concrete);
        Fill(new(2, 5, 4, 3), Stripes);
        store = (Building_MassStorageUnitPowered)Place("PRF_DigitalStorageUnit_I", 1, 8);
        for (int i = 0; i < 60; i++) store.HandleNewItem(Goods.Make(Wares[i % 3], 75));
        Decor("Crates", 4.6f, 8.9f, 1.7f, 1.5f);
        Decor("Barrels", 1.2f, 3.9f, 1.5f, 1.5f);
        Block(new(0, 7, 6, 3));
        Block(new(0, 3, 2, 2));
        sites = [new(new(6, 10, 6, 4), new(8, 0, 8)), new(new(21, 2, 7, 5), new(23, 0, 8))];
        foreach (var s in sites)
        {
            Fill(new(s.House.minX + 1, s.House.minZ + 1, s.House.Width - 2, s.House.Height - 2), Dark);
            Block(s.House);
        }
        // A ridge between the sites. Trees stand in its pass, and the open way leads around the top.
        foreach (var part in new CellRect[] { new(15, 0, 2, 6), new(15, 10, 2, 3) }) Block(part);
        int n = 0;
        foreach (var (x, z, size) in new[] { (15.9f, .6f, 2.6f), (16.2f, 2.2f, 2.5f), (15.8f, 3.8f, 2.6f), (16.1f, 5.2f, 2.2f), (15.9f, 10.6f, 2.3f), (16.1f, 12, 2.2f) })
            Decor("Rock" + (n++ % 3 + 1), x, z, size, size);
        // A narrow wagon fits between the trees, the wide one does not.
        foreach (int z in new[] { 6, 8 }) Plant(new(15, 0, z));
        foreach (var (name, x, z, size) in new[] { ("Tree", 1, 13.2f, 2.8f), ("Tree", 28.8f, 13.4f, 3), ("Bush", 12.2f, 1.2f, 1.4f), ("Bush", 19, 1, 1.4f), ("Tree", 12.6f, 3.2f, 2.6f), ("Tree", 9.6f, 1.6f, 2.8f) })
        {
            Decor(name, x, z, size, name == "Bush" ? 1.1f : size, 0, AltitudeLayer.MoteLow);
            Block(new((int)MathF.Floor(x) - 1, (int)MathF.Floor(z) - 1, 2, 2));
        }
        foreach (var (name, x, z) in new[] { ("Grass1", 7.5f, 5.2f), ("Grass2", 18.4f, 10.3f), ("Grass3", 13.4f, 9.4f), ("Grass1", 24.2f, 11.6f), ("Grass2", 20.2f, 13.2f), ("Grass3", 6.4f, .8f), ("Grass1", 28.9f, 8.8f), ("Grass2", 18.6f, 5.4f) }) Decor(name, x, z, 1.2f, 1, 0, AltitudeLayer.Filth);
        for (int i = 0; i < 2; i++)
        {
            var b = Walker.Make<Builder>(i == 0 ? "ScientistA" : "ScientistB", sites[i].Park + new IntVec3(i == 0 ? -2 : 2, 0, 1), Map);
            (b.Scene, b.Site, sites[i].Builder) = (this, sites[i], b);
        }
        // The second site has already begun.
        foreach (var c in sites[1].Cells.Take(7)) { sites[1].Started[c] = Work; Finish(sites[1], c); }
        built = 0;
        Fit(new Pose(3, 5, 0, 0));
        for (int i = 0; i < 3; i++) Load();
    }
    private void Block(CellRect rect) { foreach (var c in rect.Cells) if (c.InBounds(Map)) ground[c.z * 30 + c.x] = RouteGrid.Blocked; }
    private void Plant(IntVec3 c)
    {
        ground[c.z * 30 + c.x] = RouteGrid.Tree;
        // The same measure as in the mod: the time to cut the tree, as a distance.
        trees[c.z * 30 + c.x] = Cut * 1.5f / 60 + .6f;
    }
    private const int Cut = 75;

    /// <summary>Puts a fresh wagon with the chosen modules on the ground.</summary>
    private void Fit(Pose at)
    {
        var cargo = wagon?.Cargo ?? [];
        wagon = new(model) { Place = at, LastPark = Now, DroneCapacity = bay, DronesDocked = bay, Fuel = wagon?.Fuel ?? 20 };
        for (int i = 0; i < Math.Min(steering, Price.Limit(Module.Steering, wagon.Network)); i++) wagon.Installed.Add(Module.Steering);
        for (int i = 0; i < engine; i++) wagon.Installed.Add(Module.Engine);
        if (cutter) wagon.Installed.Add(Module.Clearing);
        wagon.Cargo.AddRange(cargo.Take(wagon.Capacity));
        trip = null;
        arrived = Now;
        drones.Clear();
    }
    private bool Load()
    {
        if (wagon.Cargo.Count >= wagon.Capacity) return false;
        wagon.Cargo.Add(Goods.Make(Wares[ware++ % 3], 75));
        supplied = Now;
        return true;
    }
    private bool Take()
    {
        if (trip != null || wagon.Cargo.Count == 0) return false;
        wagon.Cargo.RemoveAt(wagon.Cargo.Count - 1);
        return true;
    }
    private Vector3 Middle => trip?.DrawPos ?? Center(wagon.Place);
    private Vector3 Center(Pose p)
    {
        var c = p.Centre(wagon.Profile);
        return new((float)c.X + .5f, 0, (float)c.Z + .5f);
    }
    private bool Serves(Site site) => trip == null && wagon.Cargo.Count > 0 && (Middle - new Vector3(site.House.minX + site.House.Width / 2f, 0, site.House.minZ + site.House.Height / 2f)).magnitude < 7.5f;
    /// <summary>A free cell at the side of the wagon where a colonist can reach the cargo.</summary>
    private IntVec3 Beside(IntVec3 from)
    {
        var at = Middle;
        var under = Under(wagon.Place);
        return Enumerable.Range(0, 49).Select(i => new IntVec3((int)at.x + i % 7 - 3, 0, (int)at.z + i / 7 - 3))
            .Where(c => c.InBounds(Map) && !under.Contains(c) && Ground(c) != RouteGrid.Blocked && under.Any(u => Math.Abs(u.x - c.x) + Math.Abs(u.z - c.z) == 1))
            .DefaultIfEmpty(from).MinBy(c => c.DistanceToSquared(from));
    }
    private byte Ground(IntVec3 c) => ground[c.z * 30 + c.x];
    private HashSet<IntVec3> Under(Pose p)
    {
        var car = wagon.Profile;
        return Enumerable.Range(0, car.Wide ? 4 : car.Length).Select(i => car.Wide ? p.Head + new Point2(i & 1, i >> 1) : p.Part(i)).Select(c => new IntVec3((int)c.X, 0, (int)c.Z)).ToHashSet();
    }
    private void Finish(Site site, IntVec3 cell)
    {
        site.Built.Add(cell);
        Walls(new(cell.x, cell.z, 1, 1));
        built++;
        if (site.Done) site.Finished = Now;
    }

    /// <summary>Asks the mod for a way to a cell and starts the trip.</summary>
    private bool Go(IntVec3 cell)
    {
        if (trip != null || drones.Count > 0 || !cell.InBounds(Map)) return false;
        var car = wagon.Profile;
        // Without the cutter trees are obstacles like all others.
        var cells = cutter ? (byte[])ground.Clone() : ground.Select(b => b == RouteGrid.Tree ? RouteGrid.Blocked : b).ToArray();
        var grid = new RouteGrid(30, 16, cells, cutter && trees.Count > 0 ? trees : null);
        var goals = new List<Pose>();
        for (int d = 0; d < 4; d++) for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++)
        {
            var p = new Pose(cell.x + x, cell.z + z, d, d);
            if (Under(p).Contains(cell) && DriveGeometry.CanPark(grid, car, p)) goals.Add(p);
        }
        goals.RemoveAll(g => !Connected(grid, g));
        var route = goals.Count == 0 ? null : WagonFreeDrive.Plan(grid, car, WagonFreeDrive.At(wagon.Place, car), [.. goals], CancellationToken.None);
        if (route is not { Count: > 0 }) { if (route == null) lost = Now; return false; }
        wagon.Fuel = Math.Max(0, wagon.Fuel - route.Sum(s => s.Cost) / wagon.Range);
        trip = new(wagon, route);
        trips++;
        way.Clear();
        foreach (var leg in route)
            for (int i = 0; i < Math.Max(1, (int)(leg.Step.Length / .45)); i++)
            {
                double at = i * .45;
                var c = leg.Step.Sample(at).Centre;
                if (car.Flex) c = (c + leg.Step.Sample(at, car.Length - 1).Centre) * .5;
                way.Add(new((float)(c.X + leg.From.X) + .5f, 0, (float)(c.Z + leg.From.Z) + .5f));
            }
        return true;
    }
    /// <summary>A quick look at whether the ground leads there at all, because the search of the mod tries every turn before it gives up.</summary>
    private bool Connected(RouteGrid grid, Pose goal)
    {
        int side = wagon.Profile.Wide ? 2 : 1;
        bool Free(int x, int z) { for (int i = 0; i < side * side; i++) if (grid.At(x + i % side, z + i / side) == RouteGrid.Blocked) return false; return true; }
        var seen = new HashSet<(int X, int Z)> { (wagon.Place.X, wagon.Place.Z) };
        var open = new Queue<(int X, int Z)>(seen);
        while (open.TryDequeue(out var c))
        {
            if (c == (goal.X, goal.Z)) return true;
            foreach (var n in new[] { (c.X + 1, c.Z), (c.X - 1, c.Z), (c.X, c.Z + 1), (c.X, c.Z - 1) }) if (Free(n.Item1, n.Item2) && seen.Add(n)) open.Enqueue(n);
        }
        return false;
    }
    private void Drive()
    {
        // The mod slows down before a tree, cuts it and drives on.
        if (cutter && !trip.Cutting)
        {
            var near = trip.Ahead(.7).Where(c => ground[c.Z * 30 + c.X] == RouteGrid.Tree).ToList();
            if (near.Count > 0)
            {
                trip.Brake();
                if (trip.Speed == 0) (trip.CuttingCell, trip.CuttingTicks) = (new(near[0].X, 0, near[0].Z), Cut);
            }
        }
        if (trip.Cutting && --trip.CuttingTicks <= 0)
        {
            var c = trip.CuttingCell;
            ground[c.z * 30 + c.x] = 0;
            trees.Remove(c.z * 30 + c.x);
            stumps.Add((c, Now + 3600));
            trip.CuttingCell = IntVec3.Invalid;
        }
        trip.Advance();
        while (way.Count > 0 && (way[0] - trip.DrawPos with { y = 0 }).magnitude < .5f) way.RemoveAt(0);
        if (!trip.Done) return;
        wagon.Place = trip.End;
        wagon.LastPark = arrived = Now;
        trip = null;
        way.Clear();
    }

    internal override void Tick()
    {
        store.GetComp<CompPowerTrader>().PowerOn = true;
        if (trip != null) Drive();
        else
        {
            bool home = (Middle - Depot.ToVector3Shifted()).magnitude < 4;
            // Haulers load a wagon beside the store. Networked ones receive material wherever they stand.
            if (home && Now % 45 == 0 || wagon.Network && Now % 120 == 0) if (Load() && wagon.Network) flash = Now;
            if (home || wagon.Fuel < 4) wagon.Fuel = Math.Min(20, wagon.Fuel + .1f);
            if (Now % 30 == 0) Dispatch(home);
        }
        foreach (var site in sites)
            if (site.Done && Now - site.Finished > 1500)
            {
                // New plans, so that there is always something to build.
                foreach (var c in site.Built) c.GetFirst<Wall>(Map)?.Destroy();
                site.Built.Clear();
                site.Started.Clear();
            }
        for (int i = stumps.Count - 1; i >= 0; i--)
            if (Now > stumps[i].Due && (Middle - stumps[i].Cell.ToVector3Shifted()).magnitude > 4 && trip == null) { Plant(stumps[i].Cell); stumps.RemoveAt(i); }
        Fly();
    }
    private void Dispatch(bool home)
    {
        if (!auto || Now - arrived < 90 || drones.Count > 0) return;
        if (home && wagon.Cargo.Count < wagon.Capacity) return;
        var here = sites.FirstOrDefault(s => (Middle - s.Park.ToVector3Shifted()).magnitude < 4);
        bool empty = wagon.Cargo.Count == 0;
        if (here != null && here.Next(here.Park) != null && (wagon.Network || !empty)) return;
        if (!wagon.Network && empty) { Go(Depot); return; }
        // To the site that needs the most.
        var next = sites.Where(s => s != here && s.Next(s.Park) != null).OrderByDescending(s => s.Cells.Count - s.Started.Count).FirstOrDefault();
        if (next != null && !Go(next.Park)) arrived = Now + 120;
        else if (next == null && !wagon.Network && !home && here == null) Go(Depot);
    }

    private void Fly()
    {
        if (trip == null && bay > drones.Count && Now % 40 == 0 && wagon.Cargo.Count > 0 && Now - arrived > 60 &&
            sites.FirstOrDefault(Serves) is { } site && site.Next(new((int)Middle.x, 0, (int)Middle.z)) is { } cell && (!auto || site.Cells.Count - site.Started.Count > 2))
        {
            site.Started[cell] = 0;
            drones.Add(new() { Site = site, Cell = cell, At = Middle });
            if (++sorties % Portion == 0) Take();
        }
        for (int i = drones.Count - 1; i >= 0; i--)
        {
            var d = drones[i];
            var to = d.Home ? Middle : d.Cell.ToVector3Shifted();
            to.y = 0;
            var way = to - (d.At with { y = 0 });
            if (way.magnitude > .06f) { d.At = Vector3.MoveTowards(d.At with { y = 0 }, to, .055f); continue; }
            if (d.Home) { drones.RemoveAt(i); continue; }
            d.Working++;
            if (++d.Site.Started[d.Cell] < Work) continue;
            Finish(d.Site, d.Cell);
            d.Home = true;
        }
        wagon.DronesDocked = bay - drones.Count;
    }
    private int sorties;

    internal override void Draw()
    {
        base.Draw();
        float low = AltitudeLayer.Filth.AltitudeFor(3);
        foreach (var site in sites)
            foreach (var c in site.Cells)
                if (!site.Built.Contains(c)) Frame.Sprite(site.Started.GetValueOrDefault(c) > 0 ? "Site/Scenery/Scaffold" : "Site/Scenery/Blueprint", c.x + .5f, c.z + .5f, low, 1, 1, 0, Color.white, 1);
        foreach (int i in trees.Keys) Tree(i % 30, i / 30, 1);
        foreach (var (c, due) in stumps) Frame.Sprite("Site/Scenery/Logs", c.x + .5f, c.z + .5f, low, .8f, .5f, c.x * 40, Color.white, Mathf.Clamp01((due - Now) / 300f));
        void Tree(int x, int z, float size) => Frame.Sprite("Site/Scenery/Tree", x + .5f + (z % 2 - .5f) * .2f, z + .9f, AltitudeLayer.Building.AltitudeFor() + .28f - z * .004f, 2.1f * size, 2.1f * size, 0, Color.white, 1);
        for (int i = 0; i < way.Count; i++) Frame.Sprite("Site/Effects/Glow", way[i].x, way[i].z, low, .34f, .34f, 0, new(1, .95f, .7f), .85f);
        if (way.Count > 0) Frame.Sprite("Site/Effects/Glow", way[^1].x, way[^1].z, low, 1.5f, 1.5f, 0, new(1, .75f, .3f), .5f + .2f * MathF.Sin(Now * .1f));
        if (trip != null) WagonArt.Moving(trip); else WagonArt.Parked(wagon, default);
        float fresh = 1 - (Now - flash) / 50f;
        if (flash > 0 && fresh > 0) Frame.Sprite("Site/Effects/Glow", Middle.x, Middle.z, AltitudeLayer.MoteLow.AltitudeFor(), 3.4f - fresh, 3.4f - fresh, 0, new(.4f, .9f, 1), fresh * .8f);
        foreach (var d in drones)
        {
            float lift = d.Working > 0 && !d.Home ? .1f : .3f;
            Frame.Shadow(d.At.x, d.At.z, .5f, .4f);
            if (!d.Home) Frame.Sprite("Site/Items/Steel", d.At.x, d.At.z + lift - .12f, AltitudeLayer.MoteLow.AltitudeFor(1), .34f, .34f, 0, Color.white, 1);
            Frame.Sprite("Common/DroneModule", d.At.x, d.At.z + lift, AltitudeLayer.MoteLow.AltitudeFor(2), .52f, .52f, Now * 3 % 360, Color.white, 1);
        }
    }
    internal override Vector3 Focus => Middle;
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "model": model = (int)value; Refit(); break;
            case "steer": steering = (int)value; Refit(); break;
            case "engine": engine = (int)value; Refit(); break;
            case "bay": bay = (int)value; Refit(); break;
            case "cutter": cutter = value > 0; Refit(); break;
            case "auto": auto = value > 0; break;
        }
    }
    /// <summary>A module goes in at the store, so the wagon starts there again.</summary>
    private void Refit()
    {
        foreach (var d in drones) if (!d.Home) d.Site.Started.Remove(d.Cell);
        way.Clear();
        Fit(new Pose(model == 1 ? 3 : 5, model == 1 ? 5 : 6, 0, 0));
    }
    internal override void Pointer(string kind, float x, float z)
    {
        if (kind != "down") return;
        var to = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (trip == null && Go(to)) arrived = Now;
        else if (trip != null) lost = Now;
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("state", trip == null ? Now - lost < 150 && lost > 0 ? 4 : drones.Count > 0 ? 3 : 0 : trip.Cutting ? 2 : 1);
        yield return ("speed", (float)(trip?.Speed ?? 0));
        yield return ("cargo", wagon.Cargo.Count);
        yield return ("room", wagon.Capacity);
        yield return ("fuel", wagon.Fuel);
        yield return ("built", built);
        yield return ("trips", trips);
    }
}
