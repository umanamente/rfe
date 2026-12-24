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
using Verse.AI;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class PromoFactory
    {
        private readonly List<(Building_DeepQuarry Drill,int Due)> drills = [];
        private readonly List<Building_Storage> sinks = [];
        private readonly List<Building_ProgrammableAssembler> smelters = [];
        private readonly List<(Building_Storage Crate,string[] Goods)> pits = [];
        private readonly List<(Building_Storage Crate,string[] Goods,int Stacks)> stocks = [];
        private readonly List<(Pawn Miner,Building_WorkTable Shaft)> miners = [];
        private readonly List<(Pawn Miner,IntVec3 Home,IntVec3 Rock)> strikers = [];

        /// <summary>
        /// Two belts leave the shafts in the rock and collect from drills on both sides. Turntables then sort the goods
        /// into a main bus of four lanes: slag, metals, stone and mixed chunks. Branches reach the machines on both
        /// sides of the bus and pass the other lanes through tunnels. Metal returns to its lane in the same way.
        /// </summary>
        private void Mine()
        {
            const string table = "PRF_Conveyor_Splitter_I";
            const int slag = 28, metal = 26, stone = 24, mixed = 22, end = 35;
            var everything = Goods("Root");
            var stones = Goods("StoneChunks");
            var others = Goods("Root");
            others.SetAllow(DefDatabase<ThingCategoryDef>.GetNamed("StoneChunks"),false);

            int west = Lived ? -68 : -47;
            Line("III",[(west,31),(-10,31),(-10,29)]);
            Line("III",[(Lived ? -64 : -47,25),(-11,25),(-11,mixed),(-7,mixed)]);
            for (int x = -46; x <= -13; x += 3)
            {
                Dig("PRF_DeepQuarry_mkI",x,26,25);
                Dig("PRF_DeepQuarry_mkII",x,23,25);
            }
            for (int x = -45; x <= -13; x += 4) Dig("PRF_DeepQuarry_mkIII",x,33,31);
            string[] ores = ["Steel","Uranium","Gold","Steel","Jade","Silver","Steel","Plasteel","ComponentIndustrial"];
            for (int i = 0; i < 9; i++)
            {
                var plasma = Put<Building_ProgrammableAssembler>("PRF_BillTypeMiner_I",-45 + 4 * i,29);
                Output(plasma,-45 + 4 * i,31);
                var recipes = plasma.def.AllRecipes;
                var recipe = recipes.FirstOrDefault(r => r.ProducedThingDef?.defName == ores[i]) ?? recipes[i % recipes.Count];
                Bill(plasma,recipe.defName);
            }
            if (Lived) Shafts();

            // The first sorter sends slag to its lane, the second one divides metals and stone.
            var first = Put<Building_BeltSplitter>(table,-10,slag,Rot4.East);
            Line("III",[(-10,27),(-10,27)],Rot4.South);
            var second = Put<Building_BeltSplitter>(table,-10,metal,Rot4.East);
            Line("III",[(-10,25),(-10,stone),(-9,stone)]);
            Branch(first,Rot4.East,DirectionPriority.VeryHigh,Only("ChunkSlagSteel"));
            Branch(first,Rot4.South,DirectionPriority.Low,everything);
            Branch(second,Rot4.East,DirectionPriority.VeryHigh,others);
            Branch(second,Rot4.South,DirectionPriority.VeryHigh,stones);

            // North side: furnaces for slag, a refinery that needs chemfuel from the storage, and a crate for valuables.
            (int X,string Name,int Half)[] north = [(-4,"PRF_FurnaceI",2),(3,"PRF_FurnaceII",1),(9,"PRF_FurnaceIII",1),(15,"PRF_FurnaceII",1),(21,"PRF_FurnaceIII",1)];
            foreach (var (x,name,half) in north)
            {
                Line("I",[(x,29),(x,29)],Rot4.North);
                int output = x + half + 1;
                Smelt(name,x,30 + half,"ExtractMetalFromSlag",output,30);
                Line("I",[(output,30),(output,27)],(1,3));
            }
            Line("I",[(27,27),(27,30)],(0,2));
            Connect(Cell(25,32));
            Smelt("PRF_MetalRefinery",27,32,"PRF_RefinePlasteel",29,32);
            Hand(30,32,Rot4.East);
            Sink(31,32,"PRF_SteelCrate_II","Plasteel");
            Line("I",[(33,27),(33,29)],(0,2));
            Sink(33,30,"PRF_SteelCrate_II","Gold","Silver","Jade","Uranium");

            // Art machines stand between the furnaces and print from the stone and metal of the storage.
            foreach (var (x,recipe,material,from,length) in new[] { (6,"Make_SculptureSmall","BlocksSandstone",Cut + 7.5f,4.5f),
                (12,"Make_SculptureLarge","BlocksGranite",Cut + 7,7.5f),(18,"Make_SculptureGrand","Jade",Cut + 5,13f) })
            {
                if (!Lived) break;
                var printer = Put<Building_ProgrammableAssembler>("PRF_MrTsArtMachine",x,31);
                Output(printer,x + 1,30);
                Connect(Cell(x,30));
                Bill(printer,recipe);
                Order(printer,material,from,length);
            }

            // South side: masons and two furnaces. Arms put the products into crates.
            foreach (int x in new[] { -6,22 }) Mason(x,mixed);
            foreach (int x in new[] { 1,15 }) Mason(x,stone);
            foreach (var (x,name) in new[] { (8,"PRF_FurnaceII"),(29,"PRF_FurnaceIII") })
            {
                Line("I",[(x,21),(x,21)],Rot4.South);
                Smelt(name,x,19,"ExtractMetalFromSlag",x + 2,19);
                Hand(x + 3,19,Rot4.East);
                Sink(x + 4,19,"PRF_SteelCrate_II","Steel");
            }

            Lane(slag,-9,[.. north.Select(n => (n.X,Rot4.North,Only("ChunkSlagSteel")))]);
            Lane(metal,-9,(27,Rot4.North,Only("Steel")),(33,Rot4.North,Only("Gold","Silver","Jade","Uranium")));
            Lane(stone,-8,(1,Rot4.South,stones),(15,Rot4.South,stones));
            Lane(mixed,-6,(-6,Rot4.South,stones),(8,Rot4.South,Only("ChunkSlagSteel")),(22,Rot4.South,stones),(29,Rot4.South,Only("ChunkSlagSteel")));

            // A lane passes everything on that its machines cannot take, so it never stops.
            void Lane(int z,int from,params (int X,Rot4 Side,ThingFilter Goods)[] stops)
            {
                foreach (var (x,side,goods) in stops)
                {
                    if (from < x) Line("III",[(from,z),(x - 1,z)],Rot4.East);
                    from = x + 1;
                    var sorter = Put<Building_BeltSplitter>(table,x,z);
                    // A new turntable has an open exit to the north.
                    if (side != Rot4.North && sorter.OutputLinks.TryGetValue(Rot4.North,out var open)) open.Active = false;
                    Branch(sorter,side,DirectionPriority.VeryHigh,goods);
                    Branch(sorter,Rot4.East,DirectionPriority.Low,everything);
                }
                Line("III",[(from,z),(end,z)],Rot4.East);
                Sink(end + 1,z,"PRF_SteelCrate_II");
            }

            void Mason(int x,int lane)
            {
                int top = lane == mixed ? 20 : 19;
                if (lane == mixed) Line("I",[(x,21),(x,21)],Rot4.South); else Line("I",[(x,23),(x,20)],(0,2));
                mason = Smelt("PRF_StoneWorks",x,top - 1,"Make_StoneBlocksAny",x + 2,top - 1);
                Hand(x + 3,top - 1,Rot4.East);
                Sink(x + 4,top - 1,"PRF_WoodCrate_II","BlocksGranite","BlocksMarble","BlocksSlate","BlocksSandstone","BlocksLimestone");
            }

            Building_ProgrammableAssembler Smelt(string name,int x,int z,string recipe,int outputX,int outputZ)
            {
                var machine = Put<Building_ProgrammableAssembler>(name,x,z);
                Output(machine,outputX,outputZ);
                Bill(machine,recipe);
                smelters.Add(machine);
                return machine;
            }

            void Sink(int x,int z,string name,params string[] goods)
            {
                var crate = Crate(x,z,name,goods.Length > 0 ? 6 : 0,goods);
                if (goods.Length == 0) crate.settings.filter.SetAllowAll(null);
                // Drones would carry the goods on to the yard.
                crate.settings.Priority = StoragePriority.Critical;
                stocks.Add((crate,goods,goods.Length == 0 ? 0 : name.Contains("Wood") ? 3 : 12));
                sinks.Add(crate);
            }

            void Dig(string name,int x,int z,int belt)
            {
                var drill = Put<Building_DeepQuarry>(name,x,z);
                Output(drill,x,belt);
                drills.Add((drill,Rand.Range(0,900)));
            }
        }

        private void Hand(int x,int z,Rot4 heading)
        {
            var arm = Put<Arm>("PRF_SimplePuller_II",x,z,heading);
            arm.settings.filter.SetAllowAll(null);
            if (x < -50) arm.settings.filter.SetAllow(ThingDefOf.Plasteel,false);
            Work(arm,true);
        }

        /// <summary>Galleries in the rock west of the drills. Mine shafts face all four sides, other miners strike the walls, and arms load the belts from crates.</summary>
        private static readonly (int X1,int Z1,int X2,int Z2)[] Galleries =
            [(-73,30,-49,32),(-69,24,-49,26),(-63,26,-60,30),(-57,33,-55,34),(-67,33,-65,34),(-58,22,-56,23)];

        private bool Gallery(IntVec3 cell) => Lived && Galleries.Any(g => Rect(g.X1,g.Z1,g.X2,g.Z2).Contains(cell));

        private void Shafts()
        {
            foreach (var (x1,z1,x2,z2) in Galleries)
                foreach (var cell in Rect(x1,z1,x2,z2))
                {
                    Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed("Granite_Rough"));
                    if (cell.GetThingList(Map).Any(t => t.def.defName == "HiddenConduit")) continue;
                    var wire = ThingMaker.MakeThing(ThingDef.Named("HiddenConduit"));
                    wire.SetFactionDirect(Faction.OfPlayer);
                    GenSpawn.Spawn(wire,cell,Map);
                }
            Pit(-71,31,"ChunkSlagSteel","Steel","ChunkSlagSteel","Gold","ChunkSlagSteel","Jade");
            Hand(-69,31,Rot4.East);
            Pit(-67,25,"ChunkGranite","ChunkSlagSteel","ChunkSandstone","ChunkSlagSteel","ChunkSlate","ChunkSlagSteel");
            Hand(-65,25,Rot4.East);
            Pit(-62,28,"ChunkSlagSteel","Uranium","ChunkMarble","Silver");
            Hand(-62,30,Rot4.North);
            foreach (int x in new[] { -66,-59,-53 })
                foreach (int z in new[] { 24,26,30,32 })
                    if ((x,z) != (-53,32) && Cell(x,z).GetEdifice(Map) == null) Put<Building>("Column",x,z,null,ThingDefOf.WoodLog);
            foreach (var (x,z) in new[] { (-64,32),(-56,30),(-50,32),(-63,24),(-55,26),(-50,24),(-61,26) }) Set("TorchLamp",x,z);
            foreach (var (x,z) in new[] { (-57,32),(-58,24) }) Set("AncientBarrel",x,z);
            foreach (var (name,x,z) in new[] { ("ChunkGranite",-55,33),("Steel",-65,33),("Gold",-58,23),("ChunkSandstone",-58,30),("ChunkSlagSteel",-52,30),("ChunkGranite",-57,26) }) Lay(name,name.StartsWith("Chunk") ? 1 : 30,x,z);
            // The rock is there by the time of this step. A mine shaft needs three cells of plain rock.
            Later(() =>
            {
                // One shaft for each side. The miner stands in front of the entrance.
                Shaft("Ivan",-61,33,Rot4.North,"Sandstone");
                Shaft("Petr",-57,21,Rot4.South,"Limestone");
                Shaft("Lena",-64,28,Rot4.West,"Granite");
                Shaft("Rosa",-59,28,Rot4.East,"Marble");
                Strike("Olga",-66,34,IntVec3.North);
                Strike("Bruno",-56,34,IntVec3.North);
                Strike("Zina",-53,32,IntVec3.North);
                Strike("Anton",-55,26,IntVec3.North);
            });

            void Strike(string name,int x,int z,IntVec3 side)
            {
                IntVec3 home = Cell(x,z), rock = home + side;
                rock.GetEdifice(Map)?.Destroy();
                GenSpawn.Spawn(ThingDef.Named("Granite"),rock,Map);
                var miner = Person(name,x,z,WorkTypeDefOf.Mining);
                Dress(miner,"Apparel_Pants","Apparel_BasicShirt","Apparel_Jacket");
                strikers.Add((miner,home,rock));
            }

            void Shaft(string name,int x,int z,Rot4 side,string stone)
            {
                foreach (var cell in side.IsHorizontal ? Rect(x,z - 1,x,z + 1) : Rect(x - 1,z,x + 1,z))
                {
                    cell.GetEdifice(Map)?.Destroy();
                    GenSpawn.Spawn(ThingDef.Named("Granite"),cell,Map);
                }
                var def = ThingDef.Named("PRF_MineShaft");
                var allowed = GenConstruct.CanPlaceBlueprintAt(def,Cell(x,z),side,Map,stuffDef: ThingDef.Named("BlocksGranite"));
                if (!allowed.Accepted) Report($"Mine shaft at {x},{z}: {allowed.Reason}");
                var shaft = Put<Building_WorkTable>(def.defName,x,z,side,ThingDef.Named("BlocksGranite"));
                foreach (var cell in shaft.OccupiedRect())
                    if (cell.GetEdifice(Map) == null) throw new InvalidOperationException($"No rock behind the mine shaft at {x},{z}");
                Bill(shaft,"PRF_Excavate_" + stone);
                var home = shaft.InteractionCell - Origin;
                var miner = Person(name,home.x,home.z,WorkTypeDefOf.Mining);
                Dress(miner,"Apparel_Pants","Apparel_BasicShirt","Apparel_Jacket");
                miner.skills.GetSkill(SkillDefOf.Mining).Level = 12;
                miners.Add((miner,shaft));
            }

            void Pit(int x,int z,params string[] goods)
            {
                var crate = Crate(x,z,"PRF_SteelCrate_II",0);
                crate.settings.filter.SetAllowAll(null);
                crate.settings.Priority = StoragePriority.Critical;
                stocks.Add((crate,["Plasteel"],15 + x % 7));
                pits.Add((crate,goods));
            }
        }

        /// <summary>Keeps the mine and the bus busy: full crates in the shafts, room in the last crates, and fast machines.</summary>
        private void Smelting()
        {
            // Crates look used. The arms of the shafts leave plasteel alone.
            if (clock > Cut - 2 && ready.Add("stocks"))
                foreach (var (crate,goods,stacks) in stocks)
                    for (int held = crate.slotGroup.HeldThings.Count(); held < stacks; held++)
                    {
                        var stack = ThingMaker.MakeThing(ThingDef.Named(goods[held % goods.Length]));
                        stack.stackCount = stack.def.stackLimit;
                        Pack(crate,stack);
                    }
            // From here on only belts and arms change the crates in the picture.
            // The arms take what arrives in the crates. A steady small supply leaves gaps on the belts for the drills.
            for (int i = 0; i < pits.Count; i++)
            {
                var (crate,goods) = pits[i];
                int batch = (int)((clock + i * .37f) / (i == 1 ? 1.1f : 3));
                if (!ready.Add($"pit {i} {batch}") || crate.slotGroup.HeldThings.Count(t => t.def != ThingDefOf.Plasteel) > 4) continue;
                var stack = ThingMaker.MakeThing(ThingDef.Named(goods[batch % goods.Length]));
                stack.stackCount = Math.Min(20,stack.def.stackLimit);
                Pack(crate,stack);
            }
            // The crates at the end of the bus stay empty, because stones do not stack. The others only lose goods before their scene.
            foreach (var (crate,goods,stacks) in stocks)
            {
                if (!sinks.Contains(crate)) continue;
                if (goods.Length == 0) Leave(crate,0);
                else if (clock < Cut - 1) Leave(crate,stacks);
            }
            foreach (var machine in smelters)
            {
                var order = CurrentOrder.GetValue(machine);
                if (order == null) continue;
                var left = AccessTools.Field(order.GetType(),"WorkLeft");
                float total = (float)AccessTools.Field(order.GetType(),"WorkTotal").GetValue(order);
                left.SetValue(order,Mathf.Max(1,(float)left.GetValue(order) - total * stride / 110f));
            }
            if (clock < Cut - 4 || clock > Hall) return;
            foreach (var (miner,home,rock) in strikers)
            {
                if (rock.GetFirstMineable(Map) is not { } wall) continue;
                wall.HitPoints = wall.MaxHitPoints;
                if (miner.Position != home)
                {
                    miner.jobs.StopAll();
                    miner.Position = home;
                    miner.Notify_Teleported();
                }
                if (miner.CurJobDef == JobDefOf.Mine) continue;
                var strike = JobMaker.MakeJob(JobDefOf.Mine,wall);
                strike.ignoreDesignations = true;
                miner.jobs.StartJob(strike,JobCondition.InterruptForced);
            }
            // Everybody starts at another moment. After that they mine and carry the stones to the crates on their own.
            for (int i = 0; i < miners.Count; i++)
            {
                var (miner,shaft) = miners[i];
                // The first batches last until the camera has passed the shafts.
                if (clock < Cut + 5 + i && miner.jobs.curDriver is JobDriver_DoBill digging) digging.workLeft = Mathf.Max(digging.workLeft,200);
                bool first = clock > Cut - .7f - i * .6f && ready.Add("miner " + i);
                if (first)
                {
                    miner.jobs.StopAll();
                    miner.Position = shaft.InteractionCell;
                    miner.Notify_Teleported();
                }
                else if (!ready.Contains("miner " + i) || miner.CurJobDef is { } now && now != JobDefOf.Wait && now != JobDefOf.Wait_Wander && now != JobDefOf.GotoWander) continue;
                var job = ((WorkGiver_Scanner)DefDatabase<WorkGiverDef>.GetNamed("DoBillsPRF_MineShaft").Worker).JobOnThing(miner,shaft);
                if (job != null) miner.jobs.StartJob(job,JobCondition.InterruptForced);
                else if (first) Report($"{miner.LabelShort} finds no work at the mine shaft");
            }
        }

        private static readonly System.Reflection.PropertyInfo CurrentOrder = AccessTools.Property(typeof(Building_ProgrammableAssembler),"DisplayOrder");

        /// <summary>Drills need hours for one batch. The film shows the same batches at a shorter interval.</summary>
        private void Drill(int step)
        {
            for (int i = 0; i < drills.Count; i++)
            {
                var (drill,due) = drills[i];
                due -= step;
                if (due <= 0)
                {
                    due = Lived ? Rand.Range(900,1400) : Rand.Range(700,1100);
                    var cell = drill.GetComp<CompOutputAdjustable>().CurrentCell;
                    if (cell.GetFirstThing<Building_BeltConveyor>(Map)?.Carrying() == null)
                        AccessTools.Method(typeof(Building_DeepQuarry),"GenerateChunk").Invoke(drill,null);
                }
                drills[i] = (drill,due);
            }
        }

        private static ThingFilter Only(params string[] names)
        {
            var filter = new ThingFilter();
            foreach (string name in names) filter.SetAllow(ThingDef.Named(name),true);
            return filter;
        }

        private void Pack(Building_Storage crate,Thing item)
        {
            foreach (var cell in crate.OccupiedRect().Cells.OrderBy(c => c.GetItemCount(Map)))
                if (GenPlace.TryPlaceThing(item,cell,Map,ThingPlaceMode.Direct,extraValidator: null))
                {
                    if (item.Spawned) item.SetForbidden(false,false);
                    return;
                }
        }

        /// <summary>A crate that already holds the given number of stacks.</summary>
        private Building_Storage Crate(int x,int z,string name,int stacks,params string[] goods)
        {
            var crate = Put<Building_Storage>(name,x,z);
            crate.settings.filter.SetDisallowAll();
            foreach (string item in goods) crate.settings.filter.SetAllow(ThingDef.Named(item),true);
            crate.settings.Priority = StoragePriority.Important;
            for (int i = 0; i < stacks; i++)
            {
                var stack = ThingMaker.MakeThing(ThingDef.Named(goods[i % goods.Length]));
                stack.stackCount = stack.def.stackLimit;
                Pack(crate,stack);
            }
            return crate;
        }
    }
}
