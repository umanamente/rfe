using HarmonyLib;
using ProjectRimFactory.AnimalStation;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Industry;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class PromoFactory
    {
        private Building_Slaughterhouse house, bunker;
        private Store cold;
        private Building_ColdStorage archive;

        /// <summary>The slaughterhouses stand in the middle of the pasture and face different sides.</summary>
        private void Pasture()
        {
            foreach (var cell in Rect(-80,-15,-24,16).EdgeCells)
            {
                int x = cell.x - Origin.x, z = cell.z - Origin.z;
                Put<Building>((x,z) == (-24,7) ? "FenceGate" : "Fence",x,z,x is -80 or -24 ? Rot4.East : Rot4.North,ThingDefOf.WoodLog);
            }
            Put<Building>("PenMarker",-52,11);
            Ranch();
            // Four machines form a square around the main belt. Each has one short belt of its own.
            house = Butcher("PRF_Slaughterhouse",-44,Rot4.West);
            bunker = Butcher("PRF_Slaughterhouse_II",-34,Rot4.East);
            foreach (var (name,x) in new[] { ("PRF_Shearer",-44),("PRF_Milker",-34) })
            {
                var machine = Put<Building_CompHarvester>(name,x,-4);
                Output(machine,x,-2);
                Item("Hay",200,x,-4);
                if (machine.GetComp<CompPowerWorkSetting>() is { } reach) reach.SupplyPowerForRange = reach.MaxPowerForRange;
                Line("II",[(x,2),(x,1)]);
                Line("II",[(x,-2),(x,-1)]);
            }
            // Wool, milk and carcasses share the last belt. It leaves the pasture under the fence.
            Line("II",[(-46,0),(-23,0)],(21,23));

            Building_Slaughterhouse Butcher(string name,int x,Rot4 side)
            {
                var machine = Put<Building_Slaughterhouse>(name,x,4,side);
                Output(machine,x,2);
                var reach = machine.GetComp<CompPowerWorkSetting>();
                reach.SupplyPowerForRange = reach.MaxPowerForRange;
                return machine;
            }
        }

        private static readonly string[] stock = ["Steel","Plasteel","ComponentIndustrial","Gold","Cloth","WoodLog","WoolSheep","MedicineIndustrial",
            "Uranium","Silver","Chemfuel","ComponentSpacer","BlocksMarble","RawPotatoes","MealSurvivalPack","Neutroamine"];
        private static readonly int[] full = [64,41,52,18,16,13,11,27,37,58,45,9,16,12,33,14];

        private void Stocked(int index,int x,int z) =>
            Crate(x,z,index % 8 is >= 4 and <= 6 || index is 12 or 13 ? "PRF_WoodCrate_II" : "PRF_SteelCrate_II",full[index],stock[index]);

        /// <summary>One turntable sends clothes and weapons to the archive, food to the refrigerated unit and the rest to digital storage.</summary>
        private void Warehouse()
        {
            Room(10,-8,34,8,(23,-8),(23,8),(34,4));
            var hub = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",13,0);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",13,1,Rot4.North);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",13,-1,Rot4.South);
            Line("III",[(14,0),(15,0)]);
            store = Put<Store>("PRF_DigitalStorageUnit_I",18,0);
            archive = Put<Building_ColdStorage>("PRF_ColdStorageUnit_I",13,4);
            cold = Put<Store>("PRFCoolDSU",13,-4);
            foreach (var unit in new[] { store,cold })
            {
                unit.GetStoreSettings().filter.SetAllowAll(null);
                unit.GetStoreSettings().Priority = StoragePriority.Preferred;
            }
            archive.GetSettings.filter.SetAllowAll(null);
            // Every unit receives its goods through a port at the end of the belt.
            foreach (var (x,z,unit) in new (int,int,ILinkableStorageParent)[] { (13,2,archive),(13,-2,cold),(16,0,store),(18,2,store) })
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",x,z).BoundStorageUnit = unit;
            Branch(hub,Rot4.North,DirectionPriority.VeryHigh,Goods("Apparel","Weapons","Corpses"));
            Branch(hub,Rot4.South,DirectionPriority.VeryHigh,Goods("Foods"));
            Branch(hub,Rot4.East,DirectionPriority.Low,Goods("Root"));

            int index = 0;
            foreach (int z in new[] { 5,2,-3,-6 })
                foreach (int x in new[] { 22,25,28,31 }) Stocked(index++,x,z);

            // The finished goods belt runs to the yard in front of the workshops.
            Line("III",[(22,0),(70,0)],null,(34,0));
            Crate(71,0,"PRF_SteelCrate_II",30,"MealFine","ComponentIndustrial","Plasteel");
            Crate(73,4,"PRF_SteelCrate_II",44,"Plasteel");
            Crate(73,7,"PRF_WoodCrate_II",13,"MealSurvivalPack");
            Crate(73,-4,"PRF_SteelCrate_II",28,"ComponentIndustrial");
            Crate(73,-7,"PRF_WoodCrate_II",15,"Cloth");
            Push(21,0,Rot4.East,store,"ComponentIndustrial","Plasteel","Steel");
            Push(22,-1,Rot4.North,cold,"MealFine");

            void Push(int x,int z,Rot4 side,ILinkableStorageParent unit,params string[] allowed)
            {
                var pusher = Put<Building_IOPusher>("PRF_IOPPusher_I",x,z,side);
                pusher.BoundStorageUnit = unit;
                pusher.GetStoreSettings().filter.SetDisallowAll();
                foreach (string name in allowed) pusher.GetStoreSettings().filter.SetAllow(ThingDef.Named(name),true);
            }
        }

        /// <summary>
        /// Four assemblers make the same sword. The prime model fills its crate slowly with masterworks and the
        /// overclocked one fills it quickly with plain goods. The basic model makes parts.
        /// </summary>
        private void Assembly()
        {
            Room(38,5,70,20,(44,5),(56,5),(66,5));
            const string sword = "Make_MeleeWeapon_LongSword";
            foreach (var (name,x,quality,stacks) in new[] { ("PRF_TypeOneAssembler_I",42,QualityCategory.Normal,14),("PRF_TypeTwoAssembler_I",48,QualityCategory.Good,20),
                ("PRF_TypeTwoAssembler_II",54,QualityCategory.Masterwork,5),("PRF_TypeTwoAssembler_III",60,QualityCategory.Poor,52) })
            {
                var database = (Building_RecipeHolder)ThingMaker.MakeThing(ThingDef.Named("PRF_RecipeDatabase"));
                database.Recipes.Add(DefDatabase<RecipeDef>.GetNamed(sword));
                database.SetFactionDirect(Faction.OfPlayer);
                GenSpawn.Spawn(database,Cell(x - 2,17),Map);
                consumers.Add(database);
                var machine = Put<Building_ProgrammableAssembler>(name,x,16);
                Bill(machine,sword);
                Deliver(machine,x);
                var crate = Crate(x,8,"PRF_SteelCrate_II",0,"MeleeWeapon_LongSword");
                for (int i = 0; i < stacks; i++)
                {
                    var item = ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
                    item.TryGetComp<CompQuality>().SetQuality(quality,ArtGenerationContext.Colony);
                    Pack(crate,item);
                }
            }
            var parts = Put<Building_ProgrammableAssembler>("PRF_PartAssembler",66,16);
            Bill(parts,"Make_ComponentIndustrial");
            foreach (var (x,stacks) in new[] { (45,22),(51,31),(57,17),(63,40) }) Crate(x,11,"PRF_SteelCrate_II",stacks,"Steel");
            Deliver(parts,66);
            Crate(66,8,"PRF_SteelCrate_II",23,"ComponentIndustrial");

            void Deliver(Building_ProgrammableAssembler machine,int x)
            {
                Connect(Cell(x - 2,16));
                Output(machine,x,14);
                Line("II",[(x,14),(x,10)]);
                assemblers.Add(machine);
            }
        }

        /// <summary>Every S.A.L. model works at an ordinary bench. Ports supply them, and two belts carry the products away.</summary>
        private void Benches()
        {
            Room(38,-21,70,-4,(44,-4),(60,-4),(38,-12));
            foreach (var (bench,arm,recipe,x,z) in new[] {
                ("HandTailoringBench","PRF_AutoCrafterSimple","Make_Apparel_Tuque",42,-7),
                ("ElectricSmithy","PRF_AutoCrafter","Make_MeleeWeapon_Knife",48,-7),
                ("TableMachining","PRF_OverclockedAutoAssembler","Make_Apparel_FlakVest",54,-7),
                ("FabricationBench","PRF_OverclockedAutoAssemblerII","Make_ComponentIndustrial",61,-7),
                ("TableRoboticMachining","PRF_GodlyCrafter","Make_MeleeWeapon_Mace",42,-15),
                ("TableSculpting","PRF_TheArtMachine","Make_SculptureSmall",48,-15),
                ("TableSculpting","PRF_TheArtMaster","Make_SculptureSmall",54,-15),
                ("ElectricStove","PRF_SALAutoCooker","CookMealSimple",61,-15) })
            {
                var table = Put<Building_WorkTable>(bench,x,z);
                var seat = table.InteractionCell - Origin;
                var sal = Put<Building_AutoMachineTool>(arm,seat.x,seat.z);
                Output(sal,seat.x,seat.z - 1);
                var port = Connect(Cell(seat.x - 1,seat.z));
                if (recipe == "CookMealSimple") port.BoundStorageUnit = cold;
                var def = table.def.AllRecipes.FirstOrDefault(r => r.defName == recipe) ?? table.def.AllRecipes.First(r => r.ProducedThingDef != null);
                Bill(table,def.defName);
            }
            foreach (var (x,name,goods,stacks) in new[] { (42,"PRF_WoodCrate_II","Cloth",12),(46,"PRF_SteelCrate_II","Steel",33),(50,"PRF_SteelCrate_II","ComponentIndustrial",21),
                (54,"PRF_WoodCrate_II","WoodLog",15),(58,"PRF_SteelCrate_II","BlocksMarble",26),(62,"PRF_WoodCrate_II","RawPotatoes",10) }) Crate(x,-13,name,stacks,goods);
            foreach (int z in new[] { -9,-17 })
            {
                Line("II",[(41,z),(66,z)]);
                var outlet = Crate(67,z,"PRF_SteelCrate_II",0);
                outlet.settings.filter.SetAllowAll(null);
            }
        }

        private void Laboratory()
        {
            Room(15,-21,33,-11,(24,-11));
            foreach (var (name,x,z) in new[] { ("PRF_256k_Battery",18,-19),("PRF_64k_Battery",22,-19),("PRF_16k_Battery",25,-19),("PRF_4k_Battery",27,-19),("PRF_4k_Battery",28,-19) })
                Put<Building>(name,x,z).GetComp<CompPowerBattery>().SetStoredEnergyPct(.9f);
            Put<Building_ResearchBench>("PRF_ResearchTerminal",20,-14);
            Put<Building>("HiTechResearchBench",28,-14);
            Put<Building>("MultiAnalyzer",24,-14);
            Find.ResearchManager.SetCurrentProject(DefDatabase<ResearchProjectDef>.AllDefs.First(p => !p.IsFinished && p.CanStartNow &&
                p.requiredResearchBuilding == null && p.baseCost >= 300));
            // The build menu shows what a developed colony has.
            var topic = Find.ResearchManager.GetProject();
            foreach (var project in DefDatabase<ResearchProjectDef>.AllDefs.Where(p => p != topic && !p.IsFinished).ToArray())
                Find.ResearchManager.FinishProject(project,doCompletionDialog: false,doCompletionLetter: false);
        }

        /// <summary>Three houses under construction. Each kind of wagon supplies its part of the walls.</summary>
        private readonly List<Action> plans = [];

        /// <summary>Gives the builders their work. Before that the site waits in its first state.</summary>
        private void StartWork()
        {
            foreach (var plan in plans) plan();
            plans.Clear();
        }

        private void Site()
        {
            Floor("WoodPlankFloor",23,-41,30,-33);
            Floor("PavedTile",41,-41,47,-33);
            House(22,-42,36,-27,ThingDefOf.WoodLog);
            House(39,-42,53,-27,ThingDef.Named("BlocksGranite"),true);
            Garage(56,-38,61,-27);
            House(63,-42,71,-27,ThingDefOf.Steel);
            var platform = Wagon("RFE_WagonPlatform",32,-31,("WoodLog",75),("WoodLog",75),("WoodLog",75),("WoodLog",60));
            List(platform,"Pins").Add(new StockPin { Material = ThingDefOf.WoodLog,Minimum = 150,Maximum = 300 });
            foreach (var (name,x,z,goods) in new[] { ("RFE_WagonCaravan",50,-31,"BlocksGranite"),("RFE_WagonCourier",67,-31,"Steel") })
            {
                var wagon = Wagon(name,x,z,(goods,75),(goods,75));
                List(wagon,"Links").Add(new SupplyLink { Store = store });
                List(wagon,"Pins").Add(new StockPin { Material = ThingDef.Named(goods),Minimum = 75,Maximum = 150 });
                var modules = List(wagon,"Installed");
                for (int i = 0; i < 2; i++) modules.Add(Enum.Parse(modules.GetType().GetGenericArguments()[0],"DroneBay"));
            }

            static System.Collections.IList List(Wagon wagon,string field) =>
                (System.Collections.IList)AccessTools.Field(typeof(Wagon),field).GetValue(wagon);

            Wagon Wagon(string name,int x,int z,params (string Name,int Count)[] cargo)
            {
                var wagon = Put<Wagon>(name,x,z);
                wagon.settings.Priority = StoragePriority.Critical;
                var cells = wagon.OccupiedRect().Cells.ToArray();
                for (int i = 0; i < cargo.Length; i++)
                {
                    var stack = ThingMaker.MakeThing(ThingDef.Named(cargo[i].Name));
                    stack.stackCount = Math.Min(cargo[i].Count,stack.def.stackLimit);
                    GenSpawn.Spawn(stack,cells[i % cells.Length],Map);
                }
                return wagon;
            }

            // A finished garage, four cells wide. A caravan stands across it and has to turn before it can leave.
            void Garage(int x1,int z1,int x2,int z2)
            {
                Floor("PavedTile",x1 + 1,z1 + 1,x2 - 1,z2 - 1);
                var walls = Rect(x1,z1,x2,z2).EdgeCells.ToHashSet();
                foreach (var cell in Rect(x1,z1,x2,z2))
                {
                    Map.areaManager.NoRoof[cell] = true;
                    garage.Add(cell);
                    if (!walls.Contains(cell)) continue;
                    var (x,z) = (cell.x - Origin.x,cell.z - Origin.z);
                    Put<Building>((x,z) == (x1 + 2,z2) ? "Door" : "Wall",x,z,null,ThingDef.Named("BlocksSandstone"));
                }
            }

            void House(int x1,int z1,int x2,int z2,ThingDef stuff,bool passage = false)
            {
                int split = (x1 + x2) / 2 + 2, across = (z1 + z2) / 2 + 2;
                var cells = Rect(x1,z1,x2,z2).EdgeCells.Concat(Rect(split,z1 + 1,split,z2 - 1).Cells).Concat(Rect(x1 + 1,across,split - 1,across).Cells).Distinct();
                foreach (var cell in cells)
                {
                    int x = cell.x - Origin.x, z = cell.z - Origin.z;
                    // A caravan drives through the entrance of this house, so the entrance stands already.
                    if (passage && z == z2 && Math.Abs(x - x1 - 4) <= 1) { Put<Building>(x == x1 + 4 ? "Door" : "Wall",x,z,null,stuff); continue; }
                    bool door = (x,z) == (split,z1 + 4) || (x,z) == (x1 + 4,across) || (x,z) == (split,z2 - 3) || z == z2 && x == x1 + 4;
                    // The lower left part of the house with the entrance is ready. Everything else exists as a plan.
                    if (passage && x < split && z <= across && !(z == across && x > x1 + 6)) Put<Building>(door ? "Door" : "Wall",x,z,null,stuff);
                    else plans.Add(() => GenConstruct.PlaceBlueprintForBuild(door ? ThingDefOf.Door : ThingDefOf.Wall,cell,Map,Rot4.North,Faction.OfPlayer,stuff));
                }
                if (passage)
                {
                    // Builders would leave their walls for a roof.
                    foreach (var cell in Rect(x1,z1,x2,z2)) Map.areaManager.NoRoof[cell] = true;
                }
                // Tiles for the open rooms.
                foreach (var cell in Rect(split + 1,z1 + 1,x2 - 1,z1 + 5)) plans.Add(() => GenConstruct.PlaceBlueprintForBuild(DefDatabase<TerrainDef>.GetNamed("PavedTile"),cell,Map,Rot4.North,Faction.OfPlayer,null));
            }
        }

        internal void Fill()
        {
            foreach (var (name,count) in new[] { ("Steel",9000),("WoodLog",3000),("Cloth",4500),("ComponentIndustrial",900),("Plasteel",1500),("Gold",900),
                ("Silver",3000),("Uranium",600),("MedicineIndustrial",90),("MedicineHerbal",120),("Neutroamine",60),("Beer",50),("SmokeleafJoint",40),
                ("BlocksGranite",900),("BlocksMarble",300),("Jade",250),("ComponentSpacer",20),("Chemfuel",3000),("WoolSheep",300),("Leather_Plain",150) }) Stock(name,count);
            foreach (var (name,count) in new[] { ("RawRice",3000),("Milk",600),("RawPotatoes",900),("RawCorn",900),("RawBerries",400),("Chocolate",90),("Pemmican",150),
                ("Meat_Cow",600),("MealFine",60) })
                for (int left = count; left > 0;)
                {
                    var item = ThingMaker.MakeThing(ThingDef.Named(name));
                    left -= item.stackCount = Math.Min(left,item.def.stackLimit);
                    cold.HandleNewItem(item);
                }
            Gear();
        }
    }
}
