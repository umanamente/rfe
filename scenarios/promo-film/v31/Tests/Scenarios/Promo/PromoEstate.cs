using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>The lived-in base of the opening shot. It takes the place of the warehouse and the halls behind it.</summary>
    private sealed partial class PromoFactory
    {
        /// <summary>Only the opening shot shows this base. All other takes keep the straight halls.</summary>
        internal bool Lived { get; init; }

        private CellRect Grounds => Rect(9,-13,100,12);

        private void Estate()
        {
            foreach (var cell in Grounds)
            {
                Map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
                Map.areaManager.NoRoof[cell] = true;
            }
            shift = new IntVec3(55,0,0);
            Homestead();
            shift = IntVec3.Zero;
        }

        /// <summary>Puts people, loose goods and dirt in place. During the long wait before filming they would be cleaned up.</summary>
        private void Settle()
        {
            foreach (var cell in Grounds) cell.GetFirstThing<Building_BeltConveyor>(Map)?.Carrying()?.Destroy();
            foreach (var step in loads) step();
        }

        /// <summary>
        /// One rambling building that grew room by room. The main belt winds from the furnaces through the workshop,
        /// the assembly room and the kitchen to the storage.
        /// </summary>
        private void Homestead()
        {
            Floor("PackedDirt",-46,-3,-30,-1);
            House(-46,-8,-29,11,"BlocksGranite","Concrete",(-40,-8),(-46,4));
            House(-29,-11,-13,9,"WoodLog","WoodPlankFloor",(-29,-1),(-24,-11));
            House(-13,-12,8,12,"Steel","PavedTile",(-13,-9),(-13,8),(8,8),(2,12));
            House(-6,-12,8,-5,"Steel","Concrete",(-3,-5));
            House(8,-12,23,8,"BlocksSandstone","TileSandstone",(16,-12),(18,8),(8,-9));
            House(23,-10,45,11,"BlocksSlate","PavedTile",(23,-8),(45,-6),(36,11));
            House(23,4,29,11,"BlocksSlate","WoodPlankFloor",(29,8));
            Snake((-46,0),(-36,0),(-36,5),(-22,5),(-22,-4),(-7,-4),(-7,3),(10,3),(10,-6),(21,-6),(21,1),(30,1));
            Depot(31,1);

            // The furnace room: soot, slag, fuel and a corner for the stoker.
            Machine("PRF_FurnaceI",-42,6,"ExtractMetalFromSlag",false);
            Machine("PRF_FurnaceII",-32,1,"ExtractMetalFromSlag",true);
            Machine("PRF_FurnaceIII",-33,9,"PRF_MetalFromSlagBulk",false);
            Machine("PRF_Recycler",-39,-6,"PRF_Destroy_Chunks",true);
            Worn("PackedDirt",-45,-7,-30,10,.22f);
            Heap(-45,-7,-42,-5,"ChunkSlagSteel");
            Heap(-45,-4,-44,-3,"ChunkSlagSteel");
            foreach (var (x,z) in new[] { (-38,9),(-37,9),(-38,8),(-37,10),(-38,10) }) Lay("WoodLog",75,x,z);
            Crate(-32,-5,"PRF_SteelCrate_II",22,"Steel");
            Crate(-35,-7,"PRF_SteelCrate_I",7,"Plasteel");
            Set("ElectricSmelter",-34,-3,Rot4.South);
            foreach (var (x,z) in new[] { (-30,-7),(-30,-6),(-45,1),(-31,-7) }) Set("AncientBarrel",x,z);
            Seat("Stool",-44,2,Rot4.East);
            Seat("Stool",-38,6,Rot4.West);
            Set("TorchLamp",-45,10);
            Set("TorchLamp",-30,-2);
            Set("ToolCabinet",-41,10);
            Dirt(-45,-7,-30,10,18,"Filth_Ash","Filth_RubbleRock","Filth_Dirt");

            // The smithy and tailor's shop: wood, carpets and a place to sit.
            Station("ElectricSmithy","PRF_AutoCrafter","Make_MeleeWeapon_Knife",-26,8,true);
            Station("TableMachining","PRF_OverclockedAutoAssembler","Make_Apparel_FlakVest",-26,0,false);
            Station("HandTailoringBench","PRF_AutoCrafterSimple","Make_Apparel_Tuque",-17,1,true);
            Station("TableSculpting","PRF_TheArtMaster","Make_SculptureSmall",-19,-9,false);
            Carpet("Red",-20,4,-15,8);
            Set("Couch",-18,8,Rot4.South);
            Set("Table1x2c",-17,5,Rot4.East);
            Seat("Armchair",-20,6,Rot4.East);
            Set("TubeTelevision",-18,4,Rot4.North);
            Set("BookcaseSmall",-15,8,Rot4.South);
            Pot(-20,8);
            Pot(-14,-2);
            Rack(-28,-10,"Cloth");
            Rack(-28,-8,"WoolSheep");
            Machine("PRF_StoneWorks",-16,-8,"Make_StoneBlocksGranite",true);
            Set("SculptureLarge",-25,-9);
            Set("SculptureSmall",-14,-10);
            Set("SculptureSmall",-16,-10);
            Lay("BlocksMarble",60,-22,-10);
            Lay("BlocksMarble",75,-21,-10);
            Set("Dresser",-28,-3,Rot4.East);
            Set("ToolCabinet",-23,-7,Rot4.East);
            Order(Machine("PRF_MrTsArtMachine",-26,-3,"Make_SculptureLarge",null),"BlocksMarble",20,8);
            Set("StandingLamp",-28,-5);
            Set("StandingLamp",-14,2);
            Lay("Leather_Plain",60,-28,-6);
            Dirt(-28,-10,-14,8,9,"Filth_Trash","Filth_Dirt","Filth_MachineBits");

            // The assembly room and a cramped power room.
            Sword("PRF_TypeOneAssembler_I",-9,-9,true);
            Sword("PRF_TypeTwoAssembler_I",-2,8,false);
            Sword("PRF_TypeTwoAssembler_II",4,-1,true);
            Sword("PRF_TypeTwoAssembler_III",5,8,false);
            Machine("PRF_PartAssembler",-2,-2,"Make_ComponentIndustrial",true);
            Worn("Concrete",-12,-4,7,11,.18f);
            Floor("PRF_StripedTileLeft",-6,1,7,2);
            Rack(-12,10,"ComponentIndustrial");
            Rack(-9,10,"Plasteel");
            Set("PRF_MiniHelper",-12,5);
            Machine("PRF_MetalRefinery",-10,7,"PRF_RefinePlasteel",false);
            Order(Machine("PRF_MrTsArtMachine",-7,6,"Make_SculptureSmall",null),"WoodLog",27,6.5f);
            Set("PRF_MiniDroneColumn",-12,3);
            Set("Table1x2c",-9,1);
            Seat("Stool",-9,3,Rot4.South);
            Set("ToolCabinet",-11,-1,Rot4.East);
            Rack(0,11,"Steel");
            Pot(-12,1);
            foreach (var (name,x,z,charge,gain) in new[] { ("PRF_256k_Battery",-4,-11,.8f,.012f),("PRF_64k_Battery",2,-11,.5f,.02f),("PRF_16k_Battery",-4,-8,.2f,.035f),("PRF_4k_Battery",0,-7,1f,0),("PRF_4k_Battery",1,-8,.05f,.06f) })
            {
                Set(name,x,z);
                if (Cell(x,z).GetEdifice(Map)?.GetComp<CompPowerBattery>() is { } battery) batteries.Add((battery,charge,gain));
            }
            Set("ChemfuelPoweredGenerator",5,-8);
            Set("FirefoamPopper",4,-10);
            // The fueling machine stands with its hose to the generator, and the cans are within its reach.
            Set("PRF_FuelingMachine",4,-7,Rot4.East);
            foreach (var (x,z) in new[] { (4,-8),(3,-7),(3,-6) }) Lay("Chemfuel",75,x,z);
            foreach (var (x,z) in new[] { (7,-11),(7,-10),(6,-11) }) Lay("Chemfuel",75,x,z);
            Dirt(-12,-11,7,11,16,"Filth_OilSmear","Filth_MachineBits","Filth_Fuel");

            // The kitchen below and the dining room above.
            Machine("PRF_SelfCookerIII",14,-2,null,false);
            var cooker = Machine("PRF_SelfCookerII",18,-10,"CookMealSimple",null);
            Output(cooker,18,-8);
            var pantry = Crate(18,-8,"PRF_WoodCrate_I",0,"MealSimple");
            Later(() => Leave(pantry,2));
            Machine("PRF_SelfPrepper",12,-10,"Make_Wort",true);
            Machine("PRF_FermentingBarrel",15,-11,"BrewBeer_sixpack",null);
            Machine("PRF_FermentingBarrel",9,-11,"BrewBeer_sixpack",null);
            Machine("PRF_FermentingBarrel",9,-10,"BrewBeer_sixpack",null);
            Lay("Wort",75,10,-11);
            Floor("SterileTile",9,-5,20,-1);
            Floor("SterileTile",11,-11,22,-7);
            Crate(18,-3,"PRF_WoodCrate_I",9,"RawPotatoes");
            Rack(20,-11,"RawBerries");
            Carpet("Blue",12,2,19,7);
            foreach (int x in new[] { 11,12,13,15,16,17,18,19 }) if (Cell(x,0).GetEdifice(Map) == null) Put<Building>("Wall",x,0,null,ThingDef.Named("BlocksSandstone"));
            Set("Table2x4c",14,3);
            foreach (int z in new[] { 2,3,5 }) Seat("DiningChair",13,z,Rot4.East);
            foreach (int z in new[] { 3,4,5 }) Seat("DiningChair",16,z,Rot4.West);
            Set("PokerTable",19,5);
            Seat("DiningChair",18,5,Rot4.East);
            Seat("DiningChair",19,4,Rot4.North);
            Set("ChessTable",11,6);
            Seat("Stool",11,7,Rot4.South);
            Seat("Stool",11,5,Rot4.North);
            foreach (var (name,x,z) in new[] { ("MealFine",14,4),("Beer",15,3),("MealSimple",15,5),("Beer",19,6) }) Lay(name,3,x,z);
            Pot(22,7);
            Pot(9,7);
            Pot(22,2);
            Set("StandingLamp",12,1);
            Dirt(9,-11,20,7,7,"Filth_Trash","Filth_Dirt");

            // An office in the corner of the storage, crates as they came, and a garage.
            Set("PRF_ResearchTerminal",25,8,Rot4.South);
            Set("PRF_RecipeDatabase",28,9);
            // One free row above the machine is the way of the porters. Without it they step over the machine.
            muse = (Building_ProgrammableAssembler)Machine("PRF_MrTsArtMachine",33,-7,"Make_SculptureLarge",null);
            Order(muse,"Gold",Hall - 4,11.5f);
            Set("Bookcase",27,10,Rot4.South);
            Set("BookcaseSmall",24,10,Rot4.South);
            Carpet("Green",24,5,28,7);
            Seat("Armchair",25,6,Rot4.North);
            Pot(28,5);
            foreach (var (index,x,z) in new[] { (0,42,9),(1,40,9),(5,42,7),(2,43,4),(6,38,9),(7,40,6) }) Stocked(index,x,z);
            Crate(35,7,"PRF_WoodCrate_I",5,"Cloth");
            Pallet(34,-4,"WoodLog");
            Loaded(25,-1,"Steel","ComponentIndustrial");
            Worn("Concrete",24,-9,44,-5,.6f);
            Set("AncientRustedEngineBlock",25,-9);
            Set("AncientWheel",24,-8);
            Set("ToolCabinet",33,-9);
            Set("TableMachining",30,-8);
            Seat("Stool",30,-7,Rot4.South);
            Set("StandingLamp",24,-9);
            Pot(24,3);
            Dirt(24,-9,34,-4,12,"Filth_OilSmear","Filth_MachineBits","Filth_Dirt","Filth_RubbleBuilding");

            // Gardens in the gaps around the building.
            Garden(-28,10,-15,12,"Plant_Daylily","Plant_Bush","Plant_Rose");
            Garden(9,9,22,12,"Plant_Rose","Plant_Daylily","Plant_Clivia");
            Garden(-46,-13,-30,-10,"Plant_Bush","Plant_Dandelion","Plant_Daylily");
            foreach (var (x,z) in new[] { (-27,12),(-15,11),(21,11),(11,10),(-33,-12),(-44,-10),(-20,-13),(30,-12),(25,-12) }) Tree(x,z);
            Garden(24,-13,33,-11,"Plant_Bush","Plant_Dandelion","Plant_Daylily");
            Set("PRF_DroneCultivator_III",13,10);
            Set("PRF_DroneCultivator_II",-22,11);
            // Slag and stone for the furnaces and the mason.
            Later(() =>
            {
                Stock("ChunkSlagSteel",70);
                Stock("ChunkGranite",40);
                Stock("BlocksMarble",300);
                foreach (string food in new[] { "RawHops","Wort","RawRice","RawPotatoes","Meat_Cow" })
                    for (int i = 0; i < 8; i++)
                    {
                        var stack = ThingMaker.MakeThing(ThingDef.Named(food));
                        stack.stackCount = stack.def.stackLimit;
                        cold.HandleNewItem(stack);
                    }
                Stock("Cloth",1500);
                Stock("ComponentIndustrial",300);
            });
            Visit(("Lena",-37,3),("Oleg",-15,3),("Pia",-20,6),("Rita",-10,-1),("Otto",1,5),("Sam",13,5),("Will",13,3),("Nora",16,4),("Tess",19,4),("Uma",25,6),("Vic",37,4),("Yara",36,4));
            Pet("Cat",-16,6);
            Pet("Husky",12,2);
            LoadingYard();
        }

        /// <summary>A house of the given material. Belts and doors stay in its walls.</summary>
        private void House(int x1,int z1,int x2,int z2,string stuff,string floor,params (int X,int Z)[] doors)
        {
            Floor(floor,x1,z1,x2,z2);
            foreach (var cell in Rect(x1,z1,x2,z2).EdgeCells)
            {
                int x = cell.x - Origin.x, z = cell.z - Origin.z;
                bool door = doors.Contains((x,z));
                if (door) cell.GetEdifice(Map)?.Destroy();
                if (cell.GetEdifice(Map) == null) Put<Building>(door ? "Door" : "Wall",x,z,null,ThingDef.Named(stuff));
            }
        }

        /// <summary>A belt with turns. It enters rooms as a wall belt and is loaded before the first picture.</summary>
        private void Snake(params (int X,int Z)[] points)
        {
            var path = new List<(int X,int Z)>();
            for (int i = 1; i < points.Length; i++)
            {
                var (x,z) = points[i - 1];
                for (; (x,z) != points[i]; x += Math.Sign(points[i].X - x), z += Math.Sign(points[i].Z - z)) path.Add((x,z));
            }
            path.Add(points[^1]);
            Line("III",points,null,[.. path.Where(p => Cell(p.X,p.Z).GetEdifice(Map)?.def == ThingDefOf.Wall)]);
            string[] goods = ["ChunkSlagSteel","Steel","ComponentIndustrial","BlocksGranite","Plasteel","Apparel_Tuque","Cloth","MealFine"];
            Later(() =>
            {
                for (int i = 1; i < path.Count; i++)
                    if ((i * 7 + i / 5) % 11 < 1 && Cell(path[i].X,path[i].Z).GetFirstItem(Map) == null) Item(goods[(i * 3 + i / 7) % goods.Length],10,path[i].X,path[i].Z);
            });
        }

        private void Lay(string name,int count,int x,int z) => Later(() => Item(name,count,x,z));

        /// <summary>Repeats a step at the present origin just before the pictures.</summary>
        private void Later(Action step)
        {
            var origin = shift;
            loads.Add(() => { shift = origin; step(); shift = IntVec3.Zero; });
        }

        private readonly List<Action> loads = [];

        private void Visit(params (string Name,int X,int Z)[] people) => Later(() =>
        {
            string[] tops = ["Apparel_Duster","Apparel_Jacket","Apparel_CollarShirt","Apparel_BasicShirt"];
            for (int i = 0; i < people.Length; i++)
            {
                var (name,x,z) = people[i];
                var person = Person(name,x,z);
                guests.Add((person,person.Position));
                Dress(person,i % 3 == 0 ? ["Apparel_Pants","Apparel_BasicShirt",tops[i % 2],"Apparel_CowboyHat"] : ["Apparel_Pants",tops[i % tops.Length]]);
                foreach (var part in person.apparel.WornApparel)
                    part.SetColor(UnityEngine.Color.HSVToRGB(Rand.Element(.02f,.08f,.12f,.3f,.58f),Rand.Range(.25f,.6f),Rand.Range(.35f,.75f)));
            }
        });

        /// <summary>Each battery starts at its own level, so that all states of the display are visible. The gain is a share of the capacity per second.</summary>
        private readonly List<(CompPowerBattery Battery,float Charge,float Gain)> batteries = [];

        private void Charge()
        {
            foreach (var (battery,charge,gain) in batteries)
                battery.SetStoredEnergyPct(Mathf.Min(1,charge + gain * Mathf.Clamp(clock - PowerRoom,0,12)));
            Generate();
        }

        /// <summary>The power room comes into the picture.</summary>
        private const float PowerRoom = 26;

        /// <summary>The generator burns its fuel faster than usual, so that the fueling machine has work in every cycle. Its exhaust shows that it runs.</summary>
        private void Generate()
        {
            if (clock < PowerRoom - 8 || clock > Cut) return;
            var generator = Map.listerThings.ThingsOfDef(ThingDef.Named("ChemfuelPoweredGenerator")).FirstOrDefault();
            if (generator?.TryGetComp<CompRefuelable>() is not { } tank) return;
            if (FilmTick % 60 == 0 && tank.Fuel > tank.TargetFuelLevel - 1.5f) tank.ConsumeFuel(1);
            if (FilmTick % 16 == 0) FleckMaker.ThrowSmoke(generator.TrueCenter() + new Vector3(-.55f,0,.75f),Map,.55f);
        }

        private Building_IOPusher pusher;
        private Building_Storage exit;

        /// <summary>The wait before filming fills a crate, and the belt or machine in front of it would stand still.</summary>
        private static void Leave(Building_Storage crate,int stacks)
        {
            foreach (var item in crate.slotGroup.HeldThings.Skip(stacks).ToArray()) item.Destroy();
        }

        private readonly List<(Pawn Person,IntVec3 Home)> guests = [];

        /// <summary>People on chairs stay there. The others walk about near the place where they started.</summary>
        private void Mingle()
        {
            // Goods leave the storage only while the camera is near, because the last crate is small.
            if (pusher != null && clock > 35)
                foreach (string name in new[] { "ComponentIndustrial","Plasteel","Steel" }) pusher.GetStoreSettings().filter.SetAllow(ThingDef.Named(name),true);
            if (walkways == null) Pave();
            Watch();
            foreach (var (person,home) in guests)
            {
                if (OnDuty(person)) continue;
                var chair = home.GetEdifice(Map);
                bool sits = chair?.def.building?.isSittable == true;
                if (sits && person.Position != home)
                {
                    person.Position = home;
                    person.Notify_Teleported();
                }
                if (person.CurJobDef != JobDefOf.Goto && person.CurJobDef != JobDefOf.Wait)
                {
                    var goal = Surroundings(home).RandomElementWithFallback(home);
                    bool walks = !sits && Rand.Chance(.5f);
                    var job = walks ? JobMaker.MakeJob(JobDefOf.Goto,goal) : JobMaker.MakeJob(JobDefOf.Wait);
                    job.locomotionUrgency = LocomotionUrgency.Walk;
                    job.expiryInterval = sits ? 100000 : Rand.Range(90,240);
                    person.jobs.StartJob(job,JobCondition.InterruptForced);
                }
                if (sits) person.Rotation = chair.Rotation;
            }
        }

        private void Pet(string kind,int x,int z) => Later(() =>
        {
            var pet = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),Faction.OfPlayer));
            GenSpawn.Spawn(pet,Cell(x,z),Map);
            guests.Add((pet,pet.Position));
        });

        private void Seat(string name,int x,int z,Rot4 side) => Set(name,x,z,side);

        private void Pot(int x,int z)
        {
            Set("PlantPot",x,z);
            if (Cell(x,z).GetEdifice(Map)?.def.defName == "PlantPot" && Cell(x,z).GetPlant(Map) == null) Grow(Rand.Element("Plant_Rose","Plant_Daylily"),Cell(x,z),1f);
        }

        private void Tree(int x,int z)
        {
            Cell(x,z).GetPlant(Map)?.Destroy();
            if (Cell(x,z).GetEdifice(Map) == null) Grow(Rand.Element("Plant_TreeOak","Plant_TreePoplar","Plant_TreeBirch"),Cell(x,z),.9f);
        }

        private void Garden(int x1,int z1,int x2,int z2,params string[] plants)
        {
            foreach (var cell in Rect(x1,z1,x2,z2))
                if (cell.GetEdifice(Map) == null && cell.GetPlant(Map) == null && cell.GetTerrain(Map).fertility > .5f && Rand.Chance(.55f))
                    Grow(plants[Rand.Range(0,plants.Length)],cell,Rand.Range(.7f,1f));
        }

        /// <summary>Replaces some floor tiles, as if they had been repaired or had worn away.</summary>
        private void Worn(string floor,int x1,int z1,int x2,int z2,float share)
        {
            var terrain = DefDatabase<TerrainDef>.GetNamed(floor);
            foreach (var cell in Rect(x1,z1,x2,z2))
                if (cell.GetEdifice(Map)?.def != ThingDefOf.Wall && UnityEngine.Mathf.PerlinNoise(cell.x * .37f,cell.z * .37f) < share + .15f) Map.terrainGrid.SetTerrain(cell,terrain);
        }

        private void Carpet(string color,int x1,int z1,int x2,int z2)
        {
            var carpets = DefDatabase<TerrainDef>.AllDefs.Where(t => t.defName.StartsWith("Carpet")).ToArray();
            var carpet = carpets.FirstOrDefault(t => t.defName.Contains(color)) ?? carpets.First();
            foreach (var cell in Rect(x1,z1,x2,z2)) Map.terrainGrid.SetTerrain(cell,carpet);
        }

        private void Dirt(int x1,int z1,int x2,int z2,int count,params string[] kinds)
        {
            Later(() =>
            {
                for (int i = 0; i < count; i++)
                    FilthMaker.TryMakeFilth(Cell(Rand.RangeInclusive(x1,x2),Rand.RangeInclusive(z1,z2)),Map,ThingDef.Named(kinds[i % kinds.Length]));
            });
        }

        /// <summary>The storage of a zone at the end of its belt. The turntable stands at the given column.</summary>
        private void Depot(int x,int row)
        {
            var ground = shift;
            shift += new IntVec3(0,0,row);
            var hub = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",x,0);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",x,1,Rot4.North);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",x,-1,Rot4.South);
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_III",x + 1,0,Rot4.East);
            store = Put<Store>("PRF_DigitalStorageUnit_I",x + 4,0);
            cold = Put<Store>("PRFCoolDSU",x,-4);
            archive = Put<Building_ColdStorage>("PRF_ColdStorageUnit_I",x,4);
            archive.GetSettings.filter.SetAllowAll(null);
            foreach (var unit in new[] { store,cold }) unit.GetStoreSettings().filter.SetAllowAll(null);
            foreach (var (px,pz,unit) in new (int,int,ILinkableStorageParent)[] { (x,2,archive),(x,-2,cold),(x + 2,0,store) })
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",px,pz).BoundStorageUnit = unit;
            Branch(hub,Rot4.North,DirectionPriority.VeryHigh,Goods("Apparel","Weapons","Corpses"));
            Branch(hub,Rot4.South,DirectionPriority.VeryHigh,Goods("Foods"));
            Branch(hub,Rot4.East,DirectionPriority.Low,Goods("Root"));
            pusher = Put<Building_IOPusher>("PRF_IOPPusher_I",x + 6,0,Rot4.East);
            pusher.BoundStorageUnit = store;
            pusher.GetStoreSettings().filter.SetDisallowAll();
            Line("III",[(x + 7,0),(x + 11,0)]);
            exit = Crate(x + 12,0,"PRF_SteelCrate_II",31,"Steel","ComponentIndustrial","Plasteel");
            shift = ground;
        }

        /// <summary>A machine beside a belt. Its product leaves on the side of the belt, and a port brings materials.</summary>
        private Building Machine(string name,int x,int z,string recipe,bool? up)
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
                // Most of these machines import their recipes from ordinary benches.
                var bill = maker.Recipes.Concat(machine.def.AllRecipes).FirstOrDefault(r => recipe == null || r.defName == recipe);
                if (bill != null) Bill(maker,bill.defName);
                else Report($"{name} has no recipe {recipe}");
                assemblers.Add(maker);
            }
            if (up is not { } rising) return machine;
            int exit = rising ? top + 1 : bottom - 1;
            if (machine.GetComp<CompOutputAdjustable>() != null)
                try { Output(machine,x,exit); }
                catch (InvalidOperationException e) { Report(e.Message); }
            Feed(x,exit,rising);
            return machine;
        }

        /// <summary>A short belt that runs up or down until it meets another one.</summary>
        private void Feed(int x,int z,bool up,string tier = "II")
        {
            for (int row = z, i = 0; i < 12 && Cell(x,row).GetFirstThing<Building_BeltConveyor>(Map) == null; row += up ? 1 : -1, i++)
                Put<Building_BeltConveyor>(Cell(x,row).GetEdifice(Map)?.def == ThingDefOf.Wall ? "PRF_Conveyor_Wall_I" : "PRF_Conveyor_Simple_" + tier,x,row,up ? Rot4.North : Rot4.South);
        }

        private void Sword(string name,int x,int z,bool? up)
        {
            var recipe = DefDatabase<RecipeDef>.GetNamed("Make_MeleeWeapon_LongSword");
            var database = (Building_RecipeHolder)ThingMaker.MakeThing(ThingDef.Named("PRF_RecipeDatabase"));
            database.Recipes.Add(recipe);
            database.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(database,Cell(x - 2,z + 1),Map);
            consumers.Add(database);
            var machine = (Building_ProgrammableAssembler)Machine(name,x,z,null,up);
            machine.BillStack.Clear();
            Bill(machine,recipe.defName);
        }

        /// <summary>An ordinary bench with a S.A.L. machine at the place of the worker. The product goes on in the same direction.</summary>
        private void Station(string bench,string arm,string recipe,int x,int z,bool above,string tier = "II")
        {
            var table = Put<Building_WorkTable>(bench,x,z,above ? Rot4.North : Rot4.South);
            var seat = table.InteractionCell - Origin;
            int way = above ? -1 : 1;
            var sal = Put<Building_AutoMachineTool>(arm,seat.x,seat.z,above ? Rot4.North : Rot4.South);
            Output(sal,seat.x,seat.z + way);
            Connect(Cell(seat.x - 1,seat.z));
            var def = table.def.AllRecipes.FirstOrDefault(r => r.defName == recipe) ?? table.def.AllRecipes.First(r => r.ProducedThingDef != null);
            Bill(table,def.defName);
            Feed(seat.x,seat.z + way,!above,tier);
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
            for (int i = 0; i < 6; i++) Lay(goods,75,x + i / 3,z);
        }

        /// <summary>A wagon with one stack in every cell.</summary>
        private void Loaded(int x,int z,params string[] goods)
        {
            Set("RFE_WagonPlatform",x,z);
            for (int i = 0; i < 4; i++) Lay(goods[i % goods.Length],75,x + i % 2,z + i / 2);
        }

        private void Pallet(int x,int z,string goods)
        {
            Floor("WoodPlankFloor",x,z,x + 1,z + 1);
            foreach (var cell in Rect(x,z,x + 1,z + 1)) Lay(goods,75,cell.x - Origin.x,cell.z - Origin.z);
        }

        private void Heap(int x1,int z1,int x2,int z2,params string[] goods)
        {
            foreach (var cell in Rect(x1,z1,x2,z2))
                if (cell.GetEdifice(Map) == null && Rand.Chance(.85f)) Lay(goods[Rand.Range(0,goods.Length)],1,cell.x - Origin.x,cell.z - Origin.z);
        }
    }
}
