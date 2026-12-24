using System.Diagnostics;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;
using Waylith;
using Waylith.Graphics;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private readonly BeltResult field = new();
    private readonly List<Building_BeltConveyor[]> loops = [];

    private IEnumerable<int> Measure(string id)
    {
        try { foreach (int step in FilmBelts(id)) yield return step; }
        finally { RunRequest.Write(Path.Combine(FilmDir,"belts.json"),field); }
    }

    /// <summary>
    /// Closed loops of 100 basic belts fill the screen. Every third belt carries a stack.
    /// Each frame runs exactly one game tick, so all samples contain the same simulation work.
    /// </summary>
    private IEnumerable<int> MeasureBelts(string id)
    {
        (_,field.Build) = IdentifyRun(id);
        map = Find.CurrentMap;
        Find.TickManager.Pause();
        new Harmony("umanamente.rfe.tests.belts").Patch(AccessTools.PropertyGetter(typeof(TickManager),nameof(TickManager.ForcePaused)),
            prefix: new(typeof(MachineTests),nameof(Hold)));
        for (int i = 0; i < 30; i++) yield return 0;
        RecoveryClock(0);
        map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
        foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
        foreach (var thing in map.listerThings.AllThings.Where(t => t.Spawned &&
            t.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant).ToArray())
            if (thing.Spawned) thing.DeSpawn();
        foreach (var cell in map.AllCells)
        {
            map.roofGrid.SetRoof(cell,null);
            map.terrainGrid.SetTerrain(cell,TerrainDefOf.Concrete);
        }
        map.fogGrid.ClearAllFog();
        Find.UIRoot.screenshotMode.Active = true;
        EngineWindow.SetVSyncMode(VSyncMode.Off);
        Find.CameraDriver.config.sizeRange = new FloatRange(2f,60f);
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(),30f);

        for (int i = 0; i < 30; i++) { Uncap(); yield return 0; }
        foreach (var (key,value) in new[]
        {
            ("Processor",SystemInfo.processorType),("Graphics",SystemInfo.graphicsDeviceName),("Driver",SystemInfo.graphicsDeviceVersion),
            ("System",SystemInfo.operatingSystem),("Screen",$"{Screen.width}x{Screen.height}"),("Map",map.Size.ToString()),
            ("Frame limit",EngineApplication.FrameRateCapDescription ?? "none")
        }) field.Conditions[key] = value;

        // Pass 0 lets the runtime compile the hot code and is not kept.
        for (int pass = 0; pass <= BeltResult.Passes; pass++)
        {
            // The order changes between passes, so slow drift does not favour one state.
            var plan = BeltResult.Sizes.SelectMany(size => (size == 0 ? ["empty"] : BeltResult.States).Select(state => (size,state)));
            foreach (var (size,state) in pass % 2 == 0 ? plan.Reverse() : plan)
            {
                foreach (int step in MeasureOne(size,state,pass)) yield return step;
                Report($"{size} {state} pass {pass}: tick {BeltResult.Percentile(field.Samples[^1].Tick,.5):F0} us, frame {BeltResult.Percentile(field.Samples[^1].Frame,.5):F0} us");
                if (pass == 0) field.Samples.Clear();
            }
        }
    }

    private IEnumerable<int> MeasureOne(int size,string state,int pass)
    {
        foreach (var belt in loops.SelectMany(l => l))
        {
            belt.Carrying()?.Destroy();
            belt.Destroy();
        }
        loops.Clear();
        foreach (var wall in map.listerThings.ThingsOfDef(ThingDefOf.Wall).ToArray()) wall.Destroy();
        DebugSettings.unlimitedPower = true;
        foreach (var item in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToArray()) item.Destroy();
        for (int i = 0; i < size / 100; i++) loops.Add(Loop(i % 2 == 0 ? -50 : 0,-25 + i / 2 * 2,state == "blocked"));
        yield return 0;
        foreach (var loop in loops)
            for (int i = 0; i + BeltResult.Spacing <= loop.Length; i += BeltResult.Spacing)
            {
                var steel = ThingMaker.MakeThing(ThingDefOf.Steel);
                // Full stacks never merge, so the load stays the same in a queue.
                steel.stackCount = steel.def.stackLimit;
                if (!loop[i].AcceptsThing(steel)) throw new InvalidDataException("A belt refused its stack.");
            }
        // A blocked loop needs time until the last stack has reached the queue.
        int warm = state == "blocked" ? 4000 : 400;
        for (int i = 0; i < warm; i += 50) { Advance(50); yield return 0; }
        if (state == "unpowered")
        {
            DebugSettings.unlimitedPower = false;
            foreach (var belt in loops.SelectMany(l => l)) belt.GetComp<CompPowerTrader>().PowerOn = false;
            Advance(50);
        }
        GC.Collect();
        for (int i = 0; i < 90; i++) { Uncap(); Advance(1); yield return 0; }

        double[] ticks = new double[BeltResult.Frames], frames = new double[BeltResult.Frames];
        var before = Places();
        int cells = 0;
        long memory = GC.GetAllocatedBytesForCurrentThread(), last = Stopwatch.GetTimestamp();
        for (int i = 0; i < BeltResult.Frames; i++)
        {
            Uncap();
            long start = Stopwatch.GetTimestamp();
            Find.TickManager.DoSingleTick();
            ticks[i] = Micro(Stopwatch.GetTimestamp() - start);
            yield return 0;
            long now = Stopwatch.GetTimestamp();
            frames[i] = Micro(now - last);
            last = now;
        }
        memory = GC.GetAllocatedBytesForCurrentThread() - memory;
        var after = Places();
        if (!before.Keys.ToHashSet().SetEquals(after.Keys)) throw new InvalidDataException($"Stacks changed from {before.Count} to {after.Count}. Outside the belts: " +
            string.Join(", ",map.listerThings.ThingsOfDef(ThingDefOf.Steel).Take(8).Select(t => $"{t.Position - map.Center} x{t.stackCount}")) + ". Lost from " + string.Join(", ",before.Where(p => !after.ContainsKey(p.Key)).Take(8).Select(p => p.Value)));
        foreach (var (stack,place) in before) cells += (after[stack] - place + 100) % 100;
        var view = Find.CameraDriver.CurrentViewRect;
        field.Samples.Add(new(size,state,pass,loops.SelectMany(l => l).Count(b => view.Contains(b.Position)),after.Count,cells,memory,ticks,frames));
    }

    private static double Micro(long span) => span * 1e6 / Stopwatch.Frequency;
    private static void Uncap()
    {
        // Without a value the engine follows the refresh rate of the monitor.
        EngineWindow.TargetFrameRateOverride = 100000;
    }

    /// <summary>Position of every stack along its loop. A belt without power puts its stack down in its own cell.</summary>
    private Dictionary<int,int> Places()
    {
        var found = new Dictionary<int,int>();
        foreach (var loop in loops)
            for (int i = 0; i < loop.Length; i++)
                if ((loop[i].Carrying() ?? loop[i].Position.GetFirstItem(map)) is { } stack) found.Add(stack.thingIDNumber,i);
        return found;
    }

    /// <summary>Two rows of 50 belts that feed each other at both ends. A wall instead of the last belt blocks them.</summary>
    private Building_BeltConveyor[] Loop(int x,int z,bool blocked)
    {
        var loop = new Building_BeltConveyor[blocked ? 99 : 100];
        if (blocked) GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel),At(x,z + 1),map);
        for (int i = 0; i < loop.Length; i++)
        {
            bool lower = i < 50;
            var facing = i == 49 ? Rot4.North : i == 99 ? Rot4.South : lower ? Rot4.East : Rot4.West;
            var belt = (Building_BeltConveyor)ThingMaker.MakeThing(ThingDef.Named("PRF_Conveyor_Simple_I"));
            belt.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(belt,At(x + (lower ? i : 99 - i),z + (lower ? 0 : 1)),map,facing);
            belt.PostMapInit();
            belt.GetComp<CompPowerTrader>().PowerOn = true;
            loop[i] = belt;
        }
        return loop;
    }
}
