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
        private readonly List<Building_DroneStation> docks = [];
        private readonly List<Bill> orderBook = [];

        /// <summary>A closed greenhouse with its own light. Drones and nano cultivators work the beds, and a belt takes the harvest away.</summary>
        private void Greenhouse()
        {
            House(74,22,98,40,"Steel","PavedTile",(74,30),(86,22),(86,40));
            Floor("Concrete",71,28,73,33);
            Floor("PRF_StripedTileLeft",75,30,97,30);
            Floor("PRF_StripedTileLeft",75,32,97,32);
            Line("III",[(75,31),(94,31)]);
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
            Visit(("Kira",80,30),("Hugo",86,32));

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
                if (keeper is Building_DroneStation dock) docks.Add(dock);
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
            Floor("SterileTile",41,37,53,49);
            Floor("PRF_StripedTileLeft",41,42,50,42);
            // The main belt is the fastest one and the branches are the slowest, so nothing piles up on the way to the crate.
            Line("III",[(41,43),(50,43)]);
            Crate(51,43,"PRF_SteelCrate_II",6,"ComponentSpacer").settings.filter.SetAllowAll(null);
            Order("TableRoboticMachining","PRF_AutoCrafter","MakePRF_RoboticArm",45,47,true);
            Order("TableRoboticMachining","PRF_AutoCrafter","MakePRF_DroneModule",50,47,true);
            Order("FabricationBench","PRF_AutoCrafter","Make_ComponentSpacer",44,39,false);
            Set("PRF_MiniDroneColumn",41,49);
            Set("PRF_MiniDroneColumn",53,38);
            Set("ToolCabinet",50,38);
            foreach (var (x,z) in new[] { (42,37),(42,46),(48,49),(49,40),(53,48),(60,43),(60,49),(67,40) }) Set("StandingLamp",x,z);
            outlets.AddRange([(Cell(45,45),"PRF_RoboticArm"),(Cell(50,45),"PRF_DroneModule"),(Cell(44,41),"ComponentSpacer")]);
            foreach (var (x,z,side) in new[] { (57,48,Rot4.East),(57,39,Rot4.North),(66,43,Rot4.West) }) Set("PRF_ResearchTerminal",x,z,side);
            foreach (int z in new[] { 47,40 }) Set("HiTechResearchBench",62,z);
            Set("MultiAnalyzer",66,48);
            foreach (var (x,z) in new[] { (55,37),(67,37),(55,49),(60,37) }) Pot(x,z);
            // The workshop keeps its parts at hand.
            Rack(43,49,"PRF_RoboticArm");
            Rack(46,49,"ComponentIndustrial");
            Rack(50,49,"PRF_DroneModule");
            Rack(52,40,"ComponentSpacer");
            Set("PRF_RecipeDatabase",42,48);
            Set("PRF_4k_Battery",41,45);
            if (Cell(41,45).GetEdifice(Map)?.GetComp<CompPowerBattery>() is { } reserve) batteries.Add((reserve,.8f,0));
            Set("SculptureSmall",53,46);
            Set("EndTable",41,37);
            Set("BookcaseSmall",49,37,Rot4.North);
            foreach (var (x,z) in new[] { (53,49),(53,41),(41,40),(52,37) }) Pot(x,z);
            // A reading corner, a chess table and a sculpture between the desks of the hall.
            Carpet("GreyDark",57,42,63,44);
            Set("SculptureLarge",61,42);
            Set("Couch",58,42,Rot4.North);
            Set("Bookcase",57,37,Rot4.North);
            Set("Bookcase",63,37,Rot4.North);
            Set("BookcaseSmall",65,37,Rot4.North);
            Set("ChessTable",56,41);
            Seat("Stool",55,41,Rot4.East);
            Set("Table1x2c",55,45);
            Seat("DiningChair",56,45,Rot4.West);
            Seat("Armchair",59,49,Rot4.South);
            Set("EndTable",58,49);
            Set("SculptureSmall",55,39);
            Set("VitalsMonitor",67,46);
            foreach (var (x,z) in new[] { (58,44),(63,42),(67,42),(64,49) }) Pot(x,z);
            Later(() => { foreach (var (x,z) in new[] { (55,45),(55,46) }) Item(x + z == 100 ? "Chocolate" : "Beer",3,x,z); });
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
                // An order without its research leaves the display of a bench dark.
                foreach (var recipe in Map.listerBuildings.AllBuildingsColonistOfClass<Building_WorkTable>().SelectMany(t => t.BillStack.Bills).Select(b => b.recipe).ToArray())
                    foreach (var project in (recipe.researchPrerequisites ?? []).Append(recipe.researchPrerequisite))
                        if (project is { IsFinished: false }) Find.ResearchManager.FinishProject(project);
            });

            // The benches wait for the camera. Their materials would leave for the loading yard long before.
            void Order(string bench,string arm,string recipe,int x,int z,bool above)
            {
                Station(bench,arm,recipe,x,z,above,"I");
                var bill = ((Building_WorkTable)Cell(x,z).GetEdifice(Map)).BillStack.Bills[^1];
                bill.suspended = true;
                orderBook.Add(bill);
            }
        }

        /// <summary>
        /// Drones of the greenhouse work without a break, so their stations would stay empty. The scenario calls one drone back at a time.
        /// Landing, hatch and the next start are the usual ones. Ripe crops fall in every bed for the pullers.
        /// </summary>
        private void Tend()
        {
            if (clock < Glass - 2 || clock > Science) return;
            foreach (var cell in beds.SelectMany(b => b.Cells))
                foreach (var dirt in cell.GetThingList(Map).OfType<Filth>().ToArray()) dirt.Destroy();
            for (int i = 0; i < docks.Count; i++)
            {
                if (!ready.Add($"dock {i} {(int)((clock + i * .8f) / 1.6f)}")) continue;
                var home = JobDefOf_Return;
                var team = (List<Pawn_Drone>)AccessTools.Field(typeof(Building_DroneStation),"SpawnedDrones").GetValue(docks[i]);
                // The first of the list has been out for the longest time.
                if (team.FirstOrDefault(d => d.Spawned && d.CurJobDef != home) is { } drone && team.All(d => d.CurJobDef != home))
                    drone.jobs.StartJob(JobMaker.MakeJob(home,docks[i]),JobCondition.InterruptForced);
            }
            for (int i = 0; i < beds.Count; i++)
            {
                if (!ready.Add($"crop {i} {(int)((clock + i * .35f) / 1.4f)}")) continue;
                var crop = beds[i].Cells.Select(c => c.GetPlant(Map)).Where(p => p is { Growth: > .8f } && p.Position.GetFirstItem(Map) == null)
                    .OrderBy(p => Rand.ValueSeeded(p.thingIDNumber ^ FilmTick)).FirstOrDefault();
                if (crop == null) continue;
                var yield = ThingMaker.MakeThing(crop.def.plant.harvestedThingDef);
                yield.stackCount = Rand.RangeInclusive(8,20);
                GenSpawn.Spawn(yield,crop.Position,Map);
                crop.Growth = .35f;
            }
        }

        private static JobDef JobDefOf_Return => DefDatabase<JobDef>.GetNamed("PRFDrone_ReturnToStation");

        /// <summary>First seconds of the greenhouse and of the laboratory.</summary>
        private const float Glass = Cut + 48, Science = Cut + 56;

        /// <summary>
        /// The film ends with the music. The camera rises from the laboratory over the memorials until the whole map is visible, and evening falls.
        /// </summary>
        internal const float Finish = 111.617f;

        private static PromoCamera Greenery => new((0,79.5f,30.5f,8.2f),(8,84.4f,31.3f,8));
        private static PromoCamera Ascent => new((0,47.5f,43.5f,7.4f),(5.6f,56.5f,43.5f,7.4f),(7.2f,52,37,11.8f),(10.4f,8,7,49),(12,0,2,54.4f),(Finish - Science,0,2,56.2f));

        private void Evening()
        {
            if (beds.Count == 0) return;
            if (clock > Glass - 6 && ready.Add("beds"))
                foreach (var plant in beds.SelectMany(b => b.Cells).Select(c => c.GetPlant(Map)))
                    if (plant is { LifeStage: not PlantLifeStage.Sowing }) plant.Growth = Rand.Chance(.45f) ? 1f : Mathf.Max(plant.Growth,.6f);
            // The crate of the greenhouse starts its scene with nine full stacks. After that only the harvest changes it.
            if (clock < Glass - 1) Leave(harvest,9);
            else if (ready.Add("harvest"))
                foreach (var item in harvest.slotGroup.HeldThings.ToArray()) item.stackCount = item.def.stackLimit;
            if (clock > Glass - 6 && ready.Add("aisle"))
                foreach (var cell in Rect(75,30,97,32)) if (cell.GetFirstThing<Building_BeltConveyor>(Map) == null) Tidy(cell);
            Tend();
            if (clock > Science - 2.5f && ready.Add("orders"))
            {
                foreach (var (name,count) in new[] { ("Plasteel",600),("Steel",600),("Gold",2000),("ComponentIndustrial",300) }) Stock(name,count);
                foreach (var bill in orderBook) bill.suspended = false;
            }
            // The laboratory is spotless, whatever people carry in on their shoes.
            if (clock > Science - 1)
                foreach (var cell in Rect(41,37,67,49))
                    foreach (var dirt in cell.GetThingList(Map).OfType<Filth>().ToArray()) dirt.Destroy();
            if (clock > Science && ready.Add("study"))
                foreach (var person in researchers) Report($"{person.LabelShort} at {person.Position - Origin}: {person.CurJobDef?.defName}");
            if (clock > Science && ready.Add("benches"))
                foreach (var arm in Map.listerBuildings.allBuildingsColonist.OfType<Building_AutoMachineTool>())
                {
                    var target = AccessTools.Field(typeof(Building_AutoMachineTool),"salTarget").GetValue(arm);
                    object Of(string name) => target == null ? null : AccessTools.Property(target.GetType(),name)?.GetValue(target) ?? AccessTools.Field(target.GetType(),name)?.GetValue(target);
                    var bill = (arm.Position + arm.Rotation.FacingCell).GetFirstThing<Building_WorkTable>(Map)?.BillStack.Bills.FirstOrDefault();
                    Report($"{arm.def.defName} at {arm.Position - Origin}: {arm.GetInspectString().Split('\n')[^1]} {bill?.recipe.defName} due={bill?.ShouldDoNow()} known={bill?.recipe.AvailableNow} {Of("Issue")} {(Of("Missing") as IngredientCount)?.Summary}");
                }
            // The robot workshop delivers its products much faster than in the game.
            for (int i = 0; i < outlets.Count; i++)
                if (clock > Science - 4 && ready.Add($"product {i} {(int)((clock + i * .45f) / 1.3f)}") && outlets[i].Cell.GetFirstItem(Map) == null)
                {
                    var goods = ThingMaker.MakeThing(ThingDef.Named(outlets[i].Goods));
                    GenSpawn.Spawn(goods,outlets[i].Cell,Map);
                }
            // The day ends slowly. The lamps of the building site already shine at dusk. The night keeps enough light to recognize the map.
            glow = clock < Houses ? null : Mathf.Min(clock < Glass ? .2f : .36f,Mathf.Lerp(.95f,.16f,Mathf.Pow(Mathf.Clamp01((clock - Glass) / (Finish - 6 - Glass)),1.4f)));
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
