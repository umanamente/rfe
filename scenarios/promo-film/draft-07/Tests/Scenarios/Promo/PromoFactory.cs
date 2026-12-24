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
        private Building_WorkTable tailor;
        private Building_ProgrammableAssembler grinder, cooker, mason;
        private readonly List<Building_ProgrammableAssembler> assemblers = [];
        private readonly List<Zone_Growing> fields = [];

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
                archive.HandleNewItem(item);
            }
        }

        internal bool Ready => store.Powered && cold.Powered;

        internal void Build()
        {
            Ground();
            Power();
            Pasture();
            Warehouse();
            MainBelt();
            Mine();
            Fields();
            Assembly();
            Benches();
            Laboratory();
            Site();
            Scenery();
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
            Landscape();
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
            foreach (var cell in Rect(-52,-42,87,38))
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
            Connect(Cell(0,-6)).BoundStorageUnit = cold;
            Bill(cooker,"CookMealFine");

            var everything = Goods("Root");
            Branch(carcasses,Rot4.North,DirectionPriority.VeryHigh,Goods("Corpses"));
            Branch(carcasses,Rot4.East,DirectionPriority.Low,everything);
            Branch(wool,Rot4.North,DirectionPriority.VeryHigh,Goods("Wools","Leathers"));
            Branch(wool,Rot4.East,DirectionPriority.Low,everything);
            Branch(food,Rot4.South,DirectionPriority.VeryHigh,Goods("MeatRaw","PlantFoodRaw","AnimalProductRaw"));
            Branch(food,Rot4.East,DirectionPriority.Low,everything);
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
