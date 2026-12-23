using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>
/// Two pens, each with its own slaughterhouse and gate. Farm animals arrive at the ordinary one above. The armored one
/// below gets the same animals together with boomalopes and toxalopes. The visitor may send any animal to either pen. New
/// animals walk in from beyond the left edge of the view. The machines stay at their basic range of 7x7 cells, so neither
/// reaches the other pen. Each machine feeds the shared conveyor or an I/O port linked to the digital storage unit.
/// </summary>
internal sealed class SlaughterScene() : Scene(31, 14)
{
    private const int Most = 14;
    /// <summary>One pen: its cells, the way in from the left, the animals that arrive on their own and how many stay.</summary>
    private sealed record Yard(CellRect Pen, CellRect Gate, int[] Kinds, int Wanted)
    {
        internal readonly Queue<int> Waiting = new();
        internal bool Contains(IntVec3 c) => Pen.Contains(c) || Gate.Contains(c);
    }
    private static Yard[] NewYards() => [new(new(4, 8, 9, 5), new(0, 10, 4, 2), [0, 1, 2], 6), new(new(4, 1, 9, 6), new(0, 3, 4, 2), [3, 4, 0, 3, 4, 1, 2], 6)];
    private readonly Yard[] yards = NewYards();
    private static readonly ThingDef[] Species = [Goods.Animal("Sheep"), Goods.Animal("Pig"), Goods.Animal("Cow"), Goods.Animal("Boomer"), Goods.Animal("Toxer")];

    private Building_Slaughterhouse plain, armored;
    private Building_Slaughterhouse[] Stations => [plain, armored];
    private Building_MassStorageUnitPowered store;
    private readonly List<Building_StorageUnitIOPort> ports = new();
    private readonly List<Building_BeltConveyor> ends = new();
    private readonly Dictionary<Corpse, int> lying = new();
    private int processed, keep = 1, chosen, repairAt;
    private float overclock;
    private bool showRange, toPort, power = true;

    internal override void Build()
    {
        Fill(new(14, 0, 17, 14), Concrete);
        Fill(new(13, 2, 1, 5), Stripes);
        Fill(new(13, 8, 1, 5), Stripes);
        Fill(new(23, 0, 8, 14), Dark);
        Fill(new(16, 6, 3, 1), Yellow);
        Fill(new(16, 8, 3, 1), Yellow);
        Pawn_PathFollower.Pen = c => yards.Any(y => y.Contains(c));
        Walls(new(23, 0, 1, 7));
        Walls(new(23, 8, 1, 6));
        Walls(new(14, 13, 9, 1));
        for (int x = 4; x < 13; x++) { Rail(x, 13.35f, false); Rail(x, 7.5f, true); Rail(x, .75f, true); }
        foreach (var gate in yards.Select(y => y.Gate))
            for (int x = 0; x < 4; x++) { Rail(x, gate.minZ + 2.35f, false); Rail(x, gate.minZ - .25f, true); }
        for (int z = 1; z < 13; z++)
        {
            if (!yards.Any(y => y.Gate.Contains(new(3, 0, z)))) Decor("RailSide", 3.55f, z + .2f, 1, 1.2f);
            if (z is 1 or 2 or 6 or 7 or 8 or 12) Decor("RailSide", 13.35f, z + .2f, 1, 1.2f, layer: AltitudeLayer.PawnUnused);
        }
        Decor("Trough", 7, 11.8f, 2.6f, 1.3f);
        Decor("Hay", 10.8f, 12.1f, 1.7f, 1.7f);
        Decor("Barrels", 21.4f, 5.4f, 1.7f, 1.7f);
        Decor("Crates", 16.8f, 1.5f, 2, 1.8f);
        Decor("Crates", 21.4f, 1.5f, 2, 1.8f);
        Decor("Drain", 17.5f, 7.5f, 1, 1, layer: AltitudeLayer.Terrain);
        Decor("Rack", 26.4f, 9.3f, 3.6f, 1.8f);
        Decor("Rack", 26.4f, 5.3f, 3.6f, 1.8f);
        foreach (var (x, z, s) in new[] { (5.3f, 3.4f, 1.1f), (10.1f, 2.2f, .9f), (6.2f, 8.7f, 1f), (11.4f, 9.6f, .9f), (8.6f, 5.7f, .8f), (4.7f, 10.6f, .9f), (7.4f, 1.6f, .8f), (2.5f, 7.2f, 1.2f), (2.9f, 1.4f, 1.1f) })
            Decor("Grass" + (1 + (int)(x * 10) % 3), x, z, s, s, layer: AltitudeLayer.Filth);
        plain = (Building_Slaughterhouse)Place("PRF_Slaughterhouse", 14, 10, 3);
        armored = (Building_Slaughterhouse)Place("PRF_Slaughterhouse_II", 14, 4, 3);
        Belts();
        Ports();
        Apply();
        foreach (var yard in yards)
            for (int i = 0; i < yard.Wanted; i++) Add(yard, yard.Kinds[i % yard.Kinds.Length]);
    }
    private void Rail(int x, float z, bool front) => Decor("Rail", x + .5f, z, layer: front ? AltitudeLayer.PawnUnused : AltitudeLayer.Building);

