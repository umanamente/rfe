using HarmonyLib;
using ProjectRimFactory.AnimalStation;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>The last places of the film: a greenhouse, a laboratory and the whole map in the evening.</summary>
    private sealed partial class PromoFactory
    {
        private readonly List<Zone_Growing> beds = [];
        private Building_Storage harvest;
        private readonly List<(IntVec3 Cell,string Goods)> outlets = [];
        private readonly List<(string Name,int X,int Z)> scholars = [("Iris",62,45),("Leo",62,39),("Mina",58,44)];
        private readonly List<Pawn> researchers = [];

        /// <summary>A closed greenhouse with its own light. Drones and nano cultivators work the beds, and a belt takes the harvest away.</summary>
        private void Greenhouse()
        {
            House(74,22,98,40,"Steel","PavedTile",(74,30),(86,22),(86,40));
            Floor("Concrete",71,28,73,33);
            Floor("PRF_StripedTileLeft",75,30,97,30);
            Floor("PRF_StripedTileLeft",75,32,97,32);
            Line("II",[(75,31),(94,31)]);
            harvest = Crate(95,31,"PRF_SteelCrate_II",9,"RawBerries","MedicineHerbal","DevilstrandCloth","RawHops");
            Bed("Plant_Strawberry",76,24,85,29,"PRF_DroneCultivator_II_sun");
            Bed("Plant_Devilstrand",87,24,96,29,"PRF_OldTypeCultivator_Sun");
            Bed("Plant_Healroot",76,33,85,38,"PRF_OldTypeCultivator_Sun");
            Bed("Plant_Hops",87,33,96,38,"PRF_DroneCultivator_II_sun");
            foreach (int x in new[] { 78,83,89,93 })
            {
                Pick(x,30,Rot4.North);
                Pick(x,32,Rot4.South);
            }
            foreach (int x in new[] { 86 }) foreach (int z in new[] { 24,28,34,38 }) Put<Building>("Column",x,z,null,ThingDefOf.Steel);
            foreach (int z in new[] { 26,36 }) Pot(86,z);
            foreach (var cell in Rect(74,22,98,40)) Map.roofGrid.SetRoof(cell,RoofDefOf.RoofConstructed);
            Visit(("Kira",80,31),("Hugo",91,31));

            void Pick(int x,int z,Rot4 heading)
            {
                var arm = Put<Arm>("PRF_GrowzonePuller_I",x,z,heading);
                arm.settings.filter.SetAllowAll(null);
                arm.TakeSingleItems = false;
                Work(arm,true);
            }

            void Bed(string crop,int x1,int z1,int x2,int z2,string machine)
            {
                var plant = ThingDef.Named(crop);
                var zone = new Zone_Growing(Map.zoneManager);
                Map.zoneManager.RegisterZone(zone);
                zone.SetPlantDefToGrow(plant);
                int x = (x1 + x2) / 2, z = (z1 + z2) / 2;
                Put<Building>("PRF_Sprinkler_II",x + 3,z);
                var keeper = Put<Building>(machine,x,z);
                if (keeper.GetComp<CompPowerWorkSetting>() is { } reach) reach.SupplyPowerForRange = reach.MaxPowerForRange;
                foreach (var cell in Rect(x1,z1,x2,z2))
                {
                    Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed("SoilRich"));
                    if (cell.GetEdifice(Map) != null) continue;
                    zone.AddCell(cell);
                    Grow(crop,cell,Rand.Range(.5f,.95f)).sown = true;
                }
                beds.Add(zone);
            }
        }

        /// <summary>A robot workshop and a research hall above the square with the memorials.</summary>
        private void Institute()
        {
            House(40,36,68,50,"BlocksMarble","SterileTile",(47,36),(61,36),(54,43));
            Floor("Concrete",43,35,65,35);
            foreach (int z in Enumerable.Range(37,13)) if (Cell(54,z).GetEdifice(Map) == null) Put<Building>(z == 43 ? "Door" : "Wall",54,z,null,ThingDef.Named("BlocksMarble"));
            Floor("PavedTile",41,37,53,49);
            Floor("PRF_StripedTileLeft",41,42,50,42);
            Line("II",[(41,43),(50,43)]);
            Crate(51,43,"PRF_SteelCrate_II",6,"ComponentSpacer").settings.filter.SetAllowAll(null);
            Station("TableRoboticMachining","PRF_GodlyCrafter","",45,47,true);
            Station("TableRoboticMachining","PRF_OverclockedAutoAssemblerII","",50,47,true);
            Station("FabricationBench","PRF_AutoCrafter","Make_ComponentSpacer",44,39,false);
            Set("PRF_MiniDroneColumn",41,49);
            Set("PRF_MiniDroneColumn",53,38);
            Set("ToolCabinet",50,38);
            foreach (var (x,z) in new[] { (42,37),(42,46),(48,49),(49,40),(53,48),(60,43),(60,49),(67,40) }) Set("StandingLamp",x,z);
            outlets.AddRange([(Cell(45,45),"PRF_DroneModule"),(Cell(50,45),"PRF_RoboticArm"),(Cell(44,41),"ComponentSpacer")]);
            foreach (var (name,x,z) in new[] { ("PRF_ResearchTerminal",57,47),("PRF_ResearchTerminal",57,39),("PRF_ResearchTerminal",66,43) }) Set(name,x,z);
            foreach (int z in new[] { 47,40 }) Set("HiTechResearchBench",62,z);
            Set("MultiAnalyzer",66,48);
            foreach (var (x,z) in new[] { (55,37),(67,37),(55,49),(60,37) }) Pot(x,z);
            Floor("PRF_StripedTileLeft",41,41,41,41);
            foreach (int x in new[] { 45,50,55,60,65 }) Set("SolarGenerator",x,15);
            foreach (int x in new[] { 19,24,29 }) Set("SolarGenerator",x,-17);
            foreach (var (x,z) in new[] { (39,35),(69,35),(54,35),(47,34),(61,34) }) Set("PRF_IndustrialLamp",x,z);
            if (Find.ResearchManager.GetProject() == null)
                Find.ResearchManager.SetCurrentProject(DefDatabase<ResearchProjectDef>.AllDefs.Where(p => !p.IsFinished && p.CanStartNow && p.requiredResearchBuilding == null).MaxBy(p => p.baseCost));
            Later(() =>
            {
                foreach (var (name,x,z) in scholars)
                {
                    var person = Person(name,x,z,WorkTypeDefOf.Research);
                    Dress(person,"Apparel_Pants","Apparel_CollarShirt");
                    researchers.Add(person);
                }
                Stock("ComponentSpacer",40);
                Stock("Gold",300);
            });
        }

        /// <summary>First seconds of the greenhouse and of the laboratory.</summary>
        private const float Glass = Cut + 48, Science = Cut + 56;

        /// <summary>
        /// The film ends with the music. The camera rises from the laboratory over the memorials until the whole map is visible, and evening falls.
        /// </summary>
        internal const float Finish = 111.617f;

        private static PromoCamera Greenery => new((0,79.5f,30.5f,8.2f),(8,84.4f,31.3f,8));
        private static PromoCamera Ascent => new((0,47.5f,43.5f,7.4f),(6,53,38.5f,9.6f),(7.2f,52,37,11.8f),(10.4f,8,7,49),(12,0,2,54.4f),(Finish - Science,0,2,56.2f));

        private void Evening()
        {
            if (beds.Count == 0) return;
            if (clock > Glass - 6 && ready.Add("beds"))
                foreach (var plant in beds.SelectMany(b => b.Cells).Select(c => c.GetPlant(Map)))
                    if (plant != null) plant.Growth = Rand.Chance(.45f) ? 1f : Mathf.Max(plant.Growth,.6f);
            // The crate of the greenhouse never fills up, otherwise its belt would stop.
            Leave(harvest,9);
            if (clock > Glass - 6 && ready.Add("aisle"))
                foreach (var cell in Rect(75,30,97,32)) if (cell.GetFirstThing<Building_BeltConveyor>(Map) == null) Tidy(cell);
            if (clock > Science - 1 && ready.Add("dust"))
                foreach (var cell in Rect(41,37,67,49))
                {
                    Map.areaManager.Home[cell] = true;
                    if (cell.Standable(Map) && Rand.Chance(.22f)) FilthMaker.TryMakeFilth(cell,Map,ThingDefOf.Filth_Dirt);
                }
            // The robot workshop delivers its products much faster than in the game.
            for (int i = 0; i < outlets.Count; i++)
                if (clock > Science - 4 && ready.Add($"product {i} {(int)((clock + i * .45f) / 1.3f)}") && outlets[i].Cell.GetFirstItem(Map) == null)
                {
                    var goods = ThingMaker.MakeThing(ThingDef.Named(outlets[i].Goods));
                    GenSpawn.Spawn(goods,outlets[i].Cell,Map);
                }
            // The day ends slowly. The night keeps enough light to recognize the map.
            glow = clock < Glass ? null : Mathf.Lerp(.95f,.16f,Mathf.Pow(Mathf.Clamp01((clock - Glass) / (Finish - 6 - Glass)),1.4f));
            foreach (var person in researchers)
            {
                if (person.CurJobDef == JobDefOf.Research) continue;
                var bench = Map.listerBuildings.AllBuildingsColonistOfClass<Building_ResearchBench>()
                    .Where(b => person.CanReserveAndReach(b,PathEndMode.InteractionCell,Danger.Some)).OrderBy(b => b.Position.DistanceToSquared(person.Position)).FirstOrDefault();
                if (bench != null) person.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Research,bench),JobCondition.InterruptForced);
            }
        }

        private static float? glow;

        /// <summary>The film has its own sun, so that the evening comes in seconds.</summary>
        private static void Sunset(ref float __result) => __result = glow ?? __result;
    }
}
