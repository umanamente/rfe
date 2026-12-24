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
    /// <summary>Sketches of industrial zones. Every sketch takes 92 by 26 cells and has its own origin.</summary>
    private sealed partial class PromoFactory
    {
        internal bool Sketches { get; init; }

        private const int First = -60, Pitch = 26;
        private Action[] Drafts => [Homestead,Village];

        private void Sketch()
        {
            for (int i = 0; i < Drafts.Length; i++)
            {
                shift = new IntVec3(0,0,First - Pitch * i);
                foreach (var cell in Rect(-49,-13,49,12))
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
                if (belt.Position.z < Cell(0,First + 13).z) belt.Carrying()?.Destroy();
            // The people have begun to roof the houses.
            foreach (var cell in Map.AllCells)
                if (cell.z < Cell(0,First + 13).z)
                {
                    Map.areaManager.BuildRoof[cell] = false;
                    Map.roofGrid.SetRoof(cell,null);
                }
            foreach (var load in loads) load();
            for (int i = 0; i < 6; i++) { Advance(5); yield return 0; }
            for (int i = 0; i < Drafts.Length; i++)
                foreach (float x in new[] { -23.1f,23.1f })
                {
                    var view = (x,First - Pitch * i - .5f,13f);
                    foreach (int wait in stage.Settle(view)) yield return wait;
                    foreach (int wait in stage.Snap("zones",view,2)) yield return wait;
                }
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
            Snake((-49,0),(-36,0),(-36,5),(-22,5),(-22,-4),(-7,-4),(-7,3),(10,3),(10,-6),(21,-6),(21,1),(30,1));
            Depot(31,1);

            // The furnace room: soot, slag, fuel and a corner for the stoker.
            Machine("PRF_FurnaceI",-42,6,"ExtractMetalFromSlag",false);
            Machine("PRF_FurnaceII",-32,1,"ExtractMetalFromSlag",true);
            Machine("PRF_FurnaceIII",-33,9,"ExtractMetalFromSlag",false);
            Machine("PRF_Recycler",-39,-6,"PRF_Destroy_Chunks",true);
            Worn("PackedDirt",-45,-7,-30,10,.22f);
            Heap(-45,-7,-42,-5,"ChunkSlagSteel");
            Heap(-45,-4,-44,-3,"ChunkSlagSteel");
            foreach (var (x,z) in new[] { (-38,9),(-37,9),(-38,8),(-37,10),(-38,10) }) Item("WoodLog",75,x,z);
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
            Set("SculptureLarge",-15,-8);
            Set("SculptureSmall",-14,-10);
            Set("SculptureSmall",-16,-10);
            Item("BlocksMarble",60,-22,-10);
            Item("BlocksMarble",75,-21,-10);
            Set("Dresser",-28,-3,Rot4.East);
            Set("ToolCabinet",-23,-7,Rot4.East);
            Set("StandingLamp",-28,-5);
            Set("StandingLamp",-14,2);
            Item("Leather_Plain",60,-28,-6);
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
            Set("PRF_MiniHelper",-11,5);
            Set("PRF_MiniDroneColumn",-10,7);
            Set("Table1x2c",-10,2);
            Seat("Stool",-11,3,Rot4.East);
            Set("ToolCabinet",-11,-1,Rot4.East);
            Rack(0,11,"Steel");
            Pot(-12,1);
            Set("PRF_256k_Battery",-4,-11);
            Set("PRF_64k_Battery",2,-11);
            Set("PRF_16k_Battery",-4,-8);
            Set("PRF_4k_Battery",0,-7);
            Set("PRF_4k_Battery",1,-8);
            Set("ChemfuelPoweredGenerator",5,-8);
            Set("FirefoamPopper",4,-10);
            foreach (var (x,z) in new[] { (7,-11),(7,-10),(6,-11) }) Item("Chemfuel",75,x,z);
            Dirt(-12,-11,7,11,16,"Filth_OilSmear","Filth_MachineBits","Filth_Fuel");

            // The kitchen below and the dining room above.
            Machine("PRF_SelfCookerIII",14,-2,null,false);
            Machine("PRF_SelfCookerII",18,-10,null,true);
            Machine("PRF_SelfPrepper",12,-10,null,true);
            Set("PRF_FermentingBarrel",15,-11);
            Set("PRF_FermentingBarrel",9,-11);
            Set("PRF_FermentingBarrel",9,-10);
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
            foreach (var (name,x,z) in new[] { ("MealFine",14,4),("Beer",15,3),("MealSimple",15,5),("Beer",19,6) }) Item(name,3,x,z);
            Pot(22,7);
            Pot(9,7);
            Pot(22,2);
            Set("StandingLamp",12,1);
            Dirt(9,-11,20,7,7,"Filth_Trash","Filth_Dirt");

            // An office in the corner of the storage, crates as they came, and a garage.
            Set("PRF_ResearchTerminal",25,8,Rot4.South);
            Set("Bookcase",27,10,Rot4.South);
            Set("BookcaseSmall",24,10,Rot4.South);
            Carpet("Green",24,5,28,7);
            Seat("Armchair",25,6,Rot4.North);
            Pot(28,5);
            foreach (var (index,x,z) in new[] { (0,42,9),(1,40,9),(5,42,7),(2,43,4),(6,38,9),(7,40,6) }) Stocked(index,x,z);
            Crate(35,7,"PRF_WoodCrate_I",5,"Cloth");
            Pallet(34,-4,"WoodLog");
            Item("BlocksGranite",75,36,-3);
            Item("BlocksGranite",40,36,-4);
            Loaded(25,-1,"Steel","ComponentIndustrial");
            Worn("Concrete",24,-9,44,-5,.6f);
            Set("AncientRustedTruck",41,-6,Rot4.East);
            Set("AncientRustedEngineBlock",37,-7);
            Set("AncientWheel",38,-8);
            Set("AncientWheel",44,-9);
            Set("ToolCabinet",34,-9);
            Set("TableMachining",30,-8);
            Seat("Stool",30,-7,Rot4.South);
            Set("StandingLamp",24,-9);
            Set("StandingLamp",44,-2);
            Pot(24,3);
            Dirt(24,-9,44,-4,16,"Filth_OilSmear","Filth_MachineBits","Filth_Dirt","Filth_RubbleBuilding");

            // Gardens in the gaps around the building.
            Garden(-28,10,-15,12,"Plant_Daylily","Plant_Bush","Plant_Rose");
            Garden(9,9,22,12,"Plant_Rose","Plant_Daylily","Plant_Clivia");
            Garden(-46,-13,-30,-10,"Plant_Bush","Plant_Dandelion","Plant_Daylily");
            Set("AnimalBed",-13,-13);
            Set("Barricade",44,-12);
            Visit(("Lena",-40,2),("Oleg",-18,6),("Rita",-11,3),("Sam",13,5),("Tess",19,4),("Uma",26,6),("Vic",39,-4));
            Pet("Cat",-16,6);
            Pet("Husky",12,2);
        }

        /// <summary>
        /// A settlement of separate houses. The belt winds between them past gardens, a pond and a camp fire,
        /// and every house has its own material and craft.
        /// </summary>
        private void Village()
        {
            House(-46,-9,-37,8,"BlocksSlate","Concrete",(-37,3),(-41,-9));
            House(-32,-4,-22,11,"WoodLog","WoodPlankFloor",(-22,6),(-27,-4));
            House(-18,-12,-5,-7,"BlocksSandstone","TileSandstone",(-5,-10),(-12,-7));
            House(-1,-10,12,12,"Steel","MetalTile",(-1,1),(12,9),(5,-10));
            House(-1,-10,12,-3,"Steel","Concrete",(8,-3));
            House(15,-10,25,9,"BlocksMarble","TileMarble",(15,6),(20,9),(25,-6));
            House(29,-9,45,12,"BlocksGranite","PavedTile",(29,8),(37,-9),(45,5));

            // Paths join the doors.
            foreach (var (x1,z1,x2,z2) in new[] { (-36,3,-33,3),(-36,3,-36,-6),(-21,6,-19,6),(-19,0,-19,6),(-19,0,-2,1),(-12,-4,-11,0),(13,9,14,9),(13,6,14,9),(26,-6,28,-6),(26,-6,26,8),(26,8,28,8),(-46,-12,-33,-11),(-33,-12,-4,-13),(-4,-13,-4,-10) })
                Floor("FlagstoneSandstone",Math.Min(x1,x2),Math.Min(z1,z2),Math.Max(x1,x2),Math.Max(z1,z2));
            Snake((-49,-5),(-35,-5),(-35,2),(-20,2),(-20,-5),(-3,-5),(-3,5),(13,5),(13,-3),(27,-3),(27,2),(30,2));
            Depot(31,2);

            // The foundry.
            Machine("PRF_FurnaceI",-42,1,"ExtractMetalFromSlag",false);
            Set("ToolCabinet",-45,7);
            Heap(-45,-8,-43,-7,"ChunkSlagSteel");
            foreach (var (x,z) in new[] { (-39,6),(-38,6),(-38,7),(-39,7),(-40,7) }) Item("WoodLog",75,x,z);
            Set("AncientBarrel",-38,-8);
            Set("AncientBarrel",-39,-8);
            Set("TorchLamp",-45,5);
            Seat("Stool",-41,5,Rot4.South);
            Worn("PackedDirt",-45,-8,-38,7,.25f);
            Dirt(-45,-8,-38,7,12,"Filth_Ash","Filth_RubbleRock");

            // The smithy.
            Station("ElectricSmithy","PRF_AutoCrafter","Make_MeleeWeapon_Knife",-29,8,true);
            Machine("PRF_FurnaceII",-24,8,"ExtractMetalFromSlag",false);
            Station("TableMachining","PRF_OverclockedAutoAssembler","Make_Apparel_FlakVest",-25,-2,false);
            Rack(-31,-2,"Steel");
            Carpet("Red",-31,3,-29,5);
            Set("Bookcase",-30,10,Rot4.South);
            Set("SculptureSmall",-23,4);
            Pot(-31,1);
            Set("StandingLamp",-31,6);
            Dirt(-31,-3,-23,10,8,"Filth_MachineBits","Filth_Dirt");

            // The stone yard below, with a sculptor.
            Machine("PRF_StoneWorks",-16,-11,"Make_StoneBlocksGranite",true);
            Station("TableSculpting","PRF_TheArtMachine","Make_SculptureSmall",-8,-11,false);
            Set("SculptureSmall",-12,-11);
            Item("BlocksGranite",75,-13,-11);
            Heap(-26,-11,-21,-7,"ChunkGranite","ChunkSandstone","ChunkMarble");
            Dirt(-17,-11,-6,-8,7,"Filth_RubbleRock","Filth_Sand");

            // The square between the houses.
            Pond(-13,5,3.6f,2.6f);
            Set("Campfire",-8,-2);
            foreach (var (x,z,side) in new[] { (-9,-2,Rot4.East),(-7,-2,Rot4.West),(-8,-3,Rot4.North) }) Seat("Stool",x,z,side);
            Set("HorseshoesPin",-16,-2);
            Set("SculptureLarge",-7,3);
            Garden(-18,8,-5,12,"Plant_Rose","Plant_Daylily","Plant_Bush","Plant_Clivia");
            Garden(-18,-3,-14,-1,"Plant_Dandelion","Plant_Daylily");
            foreach (var (x,z) in new[] { (-17,3),(-5,9),(-34,9),(-34,-9),(-6,1),(14,12),(27,11),(26,-11),(-2,-12) }) Tree(x,z);
            Garden(-36,5,-33,11,"Plant_Bush","Plant_Daylily","Plant_Rose");
            Garden(13,-11,14,-5,"Plant_Rose","Plant_Daylily");
            Garden(-1,-13,12,-11,"Plant_Bush","Plant_Dandelion");
            Garden(26,-11,28,-7,"Plant_Bush","Plant_Daylily");

            // The assembly house and its power room.
            Sword("PRF_TypeTwoAssembler_I",3,9,false);
            Sword("PRF_TypeTwoAssembler_III",9,9,false);
            Sword("PRF_TypeOneAssembler_I",2,1,true);
            Sword("PRF_TypeTwoAssembler_II",8,0,true);
            Rack(0,11,"ComponentIndustrial");
            Set("PRF_MiniHelper",11,2);
            Set("PRF_MiniDroneColumn",5,-1);
            Pot(0,7);
            Set("PRF_256k_Battery",1,-9);
            Set("PRF_64k_Battery",6,-7);
            Set("PRF_16k_Battery",0,-5);
            Set("PRF_4k_Battery",4,-6);
            Set("WoodFiredGenerator",10,-9);
            Item("WoodLog",75,9,-6);
            Item("WoodLog",75,10,-6);
            Dirt(0,-9,11,11,11,"Filth_OilSmear","Filth_MachineBits");

            // The tavern.
            Machine("PRF_SelfCookerIII",18,1,null,false);
            Machine("PRF_SelfCookerII",23,1,null,false);
            Machine("PRF_SelfPrepper",20,-7,null,true);
            foreach (var (x,z) in new[] { (17,-9),(18,-9),(17,-8) }) Set("PRF_FermentingBarrel",x,z);
            Rack(22,-9,"RawBerries");
            Carpet("Blue",17,4,24,8);
            Set("Table2x2c",19,6);
            foreach (var (x,z,side) in new[] { (18,6,Rot4.East),(18,7,Rot4.East),(21,6,Rot4.West),(19,5,Rot4.North),(20,8,Rot4.South) }) Seat("DiningChair",x,z,side);
            Set("BilliardsTable",23,6);
            Item("Beer",5,19,7);
            Item("MealFine",2,20,6);
            Pot(16,8);
            Pot(24,-5);
            Dirt(16,-9,24,8,6,"Filth_Trash");

            // The storehouse.
            foreach (var (index,x,z) in new[] { (0,42,10),(1,40,10),(5,42,8),(2,43,5),(6,36,10),(7,34,9) }) Stocked(index,x,z);
            Pallet(35,-3,"WoodLog");
            Pallet(38,-7,"BlocksGranite");
            Loaded(42,-4,"Steel","Cloth");
            Rack(33,-8,"MedicineIndustrial");
            Set("Table1x2c",41,-8,Rot4.East);
            Seat("Stool",43,-8,Rot4.West);
            Set("StandingLamp",30,10);
            Set("StandingLamp",44,-1);
            Pot(30,-5);
            Set("SculptureSmall",37,5);
            Set("ToolCabinet",30,-8);
            Set("Dresser",44,7,Rot4.West);
            Dirt(30,-8,44,11,10,"Filth_Dirt","Filth_Trash","Filth_Sand");
            Set("AncientRustedJeep",43,-12,Rot4.East);
            Visit(("Lena",-40,4),("Oleg",-10,-3),("Rita",-7,-1),("Sam",18,5),("Tess",22,4),("Uma",4,3),("Vic",38,-4),("Will",-12,2));
            Pet("Cat",-23,1);
            Pet("Husky",-9,-1);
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
                    if ((i * 7 + i / 5) % 11 < 4 && Cell(path[i].X,path[i].Z).GetFirstItem(Map) == null) Item(goods[(i * 3 + i / 7) % goods.Length],10,path[i].X,path[i].Z);
            });
        }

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
                Dress(person,i % 3 == 0 ? ["Apparel_Pants","Apparel_BasicShirt",tops[i % 2],"Apparel_CowboyHat"] : ["Apparel_Pants",tops[i % tops.Length]]);
                foreach (var part in person.apparel.WornApparel)
                    part.SetColor(UnityEngine.Color.HSVToRGB(Rand.Element(.02f,.08f,.12f,.3f,.58f),Rand.Range(.25f,.6f),Rand.Range(.35f,.75f)));
            }
        });

        private void Pet(string kind,int x,int z) => Later(() =>
            GenSpawn.Spawn(PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),Faction.OfPlayer)),Cell(x,z),Map));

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

        private void Pond(int x,int z,float width,float height)
        {
            foreach (var cell in Rect(x - 6,z - 5,x + 6,z + 5))
            {
                float dx = (cell.x - Cell(x,0).x) / width, dz = (cell.z - Cell(0,z).z) / height;
                float shore = dx * dx + dz * dz + UnityEngine.Mathf.PerlinNoise(cell.x * .5f,cell.z * .5f) * .5f;
                if (cell.GetEdifice(Map) == null && shore < 1.4f) Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed(shore < .95f ? "WaterShallow" : "Sand"));
            }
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
            for (int i = 0; i < count; i++)
                FilthMaker.TryMakeFilth(Cell(Rand.RangeInclusive(x1,x2),Rand.RangeInclusive(z1,z2)),Map,ThingDef.Named(kinds[i % kinds.Length]));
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
            shift = ground;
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
                var bill = recipe == null ? machine.def.AllRecipes.FirstOrDefault() : machine.def.AllRecipes.FirstOrDefault(r => r.defName == recipe);
                if (bill != null) Bill(maker,bill.defName); else Report($"{name} has no recipe {recipe}");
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
        private void Feed(int x,int z,bool up)
        {
            for (int row = z, i = 0; i < 8 && Cell(x,row).GetFirstThing<Building_BeltConveyor>(Map) == null; row += up ? 1 : -1, i++)
                Put<Building_BeltConveyor>(Cell(x,row).GetEdifice(Map)?.def == ThingDefOf.Wall ? "PRF_Conveyor_Wall_I" : "PRF_Conveyor_Simple_II",x,row,up ? Rot4.North : Rot4.South);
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
            Feed(seat.x,seat.z + way,!above);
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
    }
}
