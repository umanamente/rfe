using HarmonyLib;
using ProjectRimFactory.AnimalStation;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>
    /// A ranch and a factory along one main belt. Animals are on the left, the building site is on the right.
    /// Carcasses, wool, milk and rice share the belt and leave it at turntables.
    /// </summary>
    private sealed partial class PromoFactory(MachineTests stage) : SceneBuilder(stage)
    {
        private Building_Slaughterhouse house, bunker;
        private Building_WorkTable tailor;
        private Building_ProgrammableAssembler grinder, cooker, furnace, mason;
        private readonly List<Building_ProgrammableAssembler> assemblers = [];
        private Building_ResearchBench terminal;
        private Building_IOPusher pusher;
        private Building_Storage outlet;
        private Zone_Growing rice, corn;

        /// <summary>Weapons and clothes in several materials and qualities.</summary>
        private void Gear()
        {
            foreach (var (name,material,quality) in new[] { ("MeleeWeapon_LongSword","Plasteel",QualityCategory.Excellent),("MeleeWeapon_LongSword","Steel",QualityCategory.Good),
                ("Gun_AssaultRifle",null,QualityCategory.Good),("Gun_AssaultRifle",null,QualityCategory.Masterwork),("Gun_BoltActionRifle",null,QualityCategory.Normal),
                ("Apparel_Parka","Cloth",QualityCategory.Good),("Apparel_Parka","WoolSheep",QualityCategory.Excellent),("Apparel_Parka","Leather_Plain",QualityCategory.Normal),
                ("Apparel_Duster","Cloth",QualityCategory.Normal),("Apparel_FlakVest",null,QualityCategory.Good) })
            {
                var item = ThingMaker.MakeThing(ThingDef.Named(name),material == null ? null : ThingDef.Named(material));
                item.TryGetComp<CompQuality>()?.SetQuality(quality,ArtGenerationContext.Colony);
                store.HandleNewItem(item);
            }
        }

        internal bool Ready => store.Powered;

        internal void Build()
        {
            Ground();
            Power();
            Pasture();
            Hall();
            MainBelt();
            Mine();
            Fields();
            Assembly();
            Laboratory();
            Crew();
            Map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
        }

        private void Ground()
        {
            Map = Find.CurrentMap;
            DebugSettings.unlimitedPower = true;
            Map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
            Map.Biome.constantOutdoorTemperature = 21;
            foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
            foreach (var cell in Map.AllCells)
            {
                Map.roofGrid.SetRoof(cell,null);
                foreach (var thing in cell.GetThingList(Map).ToArray())
                    if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                        thing.DeSpawn();
                if (Map.terrainGrid.CanRemoveTopLayerAt(cell)) Map.terrainGrid.RemoveTopLayer(cell,false);
                Map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
            }
            Map.fogGrid.ClearAllFog();
            Floor("Concrete",-25,-8,45,8);
            Floor("Concrete",4,7,22,18);
            Floor("Concrete",24,-16,33,-9);
            Floor("PavedTile",-19,2,1,8);
            Floor("SterileTile",-1,-8,7,-2);
            Floor("PavedTile",11,-5,21,5);
            Floor("PavedTile",25,4,39,12);
            Floor("SterileTile",25,-15,32,-7);
            Floor("PRF_StripedTileLeft",-19,-1,9,-1);
            Floor("PRF_StripedTileLeft",23,-1,45,-1);

            foreach (var cell in Map.AllCells)
            {
                if (cell.GetTerrain(Map) != TerrainDefOf.Soil || Rect(-19,-20,-12,-10).Contains(cell) || Rect(-9,-20,8,-10).Contains(cell)) continue;
                bool wild = !Rect(-47,-23,47,20).Contains(cell);
                if (wild && Rand.Chance(.05f)) Grow("Plant_TreeOak",cell,Rand.Range(.6f,1f));
                else if (Rand.Chance(.95f)) Grow(Rand.Chance(.03f) ? "Plant_Dandelion" : Rand.Chance(.15f) ? "Plant_TallGrass" : "Plant_Grass",cell,Rand.Range(.7f,1f));
            }
            foreach (var (x,z) in new[] { (-46,12),(-47,-8),(-28,15),(-37,16),(-24,14),(-33,-17),(-25,-15),(-44,-12) })
                if (Cell(x,z).GetPlant(Map) is { } plant) { plant.Destroy(); Grow("Plant_TreeOak",Cell(x,z),.95f); }
        }

        private Plant Grow(string name,IntVec3 cell,float growth)
        {
            var plant = (Plant)ThingMaker.MakeThing(ThingDef.Named(name));
            plant.Growth = growth;
            plant.sown = false;
            GenSpawn.Spawn(plant,cell,Map);
            return plant;
        }

        private void Power()
        {
            foreach (var cell in Rect(-46,-21,46,18))
            {
                var wire = ThingMaker.MakeThing(ThingDef.Named("HiddenConduit"));
                wire.SetFactionDirect(Faction.OfPlayer);
                GenSpawn.Spawn(wire,cell,Map);
            }
        }

        /// <summary>Places a belt through corner points. Cells between the two depths run under the floor.</summary>
        private void Line(string tier,(int X,int Z)[] points,(int From,int To)? tunnel = null,params (int X,int Z)[] walls)
        {
            var path = new List<(int X,int Z,Rot4 Way)>();
            for (int i = 1; i < points.Length; i++)
            {
                var (x,z) = points[i - 1];
                var (tx,tz) = points[i];
                var way = Rot4.FromIntVec3(new IntVec3(Math.Sign(tx - x),0,Math.Sign(tz - z)));
                for (; (x,z) != (tx,tz); x += way.FacingCell.x, z += way.FacingCell.z) path.Add((x,z,way));
                if (i == points.Length - 1) path.Add((x,z,way));
            }
            for (int i = 0; i < path.Count; i++)
            {
                var (x,z,way) = path[i];
                string name = tunnel is { } depth && i >= depth.From && i <= depth.To
                    ? i == depth.From ? "PRF_Conveyor_Connector_To_UG" : i == depth.To ? "PRF_Conveyor_Connector_To_Floor" : "PRF_Conveyor_UG_I"
                    : walls.Contains((x,z)) ? "PRF_Conveyor_Wall_I" : "PRF_Conveyor_Simple_" + tier;
                Put<Building_BeltConveyor>(name,x,z,way);
            }
        }

        private void Pasture()
        {
            foreach (var cell in Rect(-46,-14,-26,14).EdgeCells)
            {
                int x = cell.x - Map.Center.x, z = cell.z - Map.Center.z;
                cell.GetPlant(Map)?.Destroy();
                // The products leave the pen under the fence.
                Put<Building>((x,z) == (-26,0) ? "FenceGate" : "Fence",x,z,x is -46 or -26 ? Rot4.East : Rot4.North,ThingDefOf.WoodLog);
            }
            Put<Building>("PenMarker",-44,11);
            house = Put<Building_Slaughterhouse>("PRF_Slaughterhouse",-24,5,Rot4.West);
            bunker = Put<Building_Slaughterhouse>("PRF_Slaughterhouse_II",-24,-6,Rot4.West);
            Output(house,-22,5);
            Output(bunker,-22,-6);
            foreach (var machine in new[] { house,bunker })
            {
                var reach = machine.GetComp<CompPowerWorkSetting>();
                reach.SupplyPowerForRange = reach.MaxPowerForRange;
            }
            Harvester("PRF_Shearer",-33,10,-33,9);
            Harvester("PRF_Milker",-29,10,-29,9);
            Harvester("PRF_GenericAnimalHarvester_II",-31,-12,-31,-10);
            Line("I",[(-33,9),(-20,9),(-20,1)],(6,8));
            Line("I",[(-31,-10),(-20,-10),(-20,-1)],(4,6));
            Line("I",[(-22,5),(-22,1)]);
            Line("I",[(-22,-6),(-22,-1)]);

            void Harvester(string name,int x,int z,int outX,int outZ)
            {
                foreach (var cell in Rect(x,z,x + 1,z + 1)) cell.GetPlant(Map)?.Destroy();
                var machine = Put<Building_CompHarvester>(name,x,z);
                Output(machine,outX,outZ);
                Item("Hay",200,x,z);
            }
        }

        private static ThingFilter Goods(params string[] categories)
        {
            var filter = new ThingFilter();
            foreach (string name in categories) filter.SetAllow(DefDatabase<ThingCategoryDef>.GetNamed(name),true);
            return filter;
        }

        private static void Branch(Building_BeltSplitter table,Rot4 side,DirectionPriority priority,ThingFilter goods)
        {
            table.AddOutgoingLink(side);
            var link = table.OutputLinks[side];
            link.Active = true;
            link.Priority = priority;
            link.CopyAllowancesFrom(goods);
        }

        private void MainBelt()
        {
            const string table = "PRF_Conveyor_Splitter_I";
            Line("III",[(-22,0),(-15,0)]);
            var carcasses = Put<Building_BeltSplitter>(table,-14,0);
            Line("III",[(-13,0),(-7,0)]);
            var wool = Put<Building_BeltSplitter>(table,-6,0);
            Line("III",[(-5,0),(1,0)]);
            var food = Put<Building_BeltSplitter>(table,2,0);
            Line("III",[(3,0),(12,0)],null,(10,0));

            Line("I",[(-14,1),(-14,3)]);
            grinder = Put<Building_ProgrammableAssembler>("PRF_MeatGrinder",-14,5);
            Output(grinder,-12,5);
            Line("I",[(-12,5),(-12,1)]);
            Bill(grinder,"ButcherCorpseFlesh");

            Line("I",[(-6,1),(-6,3)]);
            tailor = Put<Building_WorkTable>("ElectricTailoringBench",-6,7);
            var seat = tailor.InteractionCell - Map.Center;
            var sal = Put<Building_AutoMachineTool>("PRF_AutoCrafter",seat.x,seat.z);
            Output(sal,seat.x + 1,seat.z);
            Line("I",[(seat.x + 1,seat.z),(seat.x + 1,1)]);
            Connect(tailor.InteractionCell + IntVec3.West);
            Bill(tailor,"Make_Apparel_Tuque");

            Line("I",[(2,-1),(2,-3)]);
            cooker = Put<Building_ProgrammableAssembler>("PRF_SelfCookerIII",2,-6);
            Output(cooker,4,-6);
            Line("I",[(4,-6),(6,-6),(6,-1)]);
            Connect(Cell(0,-6));
            Bill(cooker,"CookMealFine");

            var everything = Goods("Root");
            Branch(carcasses,Rot4.North,DirectionPriority.VeryHigh,Goods("Corpses"));
            Branch(carcasses,Rot4.East,DirectionPriority.Low,everything);
            Branch(wool,Rot4.North,DirectionPriority.VeryHigh,Goods("Wools","Leathers"));
            Branch(wool,Rot4.East,DirectionPriority.Low,everything);
            Branch(food,Rot4.South,DirectionPriority.VeryHigh,Goods("MeatRaw","PlantFoodRaw","AnimalProductRaw"));
            Branch(food,Rot4.East,DirectionPriority.Low,everything);
        }

        private void Hall()
        {
            Room(10,-6,22,6,(13,-6),(13,6));
            store = Put<Store>("PRF_DigitalStorageUnit_I",14,0);
            store.GetStoreSettings().filter.SetAllowAll(null);
            store.GetStoreSettings().Priority = StoragePriority.Preferred;
            Shelf("PRF_SteelCrate_II",11,4,"Steel",300);
            Shelf("PRF_SteelCrate_II",19,3,"Plasteel",300);
            Shelf("PRF_WoodCrate_II",11,-5,"WoodLog",300);
            Shelf("PRF_WoodCrate_II",19,-5,"Cloth",300);
            // Steel for the builders leaves storage by a port, an arm and a wall belt.
            Connect(Cell(19,-3));
            Pull(20,-3,Rot4.East,"Steel");
            Line("II",[(21,-3),(35,-3)],null,(22,-3));
            var supplies = Put<Building_Storage>("PRF_SteelCrate_II",36,-3);
            supplies.settings.filter.SetDisallowAll();
            supplies.settings.filter.SetAllow(ThingDefOf.Steel,true);
            pusher = Put<Building_IOPusher>("PRF_IOPPusher_I",21,0,Rot4.East);
            pusher.BoundStorageUnit = store;
            pusher.GetStoreSettings().filter.SetDisallowAll();
            foreach (string name in new[] { "MealFine","Apparel_Tuque" }) pusher.GetStoreSettings().filter.SetAllow(ThingDef.Named(name),true);
            Line("II",[(22,0),(33,0)],null,(22,0));
            outlet = Put<Building_Storage>("PRF_SteelCrate_II",34,0);
            outlet.settings.filter.SetAllowAll(null);

            void Shelf(string name,int x,int z,string goods,int count)
            {
                var crate = Put<Building_Storage>(name,x,z);
                crate.settings.filter.SetDisallowAll();
                crate.settings.filter.SetAllow(ThingDef.Named(goods),true);
                foreach (var cell in crate.OccupiedRect())
                    if (count > 0) { var stack = ThingMaker.MakeThing(ThingDef.Named(goods)); count -= stack.stackCount = stack.def.stackLimit; GenSpawn.Spawn(stack,cell,Map); }
            }
        }

        /// <summary>The turntable sends slag to the furnace, stone chunks to the stone works and ore to a crate.</summary>
        private void Mine()
        {
            var drill = Put<Building>("PRF_DeepQuarry_mkII",5,12);
            Output(drill,7,12);
            Line("I",[(7,12),(9,12)]);
            var table = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",10,12);
            Line("I",[(11,12),(12,12)]);
            Line("I",[(10,13),(10,14)]);
            furnace = Put<Building_ProgrammableAssembler>("PRF_FurnaceIII",15,12);
            Output(furnace,17,12);
            Line("I",[(17,12),(17,0),(16,0)],null,(17,6));
            Bill(furnace,"ExtractMetalFromSlag");
            mason = Put<Building_ProgrammableAssembler>("PRF_StoneWorks",10,16);
            Output(mason,12,16);
            var blocks = Put<Building_Storage>("PRF_SteelCrate_II",12,16);
            blocks.settings.filter.SetAllowAll(null);
            Bill(mason,"Make_StoneBlocksAny");
            var slag = new ThingFilter();
            slag.SetAllow(ThingDef.Named("ChunkSlagSteel"),true);
            Branch(table,Rot4.East,DirectionPriority.VeryHigh,slag);
            Branch(table,Rot4.North,DirectionPriority.High,Goods("StoneChunks"));
            // Ore goes straight to a crate.
            Line("I",[(10,11),(10,10)]);
            Put<Building_Storage>("PRF_SteelCrate_II",10,8).settings.filter.SetAllowAll(null);
            Branch(table,Rot4.South,DirectionPriority.Low,Goods("Root"));
        }

        private void Fields()
        {
            corn = Field("Plant_Corn",-19,-20,-12,-10);
            rice = Field("Plant_Rice",-9,-20,8,-10);
            foreach (int x in new[] { -9,-15,-18 })
            {
                var arm = Put<Arm>("PRF_GrowzonePuller_I",x,-9,Rot4.North);
                arm.settings.filter.SetAllowAll(null);
                arm.TakeSingleItems = false;
                AccessTools.Property(typeof(Arm),"ExtractionEnabled").SetValue(arm,true);
            }
            // The player completes both corn lines on camera. One joins the main belt, the other passes under it.
            Line("I",[(-18,-8),(-18,-4)]);
            Line("I",[(-18,4),(-18,5)]);
            Put<Building_Storage>("PRF_WoodCrate_II",-18,6).settings.filter.SetAllowAll(null);
            Line("I",[(-9,-8),(-9,-1)],(1,6));
            foreach (var (x,name) in new[] { (-17,"PRF_DroneCultivator_III"),(-13,"PRF_DroneCultivator_II"),(-5,"PRF_DroneCultivator_III"),(8,"PRF_DroneCultivator_III") })
            {
                var station = Put<Building_DroneCultivator>(name,x,-9);
                if (!Map.areaManager.TryMakeNewAllowed(out var area)) continue;
                foreach (var cell in x < -10 ? Rect(-24,-22,-11,-1) : Rect(-11,-22,12,-1)) area[cell] = true;
                station.DroneAllowedArea = area;
            }

            Zone_Growing Field(string crop,int x1,int z1,int x2,int z2)
            {
                var zone = new Zone_Growing(Map.zoneManager);
                Map.zoneManager.RegisterZone(zone);
                zone.SetPlantDefToGrow(ThingDef.Named(crop));
                foreach (var cell in Rect(x1,z1,x2,z2))
                {
                    zone.AddCell(cell);
                    Grow(crop,cell,Mathf.Clamp(.45f + (cell.x - Cell(x1,0).x) / 24f + Rand.Range(-.08f,.08f),.45f,1f)).sown = true;
                }
                return zone;
            }
        }

        private void Assembly()
        {
            Room(24,3,40,13,(36,3));
            var database = (Building_RecipeHolder)ThingMaker.MakeThing(ThingDef.Named("PRF_RecipeDatabase"));
            database.Recipes.Add(DefDatabase<RecipeDef>.GetNamed("Make_ComponentIndustrial"));
            database.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(database,Cell(30,8),Map);
            consumers.Add(database);
            foreach (var (name,x) in new[] { ("PRF_TypeOneAssembler_I",28),("PRF_TypeTwoAssembler_II",32) })
            {
                var machine = Put<Building_ProgrammableAssembler>(name,x,8);
                Connect(Cell(x - 1,6));
                Output(machine,x + 1,6);
                Stockpile(StoragePriority.Critical,x + 1,6,x + 1,6,"ComponentIndustrial");
                Bill(machine,"Make_ComponentIndustrial");
                assemblers.Add(machine);
                Pull(x + 1,5,Rot4.South,"ComponentIndustrial");
                Line("I",[(x + 1,4),(x + 1,1)],null,(x + 1,3));
            }
        }

        private void Laboratory()
        {
            Room(24,-16,33,-6,(28,-6));
            Put<Building>("PRF_256k_Battery",26,-14).GetComp<CompPowerBattery>().SetStoredEnergyPct(.9f);
            terminal = Put<Building_ResearchBench>("PRF_ResearchTerminal",28,-11);
            Find.ResearchManager.SetCurrentProject(DefDatabase<ResearchProjectDef>.AllDefs.First(p => !p.IsFinished && p.CanStartNow &&
                p.requiredResearchBuilding == null && p.baseCost >= 300));
            // The build menu shows what a developed colony has.
            var topic = Find.ResearchManager.GetProject();
            foreach (var project in DefDatabase<ResearchProjectDef>.AllDefs.Where(p => p != topic && !p.IsFinished).ToArray())
                Find.ResearchManager.FinishProject(project,doCompletionDialog: false,doCompletionLetter: false);
        }

        internal void Fill()
        {
            foreach (var (name,count) in new[] { ("Steel",9000),("WoodLog",3000),("Cloth",4500),("RawRice",3000),("Milk",600),
                ("ComponentIndustrial",400),("Plasteel",1500),("Gold",900),("Silver",3000),("Uranium",600),
                ("MedicineIndustrial",90),("MedicineHerbal",120),("Neutroamine",60),("Beer",50),("SmokeleafJoint",40),("Chocolate",90),("Pemmican",150),
                ("BlocksGranite",450),("BlocksMarble",300),("Jade",250),("ComponentSpacer",20),("Chemfuel",450),("WoolSheep",300),("Leather_Plain",150) }) Stock(name,count);
            Gear();
        }

        internal IEnumerable<Observation> Inspect()
        {
            var idle = consumers.Where(b => b.Spawned && b.GetComp<CompPowerTrader>() is not { PowerOn: true }).Select(b => b.def.defName).Distinct();
            yield return new(!idle.Any(),$"{consumers.Count} consumers, without power: {string.Join(", ",idle)}");
            foreach (string name in new[] { "WoolSheep","Milk","MealFine","Apparel_Tuque","ComponentIndustrial","RawRice","ChunkSlagSteel" })
                yield return new(true,$"{name} {Map.listerThings.ThingsOfDef(ThingDef.Named(name)).Sum(t => t.stackCount)} in {store.StoredItems.Where(t => t.def.defName == name).Sum(t => t.stackCount)} stored");
            yield return new(true,"Leather " + store.StoredItems.Where(t => t.def.defName.StartsWith("Leather")).Sum(t => t.stackCount) +
                ", meat " + store.StoredItems.Where(t => t.def.defName.StartsWith("Meat_")).Sum(t => t.stackCount) +
                ", corpses " + store.StoredItems.Count(t => t is Corpse));
            foreach (var belt in Map.listerBuildings.AllBuildingsColonistOfClass<Building_BeltConveyor>().Where(b => b.GetInspectString().Contains("stuck")))
                yield return new(true,"Belt waits " + (belt.Position - Map.Center) + " " + belt.Carrying()?.LabelShort);
        }
    }
}
