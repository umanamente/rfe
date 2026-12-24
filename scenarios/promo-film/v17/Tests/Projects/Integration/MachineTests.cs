using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests : GameComponent
{
    private bool pending;
    private bool loaded;
    private Map map;

    private readonly bool seededLoad;

    public MachineTests(Game game)
    {
        // Ready machines schedule a random initial poll during SpawnSetup, before LoadedGame.
        // The loader also constructs a provisional game before rebuilding its component list.
        seededLoad = Current.Game == game && Scribe.mode == LoadSaveMode.LoadingVars &&
            GenCommandLine.CommandLineArgPassed("rfe-pair") && GenCommandLine.CommandLineArgPassed("rfe-resume");
        if (seededLoad) Rand.PushState(PairPlan.Seed);
    }

    public override void StartedNewGame()
    {
        pending = GenCommandLine.CommandLineArgPassed("rfe-machine-tests")
            && GenCommandLine.CommandLineArgPassed("quicktest")
            && GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path)
            && !string.IsNullOrWhiteSpace(path);
    }

    public override void LoadedGame()
    {
        if (seededLoad) Rand.PopState();
        if (!GenCommandLine.CommandLineArgPassed("rfe-machine-tests") ||
            !GenCommandLine.CommandLineArgPassed("rfe-resume") ||
            !GenCommandLine.TryGetCommandLineArg("rfe-run", out _) ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) ||
            string.IsNullOrWhiteSpace(path)) return;

        Find.TickManager.Pause();
        pending = loaded = true;
    }

    public override void GameComponentUpdate()
    {
        if (film != null) { UpdateFilm(); return; }
        if (tour != null) { UpdateTour(); return; }
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        if (GenCommandLine.CommandLineArgPassed("rfe-film") && GenCommandLine.TryGetCommandLineArg("rfe-run",out var id))
        {
            film = Capture(id).GetEnumerator();
            UpdateFilm();
            return;
        }
        if (GenCommandLine.CommandLineArgPassed("rfe-colony") && GenCommandLine.TryGetCommandLineArg("rfe-run",out var visitId))
        {
            tour = (GenCommandLine.CommandLineArgPassed("rfe-belts") ? Measure(visitId) :
                GenCommandLine.CommandLineArgPassed("rfe-promo") ? Promo(visitId) : Tour(visitId)).GetEnumerator();
            return;
        }
        try
        {
            if (GenCommandLine.TryGetCommandLineArg("rfe-run", out var runId))
            {
                RunRegressions(runId);
                return;
            }
            PrepareMap();
            if (GenCommandLine.CommandLineArgPassed("rfe-time-belts"))
            {
                TimeBelts();
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-loading-progress"))
            {
                LoadingProgress.Run(Report);
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-menu-grouping"))
            {
                MenuGrouping.Run(GenCommandLine.CommandLineArgPassed("rfe-expect-separate"), Report);
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-construction-regression"))
            {
                ConstructionRegression();
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-packed-machines"))
            {
                PackedMachines.Run(map, Report);
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-assembler-styles"))
            {
                AssemblerStyles.Run(map, Report);
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-corpse-equipment"))
            {
                CorpseEquipment.Run(map, Report);
            }
            else
            {
                DroneZones();
                Stonecutting();
                RecipeImport(assemblerFirst: true);
                RecipeImport(assemblerFirst: false);
                QuarryFuel();
                RecipeProducts();
                FeedDisplay();
            }
            Report("PASS");
        }
        catch (Exception e)
        {
            Report("FAIL " + e);
        }
        finally
        {
            UnityEngine.Application.Quit();
        }
    }

    private void PrepareMap(bool keepPawns = false, bool unlimitedPower = true, int radius = 24, TerrainDef terrain = null)
    {
        map = Find.CurrentMap;
        Find.TickManager.Pause();
        DebugSettings.unlimitedPower = unlimitedPower;
        if (!keepPawns)
            foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
        foreach (var cell in CellRect.CenteredOn(map.Center, radius))
        {
            map.roofGrid.SetRoof(cell, null);
            map.fogGrid.Unfog(cell);
            foreach (var thing in cell.GetThingList(map).ToArray())
                if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                    thing.DeSpawn();
            if (terrain != null && cell.GetTerrain(map).layerable) map.terrainGrid.RemoveTopLayer(cell, false);
            map.terrainGrid.SetTerrain(cell, terrain ?? TerrainDefOf.Concrete);
        }
    }

    private static void Report(string line) =>
        File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), line + Environment.NewLine);

    private void Check(bool condition, string detail)
    {
        Record(condition, detail);
        if (!condition) throw new InvalidOperationException(detail);
    }

    private void Record(bool condition, string detail)
    {
        currentCase?.Checks.Add(new Observation(condition, detail));
        Report(condition ? detail : "Mismatch: " + detail);
    }

    private IntVec3 At(int x, int z) => map.Center + new IntVec3(x, 0, z);

    private Thing Place(string name, IntVec3 cell)
    {
        var def = DefDatabase<ThingDef>.GetNamed(name);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        if (thing is Building)
        {
            thing.SetFactionDirect(Faction.OfPlayer);
            if (thing.TryGetComp<CompPowerTrader>() != null) Place("PowerConduit", cell);
        }
        GenSpawn.Spawn(thing, cell, map, Rot4.North);
        if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return thing;
    }

    private static void Advance(int ticks)
    {
        for (int i = 0; i < ticks; i++) Find.TickManager.DoSingleTick();
    }
}
