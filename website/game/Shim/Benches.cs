// What a S.A.L assembler finds in front of it. The machine itself, its display, range, power and output are the mod's own code.
// The short versions here only choose the first order that has its ingredients and take them from the working area.
using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace ProjectRimFactory.AutoMachineTool
{
    public abstract class SAL_TargetBench(Building_AutoMachineTool machine, Building bench) : IExposable
    {
        protected readonly Building_AutoMachineTool Machine = machine;
        private readonly Building bench = bench;
        internal bool HasReservation { get; private set; }
        internal static bool NeedsWorker(Thing bench) => bench.IsBrokenDown();
        public void Reserve() => HasReservation = bench is { Spawned: true } && !NeedsWorker(bench);
        public void Free() => HasReservation = false;
        public TargetInfo TargetInfo() => bench;
        public abstract bool Ready();
        public abstract bool TryStartWork(out float workAmount);
        public abstract void WorkDone(out List<Thing> products);
        public virtual void Reset(WorkingState state) { }
        public void CreateWorkingEffect(MapTickManager ticks) { }
        public void CleanupWorkingEffect(MapTickManager ticks) { }
        public void ExposeData() { }
    }
    public class SAL_TargetWorktable(Building_AutoMachineTool machine, IntVec3 cell, Map map, Rot4 rotation, Building_WorkTable table) : SAL_TargetBench(machine, table)
    {
        public Building_WorkTable my_workTable = table;
        private Bill bill;
        internal PickupWait PickupWait;
        internal SalStartIssue Issue { get; private set; }
        internal Bill WaitingBill { get; private set; }
        internal IngredientCount Missing => null;
        internal ThingDef ActiveProduct => bill?.recipe.ProducedThingDef;
        public override bool Ready() => my_workTable.CurrentlyUsableForBills() && my_workTable.billStack.AnyShouldDoNow;
        internal bool CanResumeBill() => bill != null;
        internal void UnbindForMove() { }
        public override bool TryStartWork(out float workAmount)
        {
            workAmount = 0;
            Issue = SalStartIssue.None;
            WaitingBill = null;
            foreach (var next in my_workTable.billStack.Bills)
            {
                if (next.suspended) continue;
                if (next.recipe.Skill > Machine.GetSkillLevel(next.recipe.workSkill)) { Issue = SalStartIssue.Skill; WaitingBill ??= next; continue; }
                if (!Take(next.recipe.Needs)) { Issue = SalStartIssue.Ingredients; WaitingBill ??= next; continue; }
                Issue = SalStartIssue.None;
                bill = next;
                workAmount = next.recipe.workAmount;
                return true;
            }
            return false;
        }
        private bool Take((ThingDef Def, int Count)[] needs)
        {
            var near = Machine.GetAllTargetCells().SelectMany(c => c.AllThingsInCellForUse(map, false)).Distinct().ToList();
            if (needs.Any(n => near.Where(t => t.def == n.Def).Sum(t => t.stackCount) < n.Count)) return false;
            foreach (var (def, count) in needs)
            {
                int left = count;
                foreach (var item in near.Where(t => t.def == def))
                {
                    if (left <= 0) break;
                    int n = Math.Min(left, item.stackCount);
                    left -= n;
                    item.SplitOff(n).Destroy();
                }
            }
            return true;
        }
        public override void WorkDone(out List<Thing> products)
        {
            var product = ThingMaker.MakeThing(bill.recipe.Gives.Def);
            product.stackCount = bill.recipe.Gives.Count;
            products = [product];
            my_workTable.Finished++;
            bill = null;
        }
        public override void Reset(WorkingState state) => bill = null;
    }
    public class SAL_TargetResearch(Building_AutoMachineTool machine, IntVec3 cell, Map map, Rot4 rotation, Building_ResearchBench bench) : SAL_TargetBench(machine, bench)
    {
        public override bool Ready() => true;
        public override bool TryStartWork(out float workAmount) { workAmount = 1000; return true; }
        public override void WorkDone(out List<Thing> products) => products = [];
    }
    /// <summary>A drill gives a piece of rock for each job.</summary>
    public class SAL_TargetDeepDrill(Building_AutoMachineTool machine, IntVec3 cell, Map map, Rot4 rotation, Building drill) : SAL_TargetBench(machine, drill)
    {
        internal static ThingDef Rock;
        public override bool Ready() => drill.GetComp<CompPowerTrader>()?.PowerOn != false;
        public override bool TryStartWork(out float workAmount) { workAmount = 1000; return true; }
        public override void WorkDone(out List<Thing> products) => products = [ThingMaker.MakeThing(Rock)];
    }
}
namespace ProjectRimFactory.Common
{
    public class ModExtension_Skills : DefModExtension
    {
        public class Level { public string def; public int levelInt; }
        public int BaseSkill;
        public List<Level> skills = new();
        public int? GetExtendedSkillLevel(SkillDef skill, Type machine) => skills.Find(s => s.def == skill?.defName)?.levelInt ?? BaseSkill;
    }
}
namespace RimWorld
{
    public class SkillDef : Def { }
    public class Building_ResearchBench : Building { }
    public class CompProperties_Facility : CompProperties { public CompProperties_Facility() => compClass = typeof(CompFacility); public int maxSimultaneous = 1; }
    public class CompProperties_AffectedByFacilities : CompProperties { public CompProperties_AffectedByFacilities() => compClass = typeof(CompAffectedByFacilities); }
    /// <summary>A scene links a facility to its bench itself.</summary>
    public class CompFacility : ThingComp
    {
        public event Action<CompFacility, Thing> OnLinkAdded, OnLinkRemoved;
        public List<Thing> LinkedBuildings { get; } = new();
        internal void Link(Thing bench) { LinkedBuildings.Add(bench); bench.TryGetComp<CompAffectedByFacilities>().LinkedFacilitiesListForReading.Add(parent); OnLinkAdded?.Invoke(this, bench); }
        internal void Unlink(Thing bench) { LinkedBuildings.Remove(bench); bench.TryGetComp<CompAffectedByFacilities>().LinkedFacilitiesListForReading.Remove(parent); OnLinkRemoved?.Invoke(this, bench); }
    }
    public class CompAffectedByFacilities : ThingComp { public List<Thing> LinkedFacilitiesListForReading { get; } = new(); }
    public static class SkillDefOf { public static readonly SkillDef Intellectual = new() { defName = "Intellectual" }; }
    public class JobDriver_Research(Verse.AI.Job job) : Verse.AI.JobDriver(job) { public SkillDef ActiveSkill => SkillDefOf.Intellectual; }
    public class CompDeepDrill : ThingComp { }
    public class Blueprint_Install : ThingWithComps { public Thing ThingToInstall => null; }
    public static class ThingUtility { public static IntVec3 InteractionCellWhenAt(ThingDef def, IntVec3 at, Rot4 rot, Map map) => IntVec3.Invalid; }
    public static class InstallBlueprintUtility { public static Thing ExistingBlueprintFor(Thing t) => null; }
}
namespace Verse.Sound { }
namespace Verse
{
    public enum RegionType { None }
    public class Room { }
    public static class RegionAndRoomQuery { public static Room GetRoom(Thing t, RegionType type) => null; }
}
