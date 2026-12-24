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
        private void Landscape()
        {
            Floor("Gravel",-51,20,-9,36);
            Floor("Concrete",-8,9,36,35);
            Floor("Concrete",-22,-8,75,9);
            Floor("Concrete",36,3,75,22);
            Floor("Concrete",10,-24,75,-8);
            Floor("PavedTile",-19,2,1,8);
            Floor("SterileTile",-1,-8,7,-2);
            Floor("PavedTile",11,-7,33,7);
            Floor("SterileTile",11,-7,15,-2);
            if (!Lived) Floor("PavedTile",39,6,69,19);
            if (!Lived) Floor("PavedTile",39,-20,69,-5);
            if (!Lived) Floor("SterileTile",16,-20,32,-12);
            Floor("PackedDirt",15,-43,71,-25);
            Floor("PackedDirt",-23,-25,13,-22);
            Floor("PackedDirt",-23,-22,-21,-9);
            Floor("PRF_StripedTileLeft",-19,-1,9,-1);
            Floor("PRF_StripedTileLeft",35,-1,69,-1);
            Floor("PavedTile",76,-4,94,-1);
            // The bed of the main bus.
            Floor("Concrete",37,18,37,34);
            Floor("MetalTile",-8,22,35,28);
            Floor("PRF_StripedTileLeft",-8,29,35,29);
            Floor("PRF_StripedTileLeft",-8,21,35,21);
            // A pond south of the pasture.
            foreach (var cell in Rect(-54,-42,-26,-17))
            {
                float x = (cell.x - Origin.x + 40) / 11f, z = (cell.z - Origin.z + 29) / 7f;
                float shore = x * x + z * z + Mathf.PerlinNoise(cell.x * .21f,cell.z * .21f) * .7f;
                string water = shore < .75f ? "WaterDeep" : shore < 1.2f ? "WaterShallow" : shore < 1.5f ? "Sand" : null;
                if (water != null) Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed(water));
            }
        }

        private void Fields()
        {
            Field("Plant_Corn",-19,-20,-12,-10);
            Field("Plant_Rice",-10,-20,8,-10);
            Field("Plant_Cotton",-19,-36,-10,-26);
            Field("Plant_Potato",-8,-36,0,-26);
            Field("Plant_Strawberry",2,-36,11,-26);

            Field("Plant_Haygrass",-21,12,-11,18);
            Map.areaManager.TryMakeNewAllowed(out var meadow);
            foreach (var cell in Rect(-23,6,-9,20)) meadow[cell] = true;
            Put<Building_DroneCultivator>("PRF_DroneCultivator_III",-13,11).DroneAllowedArea = meadow;
            Put<Building_DroneCultivator>("PRF_DroneCultivator_I",-18,11).DroneAllowedArea = meadow;
            Crate(-21,8,"PRF_WoodCrate_II",10,"Hay");
            Crate(-18,8,"PRF_WoodCrate_II",7,"Hay");
            Fence(-22,11,-10,19,(-15,11));

            foreach (int x in new[] { -9,-15,-18 })
            {
                var arm = Put<Arm>("PRF_GrowzonePuller_I",x,-9,Rot4.North);
                arm.settings.filter.SetAllowAll(null);
                arm.TakeSingleItems = false;
                AccessTools.Property(typeof(Arm),"ExtractionEnabled").SetValue(arm,true);
            }
            // Corn and rice also travel to the main belt.
            Line("I",[(-18,-8),(-18,-1)]);
            Line("I",[(-9,-8),(-9,-1)],(1,6));
            Crate(-15,-8,"PRF_WoodCrate_II",5,"RawCorn");

            // Drones carry harvests to the crates between the fields and to the chute of the kitchen.
            var chute = Put<Building_Storage>("PRF_ItemSlide",2,-9);
            chute.settings.filter.SetDisallowAll();
            chute.settings.filter.SetAllow(ThingDef.Named("RawRice"),true);
            chute.settings.Priority = StoragePriority.Critical;
            string[] crops = ["RawCorn","Cloth","RawRice","RawPotatoes","RawBerries"];
            int[] stacks = [11,7,13,9,6,12,8,5,10,7,9];
            int[] kinds = [0,1,0,1,2,3,2,3,2,4,4];
            for (int i = 0; i < 11; i++)
                Crate(-20 + 3 * i,-24,i % 3 == 1 ? "PRF_SteelCrate_II" : "PRF_WoodCrate_II",stacks[i],crops[kinds[i]]).settings.Priority = StoragePriority.Critical;

            Map.areaManager.TryMakeNewAllowed(out var north);
            Map.areaManager.TryMakeNewAllowed(out var south);
            foreach (var cell in Rect(-22,-25,12,-7)) north[cell] = true;
            foreach (var cell in Rect(-22,-38,13,-21)) south[cell] = true;
            foreach (var (x,name) in new[] { (-17,"PRF_DroneCultivator_III"),(-13,"PRF_DroneCultivator_II"),(-5,"PRF_DroneCultivator_III"),(4,"PRF_DroneCultivator_II"),(8,"PRF_DroneCultivator_III") })
                Put<Building_DroneCultivator>(name,x,-9).DroneAllowedArea = north;
            foreach (var (x,name) in new[] { (-17,"PRF_DroneCultivator_III"),(-12,"PRF_DroneCultivator_I"),(-5,"PRF_DroneCultivator_III"),(-1,"PRF_DroneCultivator_II"),(5,"PRF_DroneCultivator_III"),(9,"PRF_DroneCultivator_II") })
                Put<Building_DroneCultivator>(name,x,-25).DroneAllowedArea = south;
            foreach (var (x,area) in new[] { (-22,north),(13,south),(-22,south),(13,north) })
            {
                var helper = Put<Building_DroneStation>("PRF_MiniHelper",x,area == north ? -22 : -25);
                var reach = helper.GetComp<CompPowerWorkSetting>();
                reach.SupplyPowerForRange = reach.MaxPowerForRange;
                helper.DroneAllowedArea = area;
            }

            Fence(-20,-21,-11,-9,(-16,-21));
            Fence(-11,-21,9,-9,(0,-21));
            Fence(-20,-37,-9,-25,(-15,-25));
            Fence(-9,-37,1,-25,(-3,-25));
            Fence(1,-37,12,-25,(7,-25));

            void Field(string crop,int x1,int z1,int x2,int z2)
            {
                var plant = ThingDef.Named(crop);
                var zone = new Zone_Growing(Map.zoneManager);
                Map.zoneManager.RegisterZone(zone);
                zone.SetPlantDefToGrow(plant);
                Put<Building>("PRF_Sprinkler_I",(x1 + x2) / 2,(z1 + z2) / 2);
                foreach (var cell in Rect(x1,z1,x2,z2))
                {
                    Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed("SoilRich"));
                    if (cell.GetEdifice(Map) != null) continue;
                    zone.AddCell(cell);
                    Grow(crop,cell,Mathf.Clamp(.45f + (cell.x - Cell(x1,0).x) / 24f + Rand.Range(-.08f,.08f),.45f,1f)).sown = true;
                }
                fields.Add(zone);
            }
        }

        /// <summary>The quiet west of the pasture. The film starts here, before any machine is visible.</summary>
        private void Ranch()
        {
            // An open shelter with straw and beds for the animals.
            Floor("StrawMatting",-78,7,-72,11);
            foreach (var cell in Rect(-79,6,-71,12).EdgeCells)
            {
                int x = cell.x - Origin.x, z = cell.z - Origin.z;
                if (z > 6 || x is -79 or -78 or -72 or -71) Put<Building>("Wall",x,z,null,ThingDefOf.WoodLog);
            }
            foreach (int x in new[] { -77,-75,-73 }) Put<Building>("AnimalSleepingBox",x,10,null,ThingDefOf.WoodLog);
            foreach (var (x,z) in new[] { (-78,8),(-78,7),(-72,8),(-70,7),(-70,8),(-69,7),(-53,-3),(-52,-3) }) Item("Hay",200,x,z);

            // A watering place.
            foreach (var cell in Rect(-77,-11,-66,-3))
            {
                float x = (cell.x - Origin.x + 71.5f) / 4.2f, z = (cell.z - Origin.z + 7) / 2.8f;
                float shore = x * x + z * z + Mathf.PerlinNoise(cell.x * .4f,cell.z * .4f) * .5f;
                string ground = shore < .95f ? "WaterShallow" : shore < 1.5f ? "Mud" : null;
                if (ground != null) Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed(ground));
            }

            // The camp of the cowboy.
            Put<Building>("Campfire",-60,5);
            Put<Building>("Stool",-61,4,Rot4.East,ThingDefOf.WoodLog);
            Put<Building>("Stool",-59,4,Rot4.West,ThingDefOf.WoodLog);
            Put<Building>("HorseshoesPin",-65,-1,null,ThingDefOf.WoodLog);
            Item("WoodLog",40,-58,6);
            Item("WoodLog",75,-57,6);
            foreach (var (name,x,z) in new[] { ("ChunkGranite",-64,5),("ChunkSandstone",-63,6),("ChunkGranite",-54,6),("ChunkSandstone",-66,2),("ChunkGranite",-74,1),("ChunkSandstone",-58,-9) }) Item(name,1,x,z);
            foreach (var (name,x,z,radius) in new[] { ("Plant_Daylily",-63,-1,1.9f),("Plant_Daylily",-53,5,1.5f),("Plant_Dandelion",-57,-1,1.9f),("Plant_Bush",-65,6,1.5f),("Plant_Berry",-51,7,1.5f),("Plant_Daylily",-70,-2,1.9f),("Plant_Bush",-60,11,2.5f),("Plant_Dandelion",-68,3,2.5f) })
                foreach (var cell in GenRadial.RadialCellsAround(Cell(x,z),radius,true))
                    if (Rand.Chance(.6f) && cell.GetEdifice(Map) == null && cell.GetPlant(Map) == null && cell.GetFirstItem(Map) == null) Grow(name,cell,Rand.Range(.8f,1f));
        }

        /// <summary>An open yard for stone, slag and building materials. Hauling drones tidy it up.</summary>
        private void Yard()
        {
            foreach (var (x,z,name,goods,stacks) in new[] {
                (-6,10,"PRF_WoodCrate_II","BlocksGranite",14),(-2,10,"PRF_WoodCrate_II","BlocksSandstone",11),(2,10,"PRF_SteelCrate_II","Steel",46),(6,10,"PRF_SteelCrate_II","Steel",29),(10,10,"PRF_WoodCrate_II","WoodLog",15),(14,10,"PRF_WoodCrate_II","WoodLog",9),
                (-6,14,"PRF_WoodCrate_II","BlocksMarble",12),(-2,14,"PRF_WoodCrate_II","BlocksSlate",8),(2,14,"PRF_SteelCrate_II","Plasteel",19),(6,14,"PRF_SteelCrate_II","Uranium",13),(10,14,"PRF_SteelCrate_II","Silver",35),(14,14,"PRF_WoodCrate_II","Chemfuel",16) })
                if (!Taken(x,z)) Crate(x,z,name,stacks,goods);
            string[] chunks = ["ChunkGranite","ChunkSandstone","ChunkSlate","ChunkMarble","ChunkLimestone","ChunkSlagSteel"];
            Stockpile(StoragePriority.Normal,21,14,33,16,chunks);
            foreach (var cell in Rect(21,14,33,16))
                if (Rand.Chance(.6f)) Item(chunks[(cell.x - Cell(21,0).x) / 3 % chunks.Length],1,cell.x - Origin.x,cell.z - Origin.z);
            string[] loose = ["Steel","WoodLog","BlocksGranite","BlocksMarble","BlocksSandstone","BlocksSlate"];
            for (int x = -7; x < 17; x += 2) Item(loose[(x + 7) / 2 % loose.Length],40,x,x % 4 == 1 ? 12 : 13);
            foreach (var (x,z) in new[] { (0,13),(8,13),(16,13),(20,17) })
            {
                var reach = Put<Building_DroneStation>("PRF_MiniHelper",x,z).GetComp<CompPowerWorkSetting>();
                reach.SupplyPowerForRange = reach.MaxPowerForRange;
            }
            // A small pharmacy uses the free corner of the processing hall.
            var table = Put<Building_WorkTable>("DrugLab",0,7);
            var seat = table.InteractionCell - Origin;
            var sal = Put<Building_AutoMachineTool>("PRF_AutoCrafter",seat.x,seat.z);
            Output(sal,seat.x,seat.z - 1);
            Connect(Cell(seat.x - 1,seat.z));
            Bill(table,"Make_Penoxycyline");
            Crate(seat.x,seat.z - 2,"PRF_WoodCrate_II",4,"Penoxycyline");
        }

        /// <summary>The base of the opening shot has its own furniture.</summary>
        private bool Taken(int x,int z) => Lived && Grounds.ExpandedBy(2).Contains(Cell(x,z));

        private void Fence(int x1,int z1,int x2,int z2,params (int X,int Z)[] gates)
        {
            foreach (var cell in Rect(x1,z1,x2,z2).EdgeCells)
            {
                int x = cell.x - Origin.x, z = cell.z - Origin.z;
                if (cell.GetEdifice(Map) != null) continue;
                Put<Building>(gates.Contains((x,z)) ? "FenceGate" : "Fence",x,z,x == x1 || x == x2 ? Rot4.East : Rot4.North,ThingDefOf.WoodLog);
            }
        }

        /// <summary>Rocks, trees, lamps, signs and small things that make the land look lived in.</summary>
        private void Scenery()
        {
            foreach (var cell in Map.AllCells)
            {
                int x = cell.x - Origin.x, z = cell.z - Origin.z;
                // Mountains frame the mine from the north and the west.
                float ridge = Mathf.PerlinNoise(cell.x * .13f + 7,cell.z * .13f) * 6;
                bool hill = z > 34 + ridge && x < 8 + ridge * 2 && z < 60 || x < -51 - ridge && x > -70 + ridge && z is > 17 and < 60;
                hill &= Mathf.PerlinNoise(cell.x * .1f + 50,cell.z * .1f) < .66f;
                // The shafts lie in solid rock.
                if (Lived && z > 18 + ridge * .25f && z < 60 && x < -50 - ridge * .3f && x > -82 + ridge) hill = true;
                if (!hill || Gallery(cell) || cell.GetEdifice(Map) != null) continue;
                Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed("Granite_Rough"));
                string rock = Mathf.PerlinNoise(cell.x * .33f,cell.z * .33f + 40) is var vein && vein > .74f ? "MineableSteel"
                    : vein < .2f ? "MineableGold" : Mathf.PerlinNoise(cell.x * .3f + 90,cell.z * .3f) > .76f ? "MineableUranium" : "Granite";
                GenSpawn.Spawn(ThingDef.Named(rock),cell,Map);
            }
            for (int x = -49; x < -10; x += 2)
                if (Rand.Chance(.6f)) Drop(Rand.Element("ChunkGranite","ChunkSandstone","ChunkSlagSteel"),x,Rand.Element(21,22,35));

            foreach (var (name,x,z) in new[] { ("SolarGenerator",79,2),("SolarGenerator",79,7),("SolarGenerator",79,12),("SolarGenerator",79,17),
                ("SolarGenerator",84,2),("SolarGenerator",84,7),("SolarGenerator",84,12),("SolarGenerator",84,17) }) if (!Taken(x,z)) Put<Building>(name,x,z);
            if (!Lived) Put<Building>("WindTurbine",82,-10);
            Put<Building>("WindTurbine",82,-18);
            // A small square with the memorials of the mod and a place to rest.
            Floor("FlagstoneGranite",38,24,70,34);
            foreach (var (name,x,z) in new[] { ("RFE_SteleAncientConveyor",42,28),("RFE_StelePegasusWing",54,29),("RFE_SteleSplitter",65,28) }) Put<Building>(name,x,z,null,ThingDefOf.WoodLog is var wood && ThingDef.Named(name).stuffCategories.Contains(StuffCategoryDefOf.Woody) ? wood : ThingDef.Named("BlocksMarble"));
            foreach (int x in new[] { 40,48,60,68 })
            {
                foreach (int z in new[] { 25,33 })
                {
                    Place("PlantPot",x,z);
                    Grow("Plant_Rose",Cell(x,z),1f);
                }
            }
            foreach (var (x,z) in new[] { (48,29),(60,29) })
            {
                Place("Table2x2c",x,z);
                Place("DiningChair",x - 1,z,Rot4.East);
                Place("DiningChair",x + 2,z,Rot4.West);
            }
            foreach (var (x,z) in new[] { (-21,8),(-8,9),(8,9),(36,9),(36,-9),(72,3),(72,-6),(9,-10),(14,-24),(35,-24),(48,-24),(72,-24),(-8,17),(6,17),(16,17),(35,17),(-8,34),(8,34),(23,33),(34,33),(37,23),(71,23) })
                Place("PRF_IndustrialLamp",x,z);
            // Fuel, tools and scrap between the furnaces.
            foreach (var (name,x,z) in new[] { ("AncientBarrel",0,30),("AncientBarrel",0,31),("TorchLamp",7,30),("ToolCabinet",6,33),("AncientBarrel",13,32),("TorchLamp",18,30),("ToolCabinet",18,33),("AncientBarrel",19,31),
                ("TorchLamp",-8,30),("Column",-3,17),("AncientBarrel",7,17),("ToolCabinet",19,17),("PRF_MiniHelper",13,17),("PRF_FirefoamPopper",24,30) }) if (Lived && DefDatabase<ThingDef>.GetNamedSilentFail(name) != null) Place(name,x,z);
            if (Lived)
            {
                foreach (var (name,x,z) in new[] { ("WoodLog",0,33),("WoodLog",0,34),("WoodLog",1,34),("Steel",12,30),("Steel",12,31),("ChunkSlagSteel",6,31),("ChunkSlagSteel",19,34),("ChunkSlagSteel",24,34),("ChunkGranite",-8,18),("ChunkSandstone",-8,19),("BlocksGranite",20,20),("BlocksGranite",20,18) })
                    Lay(name,name.StartsWith("Chunk") ? 1 : 60,x,z);
                Visit(("Erik",12,33),("Zoe",20,33),("Max",6,17));
            }
            foreach (var (name,x,z) in new[] { ("PRF_IconGears",40,4),("PRF_IconGears",58,4),("PRF_IconGears",48,-3),("PRF_IconResearch",24,-10),("PRF_IconFire",-4,35),("PRF_IconFire",3,33),("PRF_IconFire",9,33),("PRF_IconFire",15,33),("PRF_IconFire",21,33),
                ("PRF_IconPower",77,-2),("PRF_IconDanger",-10,22),("PRF_IconCold",12,-9),("PRF_IconClothes",12,9),("PRF_FloorInput",9,2),("PRF_FloorOutput",36,2) }) Place(name,x,z);
            // Building materials wait beside the site.
            foreach (var (name,x,z) in new[] { ("WoodLog",18,-28),("WoodLog",19,-28),("WoodLog",18,-29),("BlocksGranite",18,-32),("BlocksGranite",19,-32),("BlocksGranite",19,-33),("Steel",18,-36),("Steel",19,-36),("ComponentIndustrial",18,-38),
                ("WoodLog",19,-29),("BlocksGranite",18,-33),("Steel",18,-37),("Steel",19,-37),("WoodLog",24,-25),("WoodLog",25,-25),("BlocksGranite",42,-25),("BlocksGranite",43,-25),("BlocksMarble",44,-25),("Steel",60,-25),("Steel",61,-25) })
                Item(name,75,x,z);
            Yard();
            foreach (var (x,z) in new[] { (17,-26),(21,-41),(47,-42),(69,-41) }) Place("Barricade",x,z);

            // Grass and trees take what is left. Trees keep their distance from machines and pastures.
            string[] trees = ["Plant_TreeOak","Plant_TreeOak","Plant_TreeBirch","Plant_TreePoplar"];
            foreach (var cell in Map.AllCells)
            {
                var ground = cell.GetTerrain(Map);
                if (ground.defName == "Gravel" || ground.fertility < .5f || cell.GetEdifice(Map) != null || cell.GetPlant(Map) != null || cell.GetFirstItem(Map) != null || Map.zoneManager.ZoneAt(cell) != null) continue;
                bool open = !Rect(-81,-16,-23,17).Contains(cell) && !Rect(-54,19,-8,37).Contains(cell) && !Rect(-23,-38,76,36).ExpandedBy(1).Contains(cell);
                float wood = Mathf.PerlinNoise(cell.x * .08f,cell.z * .08f + 20);
                if (open && Rand.Chance(wood > .5f ? .2f : .05f)) Grow(trees[Rand.Range(0,trees.Length)],cell,Rand.Range(.6f,1f));
                else if (open && Rand.Chance(.07f)) Grow(Rand.Element("Plant_Bush","Plant_Brambles","Plant_Berry"),cell,Rand.Range(.6f,1f));
                else Grow(Rand.Chance(.04f) ? "Plant_Dandelion" : Rand.Chance(.2f) ? "Plant_TallGrass" : "Plant_Grass",cell,Rand.Range(.7f,1f));
            }
            foreach (var (x,z) in new[] { (-52,-13),(-26,12),(-25,-12),(-62,5),(-68,-11),(-66,-10),(-69,9),(-78,-3),(-55,11),(-60,-12) }) Shade(x,z);

            void Shade(int x,int z)
            {
                Cell(x,z).GetPlant(Map)?.Destroy();
                if (Cell(x,z).GetEdifice(Map) == null) Grow("Plant_TreeOak",Cell(x,z),.95f);
            }

            void Place(string name,int x,int z,Rot4? side = null)
            {
                var def = ThingDef.Named(name);
                if (Taken(x,z)) return;
                if (GenAdj.OccupiedRect(Cell(x,z),side ?? Rot4.North,def.size).Cells.Any(c => c.GetEdifice(Map) != null)) return;
                Put<Building>(name,x,z,side,def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            }

            void Drop(string name,int x,int z)
            {
                if (Cell(x,z).GetEdifice(Map) == null && Cell(x,z).GetFirstItem(Map) == null) Item(name,1,x,z);
            }
        }
    }
}
