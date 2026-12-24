using System.Text.Json;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private IEnumerator<int> tour;
    private readonly ColonyResult visit = new();
    private static bool Clean;
    // Pictures without the interface also leave out names and machine captions.
    private static bool Captions() => !Clean;
    private static bool NoTooltips() => false;

    /// <summary>The belt surface follows real time, which stands still while the scenario steps the game.</summary>
    private static void TurnBelts(float seconds)
    {
        var clock = AccessTools.Field(AccessTools.TypeByName("ProjectRimFactory.AutoMachineTool.TransitDisplay"),"beltClock");
        object state = clock.GetValue(null);
        AccessTools.Method(state.GetType(),"Advance").Invoke(state,[seconds,1f]);
        clock.SetValue(null,state);
    }

    /// <summary>
    /// The game moves pictures of pawns towards their cells by real time and stops while it is paused.
    /// Without this, drones and colonists stay where they were first drawn.
    /// </summary>
    private void PlacePawns()
    {
        foreach (var pawn in map.mapPawns.AllPawnsSpawned) pawn.Drawer.tweener.ResetTweenedPosToRoot();
    }

    // A key press must not start the clock between two frames of a clip.
    private static bool Hold(ref bool __result) { __result = true; return false; }

    private void UpdateTour()
    {
        if (finished) return;
        try
        {
            if (tour.MoveNext()) return;
        }
        catch (Exception e) { visit.Error = e.ToString(); }
        finished = true;
        pending = false;
        RunRequest.Write(Path.Combine(FilmDir,"colony.json"),visit);
        Report(visit.Error ?? "END COLONY");
        Application.Quit();
    }

    private IEnumerable<int> Tour(string id)
    {
        (_,visit.Build) = IdentifyRun(id);
        visit.Harmony = RunRequest.Hash(typeof(Harmony).Assembly.Location);
        var shots = JsonSerializer.Deserialize<ColonyShot[]>(File.ReadAllText(Path.Combine(FilmDir,"shots.json")));
        ColonyShot.Validate(shots);
        var tm = Find.TickManager;
        tm.Pause();
        for (int i = 0; i < 30; i++) yield return 0;
        visit.Width = Screen.width;
        visit.Height = Screen.height;
        RecoveryClock(0);
        currentCase = new MachineCase(0);
        new Harmony("umanamente.rfe.tests.colony").Patch(AccessTools.Method(typeof(ThingOverlays),nameof(ThingOverlays.ThingOverlaysOnGUI)),
            prefix: new(typeof(MachineTests),nameof(Captions)));
        // The real mouse must not leave tooltips on the pictures.
        new Harmony("umanamente.rfe.tests.colony").Patch(AccessTools.Method(typeof(TooltipHandler),"DoTooltipGUI"),
            prefix: new(typeof(MachineTests),nameof(NoTooltips)));
        new Harmony("umanamente.rfe.tests.colony").Patch(AccessTools.PropertyGetter(typeof(TickManager),nameof(TickManager.ForcePaused)),
            prefix: new(typeof(MachineTests),nameof(Hold)));
        var colony = new DemoColony(this);
        Rand.PushState(FilmPlan.Seed);
        try { colony.Build(); }
        finally { Rand.PopState(); }
        // The grid switches consumers on one by one. An unpowered storage unit refuses goods.
        for (int i = 0; i < 400 && !colony.Ready; i++) { Advance(10); yield return 0; }
        colony.Fill();
        // Machines, haulers and drones reach a steady state before the first picture.
        for (int i = 0; i < 400; i++) { Advance(20); colony.Watch(); yield return 0; }
        colony.Ripen();
        for (int i = 0; i < 40; i++) { Advance(10); colony.Watch(); yield return 0; }
        visit.Checks.AddRange(colony.Inspect());
        foreach (var check in visit.Checks) Report((check.Passed ? "" : "Mismatch: ") + check.Detail);
        GameDataSaveLoader.SaveGame("colony");
        visit.Save = RunRequest.Hash(Path.Combine(FilmDir,"Saves","colony.rws"));

        Find.CameraDriver.config.sizeRange = new FloatRange(2f,60f);
        foreach (var shot in shots)
        {
            Find.Selector.ClearSelection();
            Find.LetterStack.LettersListForReading.ToList().ForEach(Find.LetterStack.RemoveLetter);
            Messages.Clear();
            Clean = shot.Select == null;
            Find.UIRoot.screenshotMode.Active = Clean;
            Find.PlaySettings.showZones = !Clean;
            if (shot.Select != null)
            {
                var chosen = map.listerThings.ThingsOfDef(ThingDef.Named(shot.Select)).First();
                Find.Selector.Select(chosen,playSound:false);
                for (int i = 0; i < 5; i++) yield return 0;
                if (shot.Tab != null) InspectPaneUtility.OpenTab(chosen.GetInspectTabs().First(t => t.GetType().Name == shot.Tab).GetType());
            }
            Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted() + new Vector3(shot.X,0,shot.Z),shot.Zoom);
            for (int i = 0; i < 25; i++) yield return 0;
            colony.Act(shot.Action);
            if (shot.Frames > 0) Directory.CreateDirectory(Path.Combine(FilmDir,shot.Id));
            for (int i = 0; i < Math.Max(1,shot.Frames); i++)
            {
                if (i > 0) { Advance(shot.Step); TurnBelts(shot.Step / 60f); colony.Feed(shot.Step); }
                PlacePawns();
                yield return 0;
                string file = Path.Combine(FilmDir,shot.File(i));
                ScreenCapture.CaptureScreenshot(file);
                visit.Frames.Add(new(shot.Id,i,FilmTick,shot.File(i)));
                yield return 0;
                for (int k = 0; k < 600 && !File.Exists(file); k++) yield return 0;
            }
        }
        for (int i = 0; i < 30; i++) yield return 0;
    }

    /// <summary>
    /// One working base for pictures. Everything visible is equipment that a player can build.
    /// Raw materials are placed once at the start. Power comes from a charged battery and solar panels.
    /// </summary>
    private sealed class DemoColony(MachineTests probe)
    {
        private Map Map => probe.map;
        private IntVec3 Cell(int x,int z) => probe.At(x,z);
        private readonly List<Building> consumers = [];
        private readonly List<Building_DroneCultivator> stations = [];
        private Store store;
        private Building_WorkTable stone, tailor;
        private Building_SimpleAssembler cooker, furnace;
        private Building_SmartAssembler assembler;
        private Building_ResearchBench terminal;
        private Building_Storage wagon, traveller;
        private Pawn scientist;
        private readonly List<(Building_BeltConveyor First,Building_BeltConveyor Last)> lanes = [];
        private int flights, fed;
        private ResearchProjectDef topic;
        private float progress;
        private Zone_Growing field;

        internal void Build()
        {
            Ground();
            Power();
            Storage();
            StoneLine();
            Workshops();
            Farm();
            Laboratory();
            Yard();
            Room(12,7,24,14,(18,7));
            Room(14,-1,24,7,(14,3));
            People();
            Map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
        }

        private void Ground()
        {
            DebugSettings.unlimitedPower = false;
            probe.map = Find.CurrentMap;
            Map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
            Map.Biome.constantOutdoorTemperature = 21;
            foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
            foreach (var cell in Rect(-30,-27,30,19))
            {
                Map.roofGrid.SetRoof(cell,null);
                foreach (var thing in cell.GetThingList(Map).ToArray())
                    if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                        thing.DeSpawn();
                if (Map.terrainGrid.CanRemoveTopLayerAt(cell)) Map.terrainGrid.RemoveTopLayer(cell,false);
                Map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
            }
            Map.fogGrid.ClearAllFog();
            Floor("Concrete",-25,-7,25,15);
            Floor("PavedTile",-23,1,3,13);
            Floor("SterileTile",13,8,23,13);
            Floor("PavedTile",15,0,23,6);
            Floor("PRF_StripedTileLeft",-25,-1,13,-1);
        }

        private CellRect Rect(int x1,int z1,int x2,int z2) => CellRect.FromLimits(Cell(x1,z1),Cell(x2,z2));
        private void Floor(string name,int x1,int z1,int x2,int z2)
        {
            var terrain = DefDatabase<TerrainDef>.GetNamed(name);
            foreach (var cell in Rect(x1,z1,x2,z2)) Map.terrainGrid.SetTerrain(cell,terrain);
        }

        private T Put<T>(string name,int x,int z,Rot4? facing = null,ThingDef stuff = null) where T : Building
        {
            var def = ThingDef.Named(name);
            var building = (T)ThingMaker.MakeThing(def,def.MadeFromStuff ? stuff ?? ThingDefOf.Steel : null);
            building.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(building,Cell(x,z),Map,facing ?? Rot4.North);
            building.PostMapInit();
            if (building.GetComp<CompPowerTrader>() is { } power && power.Props.PowerConsumption > 0) consumers.Add(building);
            building.GetComp<CompRefuelable>()?.Refuel(500f);
            return building;
        }

        private Thing Item(string name,int count,int x,int z)
        {
            var item = ThingMaker.MakeThing(ThingDef.Named(name));
            item.stackCount = Math.Min(count,item.def.stackLimit);
            GenSpawn.Spawn(item,Cell(x,z),Map);
            item.SetForbidden(false,false);
            return item;
        }

        private void Stock(string name,int count)
        {
            while (count > 0)
            {
                var item = ThingMaker.MakeThing(ThingDef.Named(name));
                item.stackCount = Math.Min(count,item.def.stackLimit);
                count -= item.stackCount;
                store.HandleNewItem(item);
            }
        }

        private Zone_Stockpile Stockpile(StoragePriority priority,int x1,int z1,int x2,int z2,params string[] allowed)
        {
            var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,Map.zoneManager);
            Map.zoneManager.RegisterZone(zone);
            foreach (var cell in Rect(x1,z1,x2,z2)) zone.AddCell(cell);
            zone.settings.filter.SetDisallowAll();
            foreach (string name in allowed) zone.settings.filter.SetAllow(ThingDef.Named(name),true);
            zone.settings.Priority = priority;
            return zone;
        }

        private void Belt(string tier,int x,int z,Rot4 heading,int count)
        {
            for (int i = 0; i < count; i++)
                Put<Building_BeltConveyor>(tier,x + heading.FacingCell.x * i,z + heading.FacingCell.z * i,heading);
        }

        private Arm Pull(int x,int z,Rot4 heading,params string[] allowed)
        {
            var arm = Put<Arm>("PRF_SimplePuller_I",x,z,heading);
            arm.settings.filter.SetDisallowAll();
            foreach (string name in allowed) arm.settings.filter.SetAllow(ThingDef.Named(name),true);
            arm.TakeSingleItems = false;
            AccessTools.Property(typeof(Arm),"ExtractionEnabled").SetValue(arm,true);
            return arm;
        }

        private Port Connect(IntVec3 cell)
        {
            var port = Put<Port>("PRF_IOPort_II",cell.x - Map.Center.x,cell.z - Map.Center.z);
            port.BoundStorageUnit = store;
            return port;
        }

        private static void Bill(IBillGiver table,string recipe) =>
            table.BillStack.AddBill(Repeat(DefDatabase<RecipeDef>.GetNamed(recipe).MakeNewBill()));
        private static Bill Repeat(Bill bill)
        {
            ((Bill_Production)bill).repeatMode = BillRepeatModeDefOf.Forever;
            return bill;
        }

        private void Power()
        {
            foreach (var cell in Rect(-25,-7,25,15)) Conduit(cell);
            foreach (var cell in Rect(-24,-8,24,-8)) Conduit(cell);
            for (int i = 0; i < 2; i++)
            {
                var battery = Put<Building>("PRF_256k_Battery",-22 + i * 5,-5);
                battery.GetComp<CompPowerBattery>().SetStoredEnergyPct(.9f);
            }
            for (int i = 0; i < 4; i++) Put<Building>("ChemfuelPoweredGenerator",-24 + i * 3,17);
            for (int z = 16; z < 19; z++) Conduit(Cell(-25,z));
            foreach (var cell in Rect(-25,16,-13,16)) Conduit(cell);
            void Conduit(IntVec3 cell)
            {
                var wire = ThingMaker.MakeThing(ThingDef.Named("HiddenConduit"));
                wire.SetFactionDirect(Faction.OfPlayer);
                GenSpawn.Spawn(wire,cell,Map);
            }
        }

        private void Storage()
        {
            store = Put<Store>("PRF_DigitalStorageUnit_I",7,6);
            store.GetStoreSettings().filter.SetAllowAll(null);
            store.GetStoreSettings().Priority = StoragePriority.Preferred;
        }

        internal bool Ready => store.Powered;
        internal void Fill()
        {
            if (!Ready)
            {
                var net = store.GetComp<CompPowerTrader>().PowerNet;
                throw new InvalidOperationException("The storage unit has no power. " + (net == null ? "No net." :
                    $"{net.transmitters.Count} transmitters, {net.batteryComps.Count} batteries with {net.CurrentStoredEnergy()} Wd, " +
                    $"{net.powerComps.Count(c => c.PowerOn)} of {net.powerComps.Count} consumers on."));
            }
            foreach (var (name,count) in new[] { ("Steel",9000),("WoodLog",4500),("Cloth",6000),("RawRice",4500),
                ("ComponentIndustrial",600),("Plasteel",1500),("Gold",1500),("Silver",5000),("Uranium",900) })
                Stock(name,count);
        }

        private static void Route(Building_BeltSplitter table,Rot4 side,DirectionPriority priority,params string[] allowed)
        {
            table.AddOutgoingLink(side);
            var link = table.OutputLinks[side];
            link.Active = true;
            link.Priority = priority;
            var filter = new ThingFilter();
            foreach (string name in allowed) filter.SetAllow(ThingDef.Named(name),true);
            link.CopyAllowancesFrom(filter);
        }

        private void Output(ThingWithComps machine,int x,int z)
        {
            var output = machine.GetComp<CompOutputAdjustable>();
            for (int i = 0; i < 40 && output.CurrentCell != Cell(x,z); i++)
                AccessTools.Property(typeof(CompOutputAdjustable),"Index").SetValue(output,i);
            if (output.CurrentCell != Cell(x,z)) throw new InvalidOperationException($"{machine} cannot use output {x},{z}");
        }

        /// <summary>Chunks become blocks, blocks travel with mixed goods to the turntable and then to three stores.</summary>
        private void StoneLine()
        {
            stone = Put<Building_WorkTable>("TableStonecutter",-16,11);
            var seat = stone.InteractionCell - Map.Center;
            var mason = Put<Building_AutoMachineTool>("PRF_AutoCrafter",seat.x,seat.z);
            Output(mason,seat.x,seat.z - 1);
            Bill(stone,"Make_StoneBlocksAny");
            string[] rocks = ["ChunkGranite","ChunkMarble","ChunkSlate"];
            Stockpile(StoragePriority.Important,seat.x - 3,seat.z - 1,seat.x - 1,seat.z,rocks);
            for (int i = 0; i < 6; i++) Item(rocks[i % 3],1,seat.x - 3 + i % 3,seat.z - 1 + i / 3);
            for (int i = 0; i < 30; i++) Item(rocks[i % 3],1,-11 + i % 6,14 + i / 6);

            Belt("PRF_Conveyor_Simple_I",seat.x,seat.z - 1,Rot4.South,seat.z - 1 - 6);
            Stockpile(StoragePriority.Critical,-23,5,-21,7,"WoodLog","Steel");
            for (int i = 0; i < 9; i++) Item(i % 2 == 0 ? "WoodLog" : "Steel",75,-23 + i % 3,5 + i / 3);
            Pull(-20,6,Rot4.East,"WoodLog","Steel");
            Belt("PRF_Conveyor_Simple_II",-19,6,Rot4.East,13);
            var turntable = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",-6,6);
            Belt("PRF_Conveyor_Simple_III",-5,6,Rot4.East,11);
            Belt("PRF_Conveyor_Simple_I",-6,7,Rot4.North,3);
            Belt("PRF_Conveyor_Simple_I",-6,5,Rot4.South,2);
            var crate = Put<Building>("PRF_WoodCrate_II",-6,10);
            var blocks = Put<Building>("PRF_SteelCrate_II",-6,2);
            Limit(crate,"WoodLog");
            Limit(blocks,"BlocksGranite","BlocksMarble","BlocksSlate");
            Route(turntable,Rot4.North,DirectionPriority.VeryHigh,"WoodLog");
            Route(turntable,Rot4.South,DirectionPriority.VeryHigh,"BlocksGranite","BlocksMarble","BlocksSlate");
            Route(turntable,Rot4.East,DirectionPriority.Low,"Steel","WoodLog","BlocksGranite","BlocksMarble","BlocksSlate");

            static void Limit(Building storage,params string[] allowed)
            {
                var settings = ((IStoreSettingsParent)storage).GetStoreSettings();
                settings.filter.SetDisallowAll();
                foreach (string name in allowed) settings.filter.SetAllow(ThingDef.Named(name),true);
                settings.Priority = StoragePriority.Critical;
            }
        }

        private void Workshops()
        {
            cooker = Put<Building_SimpleAssembler>("PRF_SelfCookerI",12,-3);
            var output = cooker.OutputCell();
            foreach (var cell in cooker.IngredientStackCells.Where(c => c != output && !cooker.OccupiedRect().Contains(c) &&
                c.GetEdifice(Map)?.def.category != ThingCategory.Building).OrderByDescending(c => c.z).ThenBy(c => c.x).Take(1).ToArray())
                Connect(cell);
            Bill(cooker,"CookMealSimple");
            Stockpile(StoragePriority.Critical,output.x - Map.Center.x,output.z - Map.Center.z - 1,output.x - Map.Center.x,output.z - Map.Center.z,"MealSimple");

            tailor = Put<Building_WorkTable>("ElectricTailoringBench",19,3);
            var seat = tailor.InteractionCell - Map.Center;
            Put<Building_AutoMachineTool>("PRF_AutoCrafter",seat.x,seat.z);
            Connect(tailor.InteractionCell + IntVec3.West);
            Bill(tailor,"Make_Apparel_Tuque");
        }

        private void Farm()
        {
            field = new Zone_Growing(Map.zoneManager);
            Map.zoneManager.RegisterZone(field);
            var corn = ThingDef.Named("Plant_Corn");
            var rice = new Zone_Growing(Map.zoneManager);
            Map.zoneManager.RegisterZone(rice);
            rice.SetPlantDefToGrow(ThingDef.Named("Plant_Rice"));
            field.SetPlantDefToGrow(corn);
            foreach (var cell in Rect(-22,-22,-4,-11)) Sow(field,cell);
            foreach (var cell in Rect(1,-22,19,-11)) Sow(rice,cell);
            void Sow(Zone_Growing zone,IntVec3 cell)
            {
                zone.AddCell(cell);
                var plant = (Plant)ThingMaker.MakeThing(zone.GetPlantDefToGrow());
                // Rows ripen one after another, so harvesting and sowing are visible together.
                plant.Growth = Mathf.Clamp(.45f + (cell.x - zone.Cells[0].x) / 28f + Rand.Range(-.08f,.08f),.45f,1f);
                GenSpawn.Spawn(plant,cell,Map);
            }
            foreach (var (x,name) in new[] { (-13,"PRF_DroneCultivator_III"),(-8,"PRF_DroneCultivator_II"),(10,"PRF_DroneCultivator_III") })
            {
                var station = Put<Building_DroneCultivator>(name,x,-8);
                if (Map.areaManager.TryMakeNewAllowed(out var area))
                {
                    foreach (var cell in x < 0 ? Rect(-24,-24,-2,0) : Rect(-1,-24,22,0)) area[cell] = true;
                    station.DroneAllowedArea = area;
                }
                stations.Add(station);
            }
            Stockpile(StoragePriority.Normal,-3,-10,0,-8,"RawCorn","RawRice");
        }

        private void Laboratory()
        {
            terminal = Put<Building_ResearchBench>("PRF_ResearchTerminal",18,10);
            topic = DefDatabase<ResearchProjectDef>.AllDefs.First(p => !p.IsFinished && p.CanStartNow &&
                p.requiredResearchBuilding == null && p.baseCost >= 300);
            Find.ResearchManager.SetCurrentProject(topic);
            progress = Find.ResearchManager.GetProgress(topic);
        }

        /// <summary>The drill feeds the furnace. A tunnel supplies an assembler with steel from storage.</summary>
        private void Yard()
        {
            var drill = Put<Building>("PRF_DeepQuarry_mkII",-11,-4);
            var hole = drill.OccupiedRect();
            int out1 = hole.maxX + 1 - Map.Center.x, row = hole.minZ - Map.Center.z;
            Output(drill,out1,row);
            Belt("PRF_Conveyor_Simple_I",out1,row,Rot4.East,2);
            var sorter = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",out1 + 2,row);
            Belt("PRF_Conveyor_Simple_I",out1 + 3,row,Rot4.East,1);
            furnace = Put<Building_SimpleAssembler>("PRF_FurnaceII",out1 + 6,row);
            Belt("PRF_Conveyor_Simple_I",out1 + 2,row - 1,Rot4.South,1);
            Route(sorter,Rot4.East,DirectionPriority.VeryHigh,"ChunkSlagSteel");
            Route(sorter,Rot4.South,DirectionPriority.Low,DefDatabase<ThingDef>.AllDefs.Where(d => d.category == ThingCategory.Item &&
                d.defName != "ChunkSlagSteel" && (d.IsStuff || d.defName.StartsWith("Chunk"))).Select(d => d.defName).ToArray());
            Stockpile(StoragePriority.Critical,out1 + 4,row - 1,out1 + 4,row + 1,"ChunkSlagSteel");
            for (int i = -1; i < 2; i++) Item("ChunkSlagSteel",1,out1 + 4,row + i);
            for (int i = 0; i < 9; i++) Item("ChunkSlagSteel",1,-19 + i,-2);
            Output(furnace,out1 + 8,row);
            Stockpile(StoragePriority.Critical,out1 + 8,row,out1 + 9,row,"Steel");
            Bill(furnace,"ExtractMetalFromSlag");

            Connect(Cell(7,3));
            Pull(7,2,Rot4.South,"Steel","ComponentIndustrial");
            Belt("PRF_Conveyor_Simple_II",7,1,Rot4.South,1);
            Put<Building_BeltConveyor>("PRF_Conveyor_Connector_To_UG",7,0,Rot4.South);
            Put<Building_BeltConveyor>("PRF_Conveyor_UG_I",7,-1,Rot4.South);
            Put<Building_BeltConveyor>("PRF_Conveyor_Connector_To_Floor",7,-2,Rot4.South);
            Belt("PRF_Conveyor_Simple_II",7,-3,Rot4.South,1);
            var database = (Building_RecipeHolder)ThingMaker.MakeThing(ThingDef.Named("PRF_RecipeDatabase"));
            database.Recipes.Add(DefDatabase<RecipeDef>.GetNamed("Make_ComponentIndustrial"));
            database.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(database,Cell(9,-6),Map);
            consumers.Add(database);
            assembler = Put<Building_SmartAssembler>("PRF_TypeOneAssembler_I",7,-6);
            Output(assembler,5,-6);
            Stockpile(StoragePriority.Critical,4,-6,5,-6,"ComponentIndustrial");
            Bill(assembler,"Make_ComponentIndustrial");

            // A supply wagon beside planned walls.
            wagon = Put<Building_Storage>("RFE_WagonPlatform",2,-4);
            wagon.settings.Priority = StoragePriority.Critical;
            for (int x = -2; x < 4; x++)
                GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall,Cell(x,-6),Map,Rot4.North,Faction.OfPlayer,ThingDefOf.Steel);
            // Haulers bring steel straight to the walls, so the wagon also keeps a stack of its own.
            ((List<StockPin>)AccessTools.Field(typeof(Wagon),"Pins").GetValue(wagon)).Add(new StockPin { Material = ThingDefOf.Steel,Minimum = 10,Maximum = 75 });
            for (int x = -2; x < 1; x++) Item("Steel",75,x,-5);

            // This one is loaded and leaves during its clip.
            traveller = Put<Building_Storage>("RFE_WagonPlatform",14,-5);
            traveller.settings.Priority = StoragePriority.Critical;
            ((List<StockPin>)AccessTools.Field(typeof(Wagon),"Pins").GetValue(traveller)).Add(new StockPin { Material = ThingDefOf.WoodLog,Minimum = 150,Maximum = 300 });
            for (int x = 12; x < 16; x++) Item("WoodLog",75,x,-7);
        }

        /// <summary>Supplies one area just before its clip. The machines then do the work themselves.</summary>
        internal void Act(string action)
        {
            switch (action)
            {
                case "drive":
                    AccessTools.Method(typeof(WagonFleet),"Order").Invoke(Map.GetComponent<WagonFleet>(),[traveller,Cell(22,-5)]);
                    break;
                case "harvest":
                    Ripen();
                    break;
                case "sort":
                    foreach (string name in new[] { "PRF_WoodCrate_II","PRF_SteelCrate_II" })
                        foreach (var crate in Map.listerThings.ThingsOfDef(ThingDef.Named(name)))
                            foreach (var item in ((Building_Storage)crate).GetSlotGroup().HeldThings.ToArray()) item.Destroy();
                    string[] goods = ["Steel","BlocksGranite","WoodLog"];
                    for (int z = 7; z < 10; z++) Clear(-6,z);
                    for (int i = 0; i < 5; i++) Load(-18 + i * 2,6,goods[i % 3]);
                    break;
                case "store":
                    foreach (int z in new[] { 1,0,-1,-2,-3 }) Clear(7,z);
                    for (int i = 0; i < 4; i++) Load(-4 + i * 2,6,i % 2 == 0 ? "Steel" : "WoodLog");
                    break;
                case "speeds":
                    DebugSettings.unlimitedPower = true;
                    foreach (var (tier,z) in new[] { ("I",4),("II",2),("III",0) })
                    {
                        Belt("PRF_Conveyor_Simple_" + tier,-22,z,Rot4.East,15);
                        lanes.Add((At(-22,z),At(-8,z)));
                    }
                    // The game switches consumers on a few at a time. The clip starts with all belts running.
                    Map.powerNetManager.UpdatePowerNetsAndConnections_First();
                    for (int x = -22; x < -7; x++)
                        foreach (int z in new[] { 4,2,0 }) At(x,z).GetComp<CompPowerTrader>().PowerOn = true;
                    break;
            }

            Building_BeltConveyor At(int x,int z) => Cell(x,z).GetThingList(Map).OfType<Building_BeltConveyor>().First();
            void Clear(int x,int z) => At(x,z).Carrying()?.Destroy();
            void Load(int x,int z,string name)
            {
                Clear(x,z);
                var item = ThingMaker.MakeThing(ThingDef.Named(name));
                item.stackCount = 50;
                At(x,z).AcceptsThing(item);
            }
        }

        /// <summary>Feeds the three comparison belts at one interval, so the clip repeats exactly.</summary>
        internal void Feed(int ticks)
        {
            if (lanes.Count == 0) return;
            foreach (var (first,last) in lanes)
            {
                last.Carrying()?.Destroy();
                if (fed % 60 != 0 || first.Carrying() != null) continue;
                var item = ThingMaker.MakeThing(ThingDefOf.Steel);
                item.stackCount = 50;
                first.AcceptsThing(item);
            }
            fed += ticks;
        }

        private void Room(int x1,int z1,int x2,int z2,params (int x,int z)[] doors)
        {
            foreach (var cell in Rect(x1,z1,x2,z2).EdgeCells)
            {
                int x = cell.x - Map.Center.x, z = cell.z - Map.Center.z;
                if (cell.GetEdifice(Map) == null) Put<Building>(doors.Contains((x,z)) ? "Door" : "Wall",x,z);
            }
        }

        private void People()
        {
            string[] names = ["Ada","Boris","Chen","Dina"];
            WorkTypeDef[] work = [WorkTypeDefOf.Research,WorkTypeDefOf.Hauling,WorkTypeDefOf.Hauling,WorkTypeDefOf.Hauling];
            for (int i = 0; i < names.Length; i++)
            {
                Pawn p;
                int attempt = 0;
                do p = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
                while (attempt++ < 60 && (p.Downed || p.WorkTypeIsDisabled(work[i]) || p.ageTracker.AgeBiologicalYears is < 20 or > 55));
                p.Name = new NameTriple(names[i],names[i],"Evolved");
                GenSpawn.Spawn(p,i == 0 ? terminal.InteractionCell : Cell(-2 + i * 2,1),Map);
                p.inventory.innerContainer.ClearAndDestroyContents();
                foreach (var need in p.needs.AllNeeds) need.CurLevelPercentage = 1f;
                for (int hour = 0; hour < 24; hour++) p.timetable.SetAssignment(hour,TimeAssignmentDefOf.Work);
                p.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
                p.workSettings.DisableAll();
                p.workSettings.SetPriority(work[i],1);
                if (i == 0) scientist = p;
            }
        }

        internal IEnumerable<Observation> Inspect()
        {
            var idle = consumers.Where(b => b.Spawned && b.GetComp<CompPowerTrader>() is not { PowerOn: true }).Select(b => b.def.defName).Distinct();
            yield return new(!idle.Any(),$"{consumers.Count} consumers on the grid, without power: {string.Join(", ",idle)}");
            int blocks = Count("BlocksGranite") + Count("BlocksMarble") + Count("BlocksSlate") - 75;
            yield return new(blocks > 0,$"Stone blocks cut {blocks}");
            var crates = Map.listerThings.ThingsOfDef(ThingDef.Named("PRF_SteelCrate_II")).Single().OccupiedRect();
            yield return new(crates.Any(c => c.GetFirstItem(Map)?.def.defName.StartsWith("Blocks") == true),"Turntable delivered blocks to their crate");
            yield return new(Count("MealSimple") > 0,$"Meals cooked {Count("MealSimple")}");
            yield return new(Count("Apparel_Tuque") > 0,$"Tuques made {Count("Apparel_Tuque")}");
            yield return new(Find.ResearchManager.GetProgress(topic) > progress && scientist.CurJobDef == JobDefOf.Research,$"Research {topic.defName}");
            int parts = assembler.OutputCell().GetSlotGroup(Map).HeldThings.Sum(t => t.stackCount);
            yield return new(parts > 0,$"Components assembled {parts}");
            int metal = furnace.OutputCell().GetSlotGroup(Map).HeldThings.Sum(t => t.stackCount);
            yield return new(metal > 0,$"Steel from slag {metal}");
            int cargo = wagon.OccupiedRect().SelectMany(c => c.GetThingList(Map)).Where(t => t.def == ThingDefOf.Steel).Distinct().Sum(t => t.stackCount);
            yield return new(cargo > 0,$"Steel on the wagon {cargo}");
            yield return new(flights > 0,$"Most drones outside at once {flights}");
            yield return new(Count("RawCorn") > 0,$"Corn harvested {Count("RawCorn")}");
        }

        internal void Watch() => flights = Math.Max(flights,Map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().Count());
        /// <summary>Ripens part of both fields, so the drones have work during the pictures.</summary>
        internal void Ripen()
        {
            foreach (var plant in Map.zoneManager.AllZones.OfType<Zone_Growing>().SelectMany(z => z.Cells).Select(c => c.GetPlant(Map)))
                if (plant != null && Rand.ChanceSeeded(.45f,plant.thingIDNumber)) plant.Growth = 1f;
        }
        private int Count(string name) => Map.listerThings.ThingsOfDef(ThingDef.Named(name)).Sum(t => t.stackCount);
    }
}
