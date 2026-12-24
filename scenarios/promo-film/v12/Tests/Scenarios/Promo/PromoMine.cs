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
        private readonly List<(Building_DeepQuarry Drill,int Due)> drills = [];
        private Building_Storage outlet;

        /// <summary>
        /// Two collecting belts with drills on both sides join into one trunk. Turntables on the trunk feed furnaces on
        /// the north side and masons on the south side, then sort the metals into crates. The rest goes to storage.
        /// </summary>
        private void Mine()
        {
            const string table = "PRF_Conveyor_Splitter_I";
            Line("II",[(-47,25),(-9,25)]);
            Line("II",[(-47,31),(-10,31),(-10,26)]);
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

            int next = -8;
            var everything = Goods("Root");
            // Slag goes north to three kinds of furnaces, stone goes south to three masons.
            foreach (var (x,name,half) in new[] { (-4,"PRF_FurnaceI",2),(4,"PRF_FurnaceII",1),(12,"PRF_FurnaceIII",1) })
            {
                var junction = Station(x);
                Line("I",[(x,26),(x,28)]);
                var melter = Put<Building_ProgrammableAssembler>(name,x,29 + half);
                Output(melter,x + half + 1,29 + half);
                Bill(melter,"ExtractMetalFromSlag");
                Line("I",[(x + half + 1,29 + half),(x + half + 1,26)]);
                Line("I",[(x,24),(x,22)]);
                mason = Put<Building_ProgrammableAssembler>("PRF_StoneWorks",x,20);
                Output(mason,x + 2,20);
                Bill(mason,"Make_StoneBlocksAny");
                Line("I",[(x + 2,20),(x + 2,24)]);
                Branch(junction,Rot4.North,DirectionPriority.VeryHigh,Only("ChunkSlagSteel"));
                Branch(junction,Rot4.South,DirectionPriority.VeryHigh,Goods("StoneChunks"));
                Branch(junction,Rot4.East,DirectionPriority.Low,everything);
            }
            // Steel becomes plasteel. A port adds the chemfuel.
            var steel = Station(19);
            Line("I",[(19,26),(19,28)]);
            var refinery = Put<Building_ProgrammableAssembler>("PRF_MetalRefinery",19,30);
            Connect(Cell(17,30));
            Output(refinery,21,30);
            Bill(refinery,"PRF_RefinePlasteel");
            Line("I",[(21,30),(21,26)]);
            Crate(19,21,"PRF_SteelCrate_II",24,"BlocksGranite","BlocksMarble","BlocksSlate","BlocksSandstone","BlocksLimestone");
            Line("I",[(19,24),(19,23)]);
            Branch(steel,Rot4.North,DirectionPriority.VeryHigh,Only("Steel"));
            Branch(steel,Rot4.South,DirectionPriority.VeryHigh,Goods("StoneBlocks"));
            Branch(steel,Rot4.East,DirectionPriority.Low,everything);
            foreach (var (x,north,south) in new[] { (24,"Gold","Silver"),(28,"Uranium","Jade"),(32,"Plasteel","ComponentIndustrial") })
            {
                var sorter = Station(x);
                Line("I",[(x,26),(x,27)]);
                Crate(x,28,"PRF_SteelCrate_II",20,north);
                Line("I",[(x,24),(x,23)]);
                Crate(x,21,"PRF_WoodCrate_II",9,south);
                Branch(sorter,Rot4.North,DirectionPriority.VeryHigh,Only(north));
                Branch(sorter,Rot4.South,DirectionPriority.VeryHigh,Only(south));
                Branch(sorter,Rot4.East,DirectionPriority.Low,everything);
            }
            // The rest leaves the sorting line and enters the warehouse from above.
            if (Lived)
            {
                Line("III",[(33,25),(35,25),(35,17)]);
                outlet = Crate(35,15,"PRF_SteelCrate_II",0);
                outlet.settings.filter.SetAllowAll(null);
            }
            else Line("III",[(33,25),(35,25),(35,12),(18,12),(18,3)],null,(18,8));

            void Dig(string name,int x,int z,int belt)
            {
                var drill = Put<Building_DeepQuarry>(name,x,z);
                Output(drill,x,belt);
                drills.Add((drill,Rand.Range(0,900)));
            }

            Building_BeltSplitter Station(int x)
            {
                if (next < x) Line("III",[(next,25),(x - 1,25)]);
                next = x + 1;
                return Put<Building_BeltSplitter>(table,x,25);
            }
        }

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