    private void Apply()
    {
        foreach (var station in Stations)
        {
            foreach (var s in Species) station.Settings[s] = new() { def = s, doSlaughter = true, keepFemaleAdultCount = keep, keepMaleAdultCount = keep };
            var setting = station.GetComp<CompPowerWorkSetting>();
            setting.SupplyPowerForSpeed = overclock * setting.MaxPowerForSpeed;
            station.GetComp<CompPowerTrader>().PowerOn = power;
            var output = station.GetComp<CompOutputAdjustable>();
            var at = station.Position;
            output.SetOutput(output.OutputCells.ToList().IndexOf(new(at.x + 2, 0, !toPort ? at.z : station == plain ? at.z + 1 : at.z - 1)));
        }
        store.GetComp<CompPowerTrader>().PowerOn = power;
        foreach (var port in ports) port.GetComp<CompPowerTrader>().PowerOn = power;
    }
    private void Belts()
    {
        void Line(params (int X, int Z, int Rot)[] cells) { foreach (var (x, z, rot) in cells) { var belt = (Building_BeltConveyor)Place("PRF_Conveyor_Simple_II", x, z, rot); if (x == 29) ends.Add(belt); } }
        Line((16, 10, 1), (17, 10, 1), (18, 10, 1), (19, 10, 2), (19, 9, 2), (19, 8, 2));
        Line((16, 4, 1), (17, 4, 1), (18, 4, 1), (19, 4, 0), (19, 5, 0), (19, 6, 0));
        for (int x = 19; x < 30; x++) Line((x, 7, 1));
    }
    // A port stands next to the first belt of each machine. The visitor chooses which one the machine feeds.
    private void Ports()
    {
        store = (Building_MassStorageUnitPowered)Place("PRF_DigitalStorageUnit_I", 21, 10);
        foreach (int z in new[] { 11, 3 })
        {
            var port = (Building_StorageUnitIOPort)Place("PRF_IOPort_I", 16, z);
            port.BoundStorageUnit = store;
            ports.Add(port);
        }
    }
    private Pawn Add(Yard yard, int kind, IntVec3? at = null)
    {
        var free = yard.Pen.Cells.Where(c => !c.GetThingList(Map).Any(t => t is Pawn)).ToList();
        var cell = free[Rand.Range(0, free.Count)];
        var pawn = (Pawn)ThingMaker.MakeThing(Species[kind]);
        pawn.gender = Gender.Female;
        pawn.ageTracker.AgeChronologicalTicks = Rand.Range(1000, 9000);
        pawn.pather.Home = yard.Pen.Contains;
        GenSpawn.Spawn(pawn, at ?? cell, Map, at == null ? Rot4.Random : Rot4.East);
        if (at is { } entry && !yard.Pen.Contains(entry)) { pawn.Faded = 0; pawn.pather.Send(cell); }
        return pawn;
    }
    private IEnumerable<Pawn> Animals(Yard yard) => Map.listerThings.AllThings.OfType<Pawn>().Where(p => yard.Contains(p.Position));

