using System.Globalization;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private static float subTick;
    private static readonly int clockId = Shader.PropertyToID("_RFETransitTick");
    private static FieldInfoBox nowField;
    private sealed record FieldInfoBox(System.Reflection.FieldInfo Field);
    private static MachineTests self;

    private static void ShiftClock()
    {
        int tick = Find.TickManager.TicksGame;
        var now = new Vector4(tick % 10000 + subTick - 1, tick / 10000, self.ReadCycle(), 0);
        Shader.SetGlobalVector(clockId, now);
        nowField.Field?.SetValue(null, now);
    }

    private readonly List<(Building_BeltConveyor[] Line, int Every, int Release)> film2 = [];
    private int produced, keptAt;

    private IEnumerable<int> FilmBelts(string id)
    {
        (_, field.Build) = IdentifyRun(id);
        self = this;
        map = Find.CurrentMap;
        Find.TickManager.Pause();
        var display = AccessTools.TypeByName("ProjectRimFactory.AutoMachineTool.TransitDisplay");
        clockField = AccessTools.Field(display, "beltClock");
        clockCycle = AccessTools.Property(clockField.FieldType, "Cycle");
        nowField = new(display.GetField("now", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
        var h = new Harmony("umanamente.rfe.tests.beltfilm");
        h.Patch(AccessTools.Method(display, "PublishClock"), postfix: new(typeof(MachineTests), nameof(ShiftClock)));
        QuietScreen();
        for (int i = 0; i < 30; i++) yield return 0;
        RecoveryClock(0);
        map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
        foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
        foreach (var thing in map.listerThings.AllThings.Where(t => t.Spawned &&
            t.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant).ToArray())
            if (thing.Spawned) thing.DeSpawn();
        foreach (var cell in map.AllCells)
        {
            map.roofGrid.SetRoof(cell, null);
            map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
        }
        map.fogGrid.ClearAllFog();
        DebugSettings.unlimitedPower = true;
        Clean = true;
        Find.UIRoot.screenshotMode.Active = true;
        Find.CameraDriver.config.sizeRange = new FloatRange(2f, 60f);
        using var log = new StreamWriter(Path.Combine(FilmDir, "positions.csv"));
        log.WriteLine("scene,frame,tick,sub,thing,x,z,stuck");

        const string one = "PRF_Conveyor_Simple_I", two = "PRF_Conveyor_Simple_II", three = "PRF_Conveyor_Simple_III";
        // Hopper over a slow and a fast belt.
        film2.Add((Row(one, -11, 11, 1), 70, 1));
        film2.Add((Row(three, -11, 11, -1), 39, 1));
        hopper = (ProjectRimFactory.SAL3.Things.Building_SmartHopper)ThingMaker.MakeThing(ThingDef.Named("PRF_SmartHopper"));
        hopper.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(hopper, At(2, 0), map);
        hopper.GetComp<CompPowerTrader>().PowerOn = true;
        hopper.AllowBeltPickup = true;
        hopper.AllowGroundPickup = false;
        hopper.GetStoreSettings().filter.SetAllowAll(null);
        foreach (int step in Shoot("hopper", 0, 600, 140, 140, log)) yield return step;
        hopper.Destroy();
        hopper = null;
        foreach (var belt in map.listerThings.AllThings.OfType<Building_BeltConveyor>().ToArray()) { belt.Carrying()?.Destroy(); belt.Destroy(); }
        film2.Clear();
        // Wall belts between ordinary ones, and a tunnel with its entrance and exit.
        for (int x = -2; x < 3; x++) GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.Steel), At(x, 1), map);
        film2.Add((Row(one, -11, -3, 1).Concat(Row("PRF_Conveyor_Wall_I", -2, 2, 1)).Concat(Row(one, 3, 11, 1)).ToArray(), 80, 1));
        film2.Add((Row(one, -11, -4, -1).Append(Lay("PRF_Conveyor_Connector_To_UG", -3, -1, Rot4.East)).Concat(Row("PRF_Conveyor_UG_I", -2, 2, -1))
            .Append(Lay("PRF_Conveyor_Connector_To_Floor", 3, -1, Rot4.East)).Concat(Row(one, 4, 11, -1)).ToArray(), 80, 1));
        foreach (int step in Shoot("special", 0, 1200, 240, 60, log)) yield return step;

        Building_BeltConveyor[] Row(string def, int from, int to, int z, Rot4? facing = null) =>
            Enumerable.Range(from, to - from + 1).Select(x => Lay(def, x, z, facing ?? Rot4.East)).ToArray();
        void Branch(int z, int end, int every)
        {
            var before = Row(two, -11, -2, z);
            Lay("PRF_Conveyor_Splitter_I", -1, z, Rot4.East);
            var straight = Row(two, 0, end, z);
            Lay(two, -1, z - 1, Rot4.East);
            var side = Row(two, 0, 11, z - 1);
            film2.Add((before, every, 0));
            film2.Add((straight, 0, end == 11 ? 1 : 0));
            film2.Add((side, 0, 1));
        }
        Building_BeltConveyor Lay(string def, int x, int z, Rot4 facing)
        {
            var belt = (Building_BeltConveyor)ThingMaker.MakeThing(ThingDef.Named(def));
            belt.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(belt, At(x, z), map, facing);
            belt.PostMapInit();
            belt.GetComp<CompPowerTrader>().PowerOn = true;
            return belt;
        }
    }

    private ProjectRimFactory.SAL3.Things.Building_SmartHopper hopper;

    private void Supply()
    {
        if (hopper != null)
        {
            hopper.GetComp<CompPowerTrader>().PowerOn = true;
            var stored = hopper.Position.GetFirstItem(map);
            if (stored == null) keptAt = FilmTick;
            else if (FilmTick - keptAt > 40) stored.Destroy();
        }
        string[] goods = ["Steel", "WoodLog", "ComponentIndustrial", "Silver", "ChunkGranite", "Cloth"];
        foreach (var (line, every, release) in film2)
        {
            if (release > 0 && FilmTick % release == 0 && line[^1].Carrying() is { } last) last.Destroy();
            if (every == 0 || FilmTick % every != 0 || line[0].Carrying() != null) continue;
            var item = ThingMaker.MakeThing(ThingDef.Named(goods[produced++ % goods.Length]));
            item.stackCount = item.def.stackLimit;
            line[0].AcceptsThing(item);
        }
    }

    private IEnumerable<int> Shoot(string scene, float z, int warm, int normal, int slow, StreamWriter log)
    {
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted() + new Vector3(0, 0, z - .5f), 4f);
        subTick = 1;
        for (int i = 0; i < warm; i++) { Advance(1); Supply(); if (i % 2 == 0) yield return 0; }
        for (int i = 0; i < 10; i++) yield return 0;
        Directory.CreateDirectory(Path.Combine(FilmDir, scene));
        int frame = 0;
        for (int tick = 0; tick < normal + slow; tick++)
        {
            Advance(1);
            Supply();
            int parts = tick < normal ? 1 : 4;
            for (int k = 1; k <= parts; k++)
            {
                subTick = (float)k / parts;
                TurnBelts(1f / 60 / parts);
                yield return 0;
                Record(scene, frame, log);
                string file = Path.Combine(FilmDir, scene, $"frame{frame++:D6}.png");
                ScreenCapture.CaptureScreenshot(file);
                yield return 0;
                for (int w = 0; w < 600 && !File.Exists(file); w++) yield return 0;
            }
        }
        log.Flush();
        for (int i = 0; i < 30; i++) yield return 0;
    }

    private void Record(string scene, int frame, StreamWriter log)
    {
        foreach (var belt in map.listerThings.AllThings.OfType<Building_BeltConveyor>())
        {
            if (belt.Carrying() is not { } item) continue;
            object entry = AccessTools.Field(typeof(Building_BaseMachine<Thing>), "Transit").GetValue(belt);
            if (entry == null) continue;
            var type = entry.GetType();
            Vector3 at;
            if (AccessTools.Method(type, "TryGetCargo") is { } get)
            {
                object[] args = [null];
                if (!(bool)get.Invoke(entry, args)) continue;
                at = (Vector3)args[0];
            }
            else
            {
                object shown = AccessTools.Field(type, "shown").GetValue(entry);
                var m = (Vector4)AccessTools.Field(shown.GetType(), "Motion").GetValue(shown);
                float elapsed = (FilmTick / 10000 - m.w) * 10000 + FilmTick % 10000 + subTick - 1 - m.x;
                object[] args = [shown, Mathf.Clamp01(m.y + m.z * Mathf.Max(0, elapsed)), null, null];
                if (!(bool)AccessTools.Method(type, "OnBelt").Invoke(entry, args)) continue;
                at = (Vector3)args[2];
            }
            log.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{scene},{frame},{FilmTick},{subTick},{item.thingIDNumber},{at.x - map.Center.x - .5f:F4},{at.z - map.Center.z - .5f:F4},{(belt.IsStuck ? 1 : 0)}"));
        }
    }
}
