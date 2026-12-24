using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>Sketches of industrial zones. Every sketch takes 96 by 17 cells and has its own origin.</summary>
    private sealed partial class PromoFactory
    {
        internal bool Sketches { get; init; }

        private const int First = -55, Pitch = 18;
        private Action[] Drafts => [Halls,Yards,Campus];

        private void Sketch()
        {
            for (int i = 0; i < Drafts.Length; i++)
            {
                shift = new IntVec3(0,0,First - Pitch * i);
                foreach (var cell in Rect(-49,-9,49,9))
                    if (cell.GetFirstThing(Map,ThingDef.Named("HiddenConduit")) == null)
                    {
                        var wire = ThingMaker.MakeThing(ThingDef.Named("HiddenConduit"));
                        wire.SetFactionDirect(Faction.OfPlayer);
                        GenSpawn.Spawn(wire,cell,Map);
                    }
                Drafts[i]();
            }
            shift = IntVec3.Zero;
        }

        internal IEnumerable<int> Zones()
        {
            foreach (var unit in depots) FillUp(unit);
            Stock("ChunkSlagSteel",60);
            Stock("ChunkGranite",40);
            for (int i = 0; i < 120; i++) { Advance(5); yield return 0; }
            foreach (var belt in Map.listerBuildings.AllBuildingsColonistOfClass<Building_BeltConveyor>())
                if (belt.Position.z < Cell(0,First + 9).z) belt.Carrying()?.Destroy();
            foreach (var load in loads) load();
            for (int i = 0; i < 6; i++) { Advance(5); yield return 0; }
            for (int i = 0; i < Drafts.Length; i++)
                for (int x = -32; x <= 32; x += 32)
                {
                    var view = ((float)x,(float)(First - Pitch * i),9f);
                    foreach (int wait in stage.Settle(view)) yield return wait;
                    foreach (int wait in stage.Snap("zones",view,2)) yield return wait;
                }
        }

        /// <summary>One long factory building. The main belt passes five halls, from the furnaces to the loading dock.</summary>
        private void Halls()
        {
            Floor("Concrete",-49,-9,49,9);
            Floor("PavedTile",-27,-7,-9,7);
            Floor("MetalTile",-7,-7,13,7);
            Floor("SterileTile",15,-7,28,7);
            Floor("PavedTile",30,-7,46,7);
            foreach (var (x1,x2) in new[] { (-47,-29),(-27,-9),(-7,13),(15,28) }) Floor("PRF_StripedTileLeft",x1,-1,x2,-1);
            Room(-48,-8,47,8,(-38,-8),(-18,8),(4,-8),(22,8),(47,-4),(47,4));
            foreach (int x in new[] { -28,-8,14,29 })
                for (int z = -7; z <= 7; z++)
                    if (Math.Abs(z) > 2) Put<Building>("Wall",x,z);
            Line("III",[(-49,0),(32,0)],null,(-48,0));

            // Furnaces.
            Machine("PRF_FurnaceI",-44,4,"ExtractMetalFromSlag",0);
            Machine("PRF_FurnaceII",-38,4,"ExtractMetalFromSlag",0);
            Machine("PRF_FurnaceIII",-32,4,"ExtractMetalFromSlag",0);
            Machine("PRF_MetalRefinery",-45,-4,"PRF_RefinePlasteel",0);
            Machine("PRF_StoneWorks",-40,-5,"Make_StoneBlocksGranite",0);
            Machine("PRF_Recycler",-34,-5,"PRF_Destroy_Chunks",0);
            Heap(-37,-7,-35,-6,"ChunkSlagSteel");
            Heap(-42,-7,-41,-7,"ChunkGranite");
            Crate(-31,-7,"PRF_SteelCrate_II",22,"Steel");
            Pallet(-31,-4,"Steel");
            Set("AncientStorageCylinder",-41,7);
            Set("AncientBarrel",-35,7);
            Set("AncientBarrel",-35,6);
            Set("ToolCabinet",-30,7);
            Set("StandingLamp",-47,7);
            Set("StandingLamp",-47,-7);

            // Benches with S.A.L. machines.
            Station("TableMachining","PRF_OverclockedAutoAssembler","Make_Apparel_FlakVest",-24,5,true);
            Station("ElectricSmithy","PRF_AutoCrafter","Make_MeleeWeapon_Knife",-19,5,true);
            Station("FabricationBench","PRF_OverclockedAutoAssemblerII","Make_ComponentIndustrial",-13,5,true);
            Station("HandTailoringBench","PRF_AutoCrafterSimple","Make_Apparel_Tuque",-24,-5,false);
            Station("TableRoboticMachining","PRF_GodlyCrafter","Make_MeleeWeapon_Mace",-19,-5,false);
            Station("TableSculpting","PRF_TheArtMaster","Make_SculptureSmall",-14,-5,false);
            Set("AncientLockerBank",-25,7);
            Set("ToolCabinet",-22,7);
            Set("ToolCabinet",-16,7);
            foreach (var (x,goods) in new[] { (-26,"Cloth"),(-23,"Steel"),(-20,"ComponentIndustrial"),(-17,"Plasteel"),(-14,"WoodLog"),(-11,"BlocksMarble") }) Rack(x,-7,goods);

            // Assemblers and the power room.
            foreach (var (name,x) in new[] { ("PRF_TypeOneAssembler_I",-4),("PRF_TypeTwoAssembler_I",1),("PRF_TypeTwoAssembler_II",6),("PRF_TypeTwoAssembler_III",11) }) Sword(name,x,4,0);
            Machine("PRF_PartAssembler",-4,-4,"Make_ComponentIndustrial",0);
            Set("PRF_256k_Battery",1,-6);
            Set("PRF_64k_Battery",6,-6);
            Set("PRF_16k_Battery",9,-6);
            Set("PRF_4k_Battery",12,-6);
            Set("PRF_MiniDroneColumn",12,-3);
            Set("PRF_MiniHelper",10,-3);
            Set("PRF_FuelingMachine",8,-3);
            Set("AncientDisplayBank",1,-3,Rot4.South);
            Set("StandingLamp",-7,-7);

            // Food.
            Machine("PRF_SelfPrepper",16,4,null,0);
            Machine("PRF_SelfCookerII",21,4,null,0);
            Machine("PRF_SelfCookerIII",26,4,null,0);
            Station("ElectricStove","PRF_SALAutoCooker","CookMealSimple",18,-5,false);
            foreach (int x in new[] { 22,24,26 }) Machine("PRF_FermentingBarrel",x,-4,"BrewBeer_case",0);
            Crate(22,-7,"PRF_WoodCrate_II",11,"RawPotatoes");
            Crate(25,-7,"PRF_WoodCrate_II",8,"RawCorn");
            Rack(16,7,"RawRice");
            Rack(23,7,"MealFine");

            // Storage and the loading dock.
            Depot(33);
            foreach (var (index,x,z) in new[] { (0,41,6),(1,43,6),(2,45,6),(5,41,4),(6,43,4),(7,45,4) }) Stocked(index,x,z);
            Pallet(41,-7,"WoodLog");
            Pallet(44,-7,"BlocksGranite");
            Loaded(43,-4,"Steel","ComponentIndustrial");
            Set("Table2x2c",37,-7);
            Set("Stool",39,-7);
            Set("ToolCabinet",36,7);
            Set("AncientCrate",35,-7);
            Set("AncientCrate",35,-6);
            Set("StandingLamp",31,-7);
            Goods(-48,31,["ChunkSlagSteel","Steel","BlocksGranite","ComponentIndustrial","Plasteel","Apparel_Tuque"]);
        }

        /// <summary>An open industrial site. Quarry, furnaces, crane and sheds stand along a road.</summary>
        private void Yards()
        {
            Floor("Gravel",-49,-9,49,9);
            Floor("BrokenAsphalt",-49,-3,49,-1);
            Floor("Concrete",-28,1,-9,8);
            Floor("Concrete",6,2,27,8);
            Floor("Concrete",30,-8,49,8);
            Line("III",[(-49,0),(32,0)]);

            // The quarry.
            Machine("PRF_DeepQuarry_mkI",-47,4,null,0);
            Machine("PRF_DeepQuarry_mkII",-43,4,null,0);
            Machine("PRF_DeepQuarry_mkIII",-38,4,null,0);
            Machine("PRF_BillTypeMiner_I",-33,4,null,0);
            Heap(-48,-8,-42,-5,"ChunkGranite","ChunkSandstone","ChunkSlate","ChunkMarble");
            Heap(-41,-8,-38,-6,"ChunkSlagSteel");
            Set("AncientMachine",-35,-6);
            Set("PRF_MineShaft",-31,-6);
            Heap(-48,7,-34,8,"ChunkGranite","ChunkLimestone");

            // Furnaces under the open sky.
            Machine("PRF_FurnaceI",-25,5,"ExtractMetalFromSlag",0);
            Machine("PRF_FurnaceII",-19,5,"ExtractMetalFromSlag",0);
            Machine("PRF_FurnaceIII",-14,5,"ExtractMetalFromSlag",0);
            foreach (int x in new[] { -12,-10 }) Set("AncientGenerator",x,5);
            foreach (int z in new[] { 1,2,3,4 }) Set("AncientPipes",-9,z);
            Floor("Concrete",-28,-8,-9,-4);
            Set("PRF_StoneWorks",-27,-6);
            Set("PRF_Recycler",-23,-6);
            Set("PRF_MetalRefinery",-18,-6);
            Heap(-15,-7,-13,-5,"ChunkSlagSteel");
            foreach (var (x,z) in new[] { (-11,-6),(-10,-6),(-11,-7),(-10,-7),(-10,-5) }) Set("AncientBarrel",x,z);
            Rack(-25,-8,"BlocksGranite");
            Set("AncientBarrel",-21,-8);
            Set("AncientBarrel",-20,-8);

            // Containers, building materials and wagons.
            Set("AncientLargeContainer",-5,5);
            Set("AncientLargeContainer",-1,5);
            foreach (var (z,goods) in new[] { (7,"WoodLog"),(5,"BlocksGranite"),(3,"Steel") }) Pallet(3,z,goods);
            Set("AncientLargeContainer",-6,-6,Rot4.East);
            Set("AncientEquipmentBlocks",0,-7);
            Set("AncientGenerator",4,-6);
            Loaded(5,-3,"WoodLog","Steel");
            Set("RFE_WagonCaravan",9,-2,Rot4.East);
            Set("RFE_WagonCourier",13,-2,Rot4.East);

            // Two sheds that are open to the road.
            foreach (int x in Enumerable.Range(6,23)) Set("Wall",x,8);
            foreach (int z in new[] { 3,4,5,6,7 }) { Set("Wall",6,z); Set("Wall",28,z); }
            Station("TableMachining","PRF_OverclockedAutoAssembler","Make_Apparel_FlakVest",9,6,true);
            Station("ElectricSmithy","PRF_AutoCrafter","Make_MeleeWeapon_Knife",14,6,true);
            Station("TableSculpting","PRF_TheArtMachine","Make_SculptureSmall",19,6,true);
            Station("TableRoboticMachining","PRF_GodlyCrafter","Make_MeleeWeapon_Mace",25,6,true);
            Floor("Concrete",7,-8,27,-4);
            foreach (var (name,x) in new[] { ("PRF_TypeOneAssembler_I",10),("PRF_TypeTwoAssembler_I",15),("PRF_TypeTwoAssembler_II",20),("PRF_TypeTwoAssembler_III",25) })
            {
                Sword(name,x,-6,null);
                Crate(x,-4,"PRF_SteelCrate_I",0,"MeleeWeapon_LongSword");
                Output(assemblers[^1],x,-4);
            }
            foreach (int x in new[] { 7,12,17,22 }) Set("ToolCabinet",x,7);

            // Storage, fuel and the loading area.
            Depot(33);
            foreach (var (index,x,z) in new[] { (0,41,7),(1,43,7),(2,45,7),(3,47,7),(5,41,5),(6,43,5),(7,45,5),(8,47,5) }) Stocked(index,x,z);
            Set("AncientRustedTruck",44,-3,Rot4.West);
            foreach (int x in new[] { 37,39 })
            {
                Set("PodLauncher",x,-6);
                Set("TransportPod",x,-8);
            }
            Set("ChemfuelPoweredGenerator",47,-7);
            Set("ChemfuelPoweredGenerator",44,-7);
            Pallet(41,-8,"Steel");
            foreach (var (x,z) in new[] { (-36,-4),(-29,2),(-8,2),(4,-8),(29,-7),(37,3),(-29,-8) }) Set("PRF_IndustrialLamp",x,z);
            for (int x = -48; x < 49; x += 2) if (x is < -30 or > 29) Set("AncientConcreteBarrier",x,-9);
            Goods(-48,31,["ChunkGranite","ChunkSlagSteel","Steel","ChunkSandstone","BlocksGranite"]);
        }

        /// <summary>A single clean hall. A ring belt passes every machine and brings everything to the storage in the middle.</summary>
        private void Campus()
        {
            Floor("SterileTile",-49,-9,49,9);
            Floor("MetalTile",-46,-5,46,5);
            Floor("SterileTile",-43,-3,43,3);
            Floor("PRF_StripedTileLeft",-5,-3,5,3);
            Room(-48,-8,48,8,(0,8),(0,-8),(-48,0),(48,0));
            Line("III",[(-44,-4),(-44,3)]);
            Line("III",[(-44,4),(-1,4)]);
            var gate = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",0,4);
            Line("III",[(1,4),(43,4)]);
            Line("III",[(44,4),(44,-3)]);
            Line("III",[(44,-4),(1,-4)]);
            var exit = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",0,-4);
            Line("III",[(-1,-4),(-43,-4)]);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",0,3,Rot4.South);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",0,-3,Rot4.North);
            var core = Put<Store>("PRF_DigitalStorageUnit_I",0,0);
            Supply(core);
            foreach (int z in new[] { 2,-2 }) Put<Building_StorageUnitIOPort>("PRF_IOPort_I",0,z).BoundStorageUnit = core;
            Branch(gate,Rot4.South,DirectionPriority.VeryHigh,Goods("Manufactured","Chunks"));
            Branch(gate,Rot4.East,DirectionPriority.Low,Goods("Root"));
            Branch(exit,Rot4.North,DirectionPriority.VeryHigh,Goods("Manufactured","Chunks"));
            Branch(exit,Rot4.West,DirectionPriority.Low,Goods("Root"));
            Supply(Put<Store>("PRFCoolDSU",7,0));
            Put<Building>("PRF_ColdStorageUnit_I",-7,0);

            // Outside the ring at the top.
            Machine("PRF_FurnaceIII",-41,6,"ExtractMetalFromSlag",4);
            Machine("PRF_MetalRefinery",-36,6,"PRF_RefinePlasteel",4);
            Machine("PRF_PartAssembler",-31,6,"Make_ComponentIndustrial",4);
            foreach (var (name,x) in new[] { ("PRF_TypeOneAssembler_I",-25),("PRF_TypeTwoAssembler_I",-19),("PRF_TypeTwoAssembler_II",-13),("PRF_TypeTwoAssembler_III",-7) }) Sword(name,x,6,4);
            Machine("PRF_SelfCookerIII",6,6,null,4);
            Machine("PRF_SelfCookerII",11,6,null,4);
            Machine("PRF_SelfPrepper",16,5,null,4);
            foreach (int x in new[] { 20,22,24 }) Set("PRF_FermentingBarrel",x,6);
            Machine("PRF_MrTsArtMachine",28,5,null,4);
            Set("PRF_ResearchTerminal",33,6);
            Set("HiTechResearchBench",39,6);

            // Outside the ring at the bottom.
            Machine("PRF_StoneWorks",-41,-6,"Make_StoneBlocksGranite",-4);
            Machine("PRF_Recycler",-36,-6,"PRF_Destroy_Chunks",-4);
            int index = 0;
            foreach (int x in new[] { -32,-29,-26,-23,-20,-17,-14,-11 }) Stocked(index++,x,-7);
            foreach (int x in new[] { 5,7,9 }) Set("PRF_MiniDroneColumn",x,-6);
            foreach (int x in new[] { 11,13 }) Set("PRF_MiniHelper",x,-6);
            foreach (int x in new[] { 15,17 }) Set("PRF_DroneCultivator_III",x,-6);
            Set("PRF_256k_Battery",21,-7);
            Set("PRF_256k_Battery",26,-7);
            Set("PRF_64k_Battery",30,-7);
            Set("PRF_16k_Battery",33,-7);
            Set("PRF_16k_Battery",36,-7);
            foreach (int x in new[] { 39,40,41,42 }) Set("PRF_4k_Battery",x,-7);

            // Islands inside the ring, two benches back to back.
            foreach (var (upper,arm,made,lower,hand,other,x) in new[] {
                ("HandTailoringBench","PRF_AutoCrafterSimple","Make_Apparel_Tuque","ElectricSmithy","PRF_AutoCrafter","Make_MeleeWeapon_Knife",-38),
                ("TableMachining","PRF_OverclockedAutoAssembler","Make_Apparel_FlakVest","TableRoboticMachining","PRF_GodlyCrafter","Make_MeleeWeapon_Mace",-30),
                ("TableSculpting","PRF_TheArtMachine","Make_SculptureSmall","TableSculpting","PRF_TheArtMaster","Make_SculptureSmall",-22),
                ("ElectricStove","PRF_SALAutoCooker","CookMealSimple","TableMachining","PRF_OverclockedAutoAssemblerII","Make_Apparel_FlakVest",-14) })
            {
                Station(upper,arm,made,x,1,false);
                Station(lower,hand,other,x,-1,true);
                Rack(x - 1,0,"Steel");
            }
            Set("CommsConsole",14,0);
            Set("AncientDisplayBank",18,1,Rot4.South);
            Set("AncientSystemRack",21,0);
            Set("AncientSystemRack",23,0);
            Set("MultiAnalyzer",26,0);
            Set("PRF_RecipeDatabase",29,1);
            Set("PRF_RecipeDatabase",29,-1);
            Set("LongRangeMineralScanner",33,0);
            Set("GroundPenetratingScanner",38,0);
            foreach (var (x,z) in new[] { (-4,2),(4,2),(-4,-2),(4,-2),(-42,2),(-42,-2),(42,2),(42,-2),(-34,0),(-26,0),(-18,0),(11,2),(11,-2),(30,2),(30,-2),(2,7),(-2,7),(2,-7),(-2,-7) })
            {
                Set("PlantPot",x,z);
                Grow("Plant_Rose",Cell(x,z),1f);
            }
            foreach (var (x,z) in new[] { (-47,7),(47,7),(-47,-7),(47,-7),(18,-2),(36,2) }) Set("StandingLamp",x,z);
            Goods(-43,-2,["Steel","ComponentIndustrial","Plasteel","Apparel_Tuque"],4);
            Goods(2,43,["MealFine","ComponentIndustrial","Steel","MeleeWeapon_LongSword"],4);
            Goods(2,43,["Steel","ComponentSpacer","Cloth","BlocksGranite"],-4);
            Goods(-43,-2,["MealFine","Gold","ComponentIndustrial"],-4);
        }

        /// <summary>The storage of a zone at the end of its belt. The turntable stands at the given column.</summary>
        private void Depot(int x)
        {
            var hub = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",x,0);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",x,1,Rot4.North);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",x,-1,Rot4.South);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_III",x + 1,0,Rot4.East);
            var general = Put<Store>("PRF_DigitalStorageUnit_I",x + 4,0);
            var cool = Put<Store>("PRFCoolDSU",x,-4);
            var gear = Put<Building_ColdStorage>("PRF_ColdStorageUnit_I",x,4);
            gear.GetSettings.filter.SetAllowAll(null);
            Supply(general);
            Supply(cool);
            foreach (var (px,pz,unit) in new (int,int,ILinkableStorageParent)[] { (x,2,gear),(x,-2,cool),(x + 2,0,general) })
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",px,pz).BoundStorageUnit = unit;
            Branch(hub,Rot4.North,DirectionPriority.VeryHigh,Goods("Apparel","Weapons"));
            Branch(hub,Rot4.South,DirectionPriority.VeryHigh,Goods("Foods"));
            Branch(hub,Rot4.East,DirectionPriority.Low,Goods("Root"));
            var pusher = Put<Building_IOPusher>("PRF_IOPPusher_I",x + 6,0,Rot4.East);
            pusher.BoundStorageUnit = general;
            Line("III",[(x + 7,0),(x + 11,0)]);
            Crate(x + 12,0,"PRF_SteelCrate_II",31,"Steel","ComponentIndustrial","Plasteel");
        }

        /// <summary>Units accept goods only when they have power, so they are filled later.</summary>
        private void Supply(Store unit)
        {
            unit.GetStoreSettings().filter.SetAllowAll(null);
            depots.Add(unit);
        }

        private readonly List<Store> depots = [];

        private static void FillUp(Store unit)
        {
            foreach (var (name,stacks) in new[] { ("Steel",70),("ComponentIndustrial",25),("Plasteel",30),("Cloth",20),("MealFine",15) })
                for (int i = 0; i < stacks; i++)
                {
                    var item = ThingMaker.MakeThing(ThingDef.Named(name));
                    item.stackCount = item.def.stackLimit;
                    unit.HandleNewItem(item);
                }
        }

        /// <summary>A machine beside a belt. Its product leaves on the side of the belt, and a port brings materials.</summary>
        private Building Machine(string name,int x,int z,string recipe,int? line)
        {
            var machine = Put<Building>(name,x,z);
            var place = machine.OccupiedRect();
            int bottom = place.minZ - Origin.z, top = place.maxZ - Origin.z, side = place.minX - Origin.x - 1;
            if (machine is Building_ProgrammableAssembler maker)
            {
                var beside = Cell(side,z);
                if (beside.GetEdifice(Map) == null)
                {
                    var port = Connect(beside);
                    if (name.Contains("Cooker") || name.Contains("Prepper") || name.Contains("Barrel")) port.BoundStorageUnit = cold;
                }
                var bill = recipe == null ? machine.def.AllRecipes.FirstOrDefault() : machine.def.AllRecipes.FirstOrDefault(r => r.defName == recipe);
                if (bill != null) Bill(maker,bill.defName); else Report($"{name} has no recipe {recipe}");
                assemblers.Add(maker);
            }
            if (line is not { } belt) return machine;
            bool above = bottom > belt;
            int exit = above ? bottom - 1 : top + 1, last = above ? belt + 1 : belt - 1;
            if (machine.GetComp<CompOutputAdjustable>() != null)
                try { Output(machine,x,exit); }
                catch (InvalidOperationException e) { Report(e.Message); }
            var way = above ? Rot4.South : Rot4.North;
            for (int row = exit; above ? row >= last : row <= last; row += way.FacingCell.z) Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",x,row,way);
            return machine;
        }

        private void Sword(string name,int x,int z,int? line)
        {
            var recipe = DefDatabase<RecipeDef>.GetNamed("Make_MeleeWeapon_LongSword");
            var database = (Building_RecipeHolder)ThingMaker.MakeThing(ThingDef.Named("PRF_RecipeDatabase"));
            database.Recipes.Add(recipe);
            database.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(database,Cell(x - 2,z + 1),Map);
            consumers.Add(database);
            var machine = (Building_ProgrammableAssembler)Machine(name,x,z,null,line);
            machine.BillStack.Clear();
            Bill(machine,recipe.defName);
        }

        /// <summary>An ordinary bench with a S.A.L. machine at the place of the worker. The product goes on in the same direction.</summary>
        private void Station(string bench,string arm,string recipe,int x,int z,bool above)
        {
            var table = Put<Building_WorkTable>(bench,x,z,above ? Rot4.North : Rot4.South);
            var seat = table.InteractionCell - Origin;
            int way = above ? -1 : 1;
            var sal = Put<Building_AutoMachineTool>(arm,seat.x,seat.z,above ? Rot4.North : Rot4.South);
            Output(sal,seat.x,seat.z + way);
            Connect(Cell(seat.x - 1,seat.z));
            var def = table.def.AllRecipes.FirstOrDefault(r => r.defName == recipe) ?? table.def.AllRecipes.First(r => r.ProducedThingDef != null);
            Bill(table,def.defName);
            // The short belt ends in front of the next belt.
            for (int row = seat.z + way; Cell(seat.x,row).GetFirstThing<Building_BeltConveyor>(Map) == null && Math.Abs(row) < 5; row += way)
                Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",seat.x,row,above ? Rot4.South : Rot4.North);
        }

        private void Set(string name,int x,int z,Rot4? side = null)
        {
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            var taken = def == null ? null : GenAdj.OccupiedRect(Cell(x,z),side ?? Rot4.North,def.size).Cells.Select(c => c.GetEdifice(Map)).FirstOrDefault(b => b != null);
            if (def == null || taken != null) { Report($"No place for {name} at {x},{z}: {taken?.def.defName ?? "unknown name"}"); return; }
            Put<Building>(name,x,z,side,def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
        }

        /// <summary>A shelf of two cells. Each cell holds three stacks.</summary>
        private void Rack(int x,int z,string goods)
        {
            Set("Shelf",x,z);
            for (int i = 0; i < 6; i++) Item(goods,75,x + i / 3,z);
        }

        /// <summary>A wagon with one stack in every cell.</summary>
        private void Loaded(int x,int z,params string[] goods)
        {
            Set("RFE_WagonPlatform",x,z);
            for (int i = 0; i < 4; i++) Item(goods[i % goods.Length],75,x + i % 2,z + i / 2);
        }

        private void Pallet(int x,int z,string goods)
        {
            Floor("WoodPlankFloor",x,z,x + 1,z + 1);
            foreach (var cell in Rect(x,z,x + 1,z + 1)) Item(goods,75,cell.x - Origin.x,cell.z - Origin.z);
        }

        private void Heap(int x1,int z1,int x2,int z2,params string[] goods)
        {
            foreach (var cell in Rect(x1,z1,x2,z2))
                if (cell.GetEdifice(Map) == null && Rand.Chance(.85f)) Item(goods[Rand.Range(0,goods.Length)],1,cell.x - Origin.x,cell.z - Origin.z);
        }

        /// <summary>Loads a belt before the first picture.</summary>
        private void Goods(int from,int to,string[] goods,int z = 0)
        {
            var origin = shift;
            loads.Add(() =>
            {
                shift = origin;
                for (int x = from, i = 0; x <= to; x += 3, i++)
                    if (Cell(x,z).GetFirstThing<Building_BeltConveyor>(Map) is { } belt && belt.Carrying() == null) Item(goods[i % goods.Length],10,x,z);
                shift = IntVec3.Zero;
            });
        }

        private readonly List<Action> loads = [];
    }
}