    // As soon as an animal is gone, the next one walks in. Animals sent by the visitor go first.
    private void Arrive(Yard yard)
    {
        bool sent = yard.Waiting.Count > 0;
        if (!sent && Animals(yard).Count() >= yard.Wanted) return;
        for (int z = yard.Gate.minZ + 1; z >= yard.Gate.minZ; z--)
        {
            if (Animals(yard).Any(p => p.Position.z == z && p.Position.x < 2)) continue;
            Add(yard, sent ? yard.Waiting.Dequeue() : yard.Kinds[Rand.Range(0, yard.Kinds.Length)], new(0, 0, z));
            return;
        }
    }

    internal override void Tick()
    {
        // The cold store takes the carcasses off the ends of the lines.
        foreach (var end in ends) if (end.GetThingBy() is { } taken) { taken.Destroy(); processed++; }
        // A power cut or a full line can leave a carcass on the floor. It is taken away after ten seconds.
        if (Now % 60 == 0)
            foreach (var corpse in Map.listerThings.AllThings.OfType<Corpse>().Where(c => c.Spawned && !ports.Any(p => p.Position == c.Position)).ToList())
                if (!lying.TryAdd(corpse, Now) && Now - lying[corpse] > 600) { lying.Remove(corpse); corpse.Destroy(); processed++; }
        // Someone repairs the damaged machine after a while.
        var mechanism = plain.GetComp<CompBreakdownable>();
        if (!mechanism.BrokenDown) repairAt = 0;
        else if (repairAt == 0) repairAt = Now + 900;
        else if (Now >= repairAt) Repair();
        if (Now % 15 == 0) foreach (var yard in yards) Arrive(yard);
    }
    private void Repair()
    {
        plain.GetComp<CompBreakdownable>().Repair();
        plain.HitPoints = plain.MaxHitPoints;
        repairAt = 0;
    }

    internal override void Draw()
    {
        base.Draw();
        if (showRange) foreach (var station in Stations) station.GetComp<CompPowerWorkSetting>().PostDrawExtraSelectionOverlays();
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "keep": keep = (int)value; break;
            case "speed": overclock = value; break;
            case "zone": showRange = value > 0; return;
            case "line": toPort = value > 0; break;
            case "power": power = value > 0; break;
            case "upper" or "lower": Send(yards[name == "upper" ? 0 : 1], (int)value); return;
            case "repair": Repair(); return;
        }
        Apply();
    }
    internal override void Pointer(string kind, float x, float z)
    {
        var cell = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind != "down" || yards.FirstOrDefault(y => y.Pen.Contains(cell)) is not { } yard || Animals(yard).Count() >= Most) return;
        Add(yard, chosen, cell);
    }
    private void Send(Yard yard, int kind)
    {
        chosen = kind;
        if (Animals(yard).Count() + yard.Waiting.Count < Most) yard.Waiting.Enqueue(kind);
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("upper", Animals(yards[0]).Count());
        yield return ("lower", Animals(yards[1]).Count());
        yield return ("processed", processed + store.StoredItemsCount);
        yield return ("broken", plain.GetComp<CompBreakdownable>().BrokenDown ? 1 : 0);
        yield return ("watts", power ? -Stations.Sum(s => s.GetComp<CompPowerTrader>().PowerOutput) : 0);
        yield return ("cells", plain.GetComp<CompPowerWorkSetting>().GetRange());
    }
}
