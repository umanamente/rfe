// The site's short version of the mod's assembler. The original also contains the bill window, skills of a hidden worker, groups and
// save data. Speed, fuel, power, the drawing of furnaces and drills and the placing of products are the mod's own.
using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Industry.Machines;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public class Building_ProgrammableAssembler : Building, IBillGiver
    {
        internal sealed class BillReport { internal Bill Bill; internal float WorkLeft; internal List<Thing> Selected; }
        private const int ProductionInterval = 10, SearchInterval = 60;
        protected readonly BillStack billStack = new();
        internal BillStack BillStack => billStack;
        internal BillReport DisplayOrder { get; private set; }
        internal bool DisplayPowered => GetComp<CompPowerTrader>()?.PowerOn != false && GetComp<CompRefuelable>()?.HasFuel != false;
        protected virtual float ProductionSpeedFactor => def.GetModExtension<Exposables.AssemblerDefModExtension>()?.workSpeedBaseFactor ?? 1;
        internal float EffectiveSpeed => ProductionSpeedFactor * (GetComp<CompPowerWorkSetting>()?.GetSpeedFactor() ?? 1);
        internal int Finished { get; private set; }
        internal Dictionary<ThingDef, int> Made { get; } = new();
        private readonly Dictionary<ThingDef, int> hopper = new();
        private readonly List<Thing> products = new();
        private int nextSearch;

        internal List<Thing> GetThingQueue() => products;
        internal bool AllowProductionThingQueue => products.Count < 100;
        internal bool DrawStatus => true;
        internal bool OutputToEntireStockpile => false;
        internal bool ObeysStorageFilters => false;
        internal IntVec3 OutputCell() => GetComp<CompOutputAdjustable>().CurrentCell;

        protected override void Tick()
        {
            base.Tick();
            if (DisplayOrder != null && DisplayPowered) GetComp<CompRefuelable>()?.Notify_UsedThisTick();
            if (!this.IsHashIntervalTick(ProductionInterval)) return;
            var furnace = GetComp<CompFurnaceDisplay>();
            var cooker = GetComp<CompCookerDisplay>();
            var grinder = GetComp<CompGrinderDisplay>();
            var screen = GetComp<CompAssemblerDisplay>();
            var model = GetComp<CompIndustrialDisplay>();
            if (products.Count > 0) Deliver(cooker);
            if (!DisplayPowered)
            {
                furnace?.PowerOff();
                grinder?.PowerOff();
                cooker?.Idle();
                return;
            }
            if (DisplayOrder != null)
            {
                if (furnace is { Running: false }) furnace.Resume();
                if ((DisplayOrder.WorkLeft -= ProductionInterval * EffectiveSpeed) > 0) return;
                var order = DisplayOrder;
                screen?.Complete(order.Bill.recipe);
                DisplayOrder = null;
                Finished++;
                bool empty = products.Count == 0;
                foreach (var thing in Products(order, model))
                {
                    products.Add(thing);
                    Made[thing.def] = Made.GetValueOrDefault(thing.def) + thing.stackCount;
                }
                model?.Finish(empty ? products.FirstOrDefault() : null);
                cooker?.Finish(order, empty ? products.FirstOrDefault() : null);
                Notify_BillEnded();
                nextSearch = 0;
            }
            else if (Find.TickManager.TicksGame < nextSearch) return;
            if (AllowProductionThingQueue && FindBill() is { } bill)
            {
                DisplayOrder = new() { Bill = bill, WorkLeft = bill.recipe.workAmount, Selected = bill.recipe.Needs.Select(n => ThingMaker.MakeThing(n.Def)).ToList() };
                Notify_BillStarted();
                furnace?.Begin(bill.recipe);
                cooker?.Begin(DisplayOrder);
                grinder?.Begin(DisplayOrder.WorkLeft);
                screen?.Begin(DisplayOrder.WorkLeft);
                model?.Begin(DisplayOrder);
                return;
            }
            nextSearch = Find.TickManager.TicksGame + SearchInterval;
            furnace?.Idle();
            cooker?.Idle();
            grinder?.Idle();
        }
        private List<Thing> Products(BillReport order, CompIndustrialDisplay model)
        {
            var recipe = order.Bill.recipe;
            var made = new List<Thing>();
            if (recipe.Gives.Def == null) return made;
            var product = ThingMaker.MakeThing(recipe.Gives.Def, recipe.Gives.Def.MadeFromStuff ? order.Selected.Find(t => t.def.IsStuff)?.def : null);
            if (model?.Model == IndustrialModel.Printer)
            {
                model.ProductOptions(order.Bill, out _, out var shape);
                product.overrideGraphicIndex = shape;
            }
            product.stackCount = recipe.Gives.Count;
            made.Add(product);
            foreach (var (extra, count) in recipe.Also)
            {
                made.Add(product = ThingMaker.MakeThing(extra));
                product.stackCount = count;
            }
            def.GetModExtension<ModExtension_ModifyProduct>()?.ProcessProducts(made, this, this);
            return made;
        }
        private void Deliver(CompCookerDisplay cooker)
        {
            var (product, cell) = (products[0], OutputCell());
            if (!PlaceThingUtility.CanPlaceAt(cell, Map, product) || !PlaceThingUtility.TryPlaceNear(product, cell, Map)) return;
            products.RemoveAt(0);
            cooker?.Delivered(product, cell);
        }
        private Bill FindBill() => billStack.Bills.Find(b => !b.suspended && Take(b.recipe.Needs));
        // Collects ingredients from the working area, also from belts.
        private bool Take((ThingDef Def, int Count)[] needs)
        {
            var cells = (GetComp<CompPowerWorkSetting>()?.GetRangeCells() ?? GenAdj.CellsAdjacent8Way(this)).ToList();
            foreach (var need in needs)
                foreach (var cell in cells)
                {
                    if (hopper.GetValueOrDefault(need.Def) >= need.Count) break;
                    var item = cell.GetFirst<Building_BeltConveyor>(Map)?.GetThingBy(t => t.def == need.Def) ?? cell.GetThingList(Map).FirstOrDefault(t => t.def == need.Def);
                    if (item == null) continue;
                    hopper[need.Def] = hopper.GetValueOrDefault(need.Def) + item.stackCount;
                    item.Destroy();
                }
            if (!needs.All(n => hopper.GetValueOrDefault(n.Def) >= n.Count)) return false;
            foreach (var need in needs) hopper[need.Def] -= need.Count;
            return true;
        }
        protected virtual void Notify_BillStarted() { }
        protected virtual void Notify_BillEnded() { }
        public virtual void EffectOnPlaceThing(Thing t) { }
        protected bool ForbidOnPlacing(Thing t) => false;
    }
    public class Building_SmartAssembler : Building_ProgrammableAssembler { }
    public class Building_SimpleAssembler : Building_ProgrammableAssembler { }
}
namespace ProjectRimFactory.SAL3.Things.Assemblers.Special
{
    /// <summary>Speed and experience as in the mod. A scene may let the machine learn faster.</summary>
    public class Building_Assembler_Learning : Building_SmartAssembler
    {
        internal readonly WorkSpeedFactorManager Experience = new();
        internal float Lessons = 1;
        private ModExtension_LearningAssembler Limits => def.GetModExtension<ModExtension_LearningAssembler>();
        private float Range => Limits.MaxSpeed - Limits.MinSpeed;
        internal float Progress => Mathf.Clamp01(Experience.GetFactorFor(DisplayOrder.Bill.recipe) / Range);
        protected override float ProductionSpeedFactor => Limits.MinSpeed + (DisplayOrder == null ? 0 : Experience.GetFactorFor(DisplayOrder.Bill.recipe));
        protected override void Tick()
        {
            base.Tick();
            if (DisplayOrder == null || !this.IsHashIntervalTick(60) || !DisplayPowered || Experience.GetFactorFor(DisplayOrder.Bill.recipe) >= Range) return;
            Experience.IncreaseWeight(DisplayOrder.Bill.recipe, .001f * Lessons * DisplayOrder.Bill.recipe.workSkillLearnFactor);
        }
    }
    public class ModExtension_LearningAssembler : DefModExtension { public float MinSpeed = .5f, MaxSpeed = float.PositiveInfinity; }
}
namespace ProjectRimFactory.SAL3.Exposables
{
    public class AssemblerDefModExtension : DefModExtension { public float workSpeedBaseFactor = 1; }
}
namespace ProjectRimFactory.Common
{
    public class BonusYieldList(float chance, (ThingDef Def, float Weight, int Count)[] bonuses)
    {
        internal Thing Get()
        {
            if (bonuses.Length == 0 || !Rand.Chance(chance)) return null;
            var bonus = bonuses.RandomElementByWeight(b => b.Weight);
            var thing = ThingMaker.MakeThing(bonus.Def);
            thing.stackCount = Math.Min(bonus.Count, bonus.Def.stackLimit);
            return thing;
        }
    }
    public class ModExtension_ModifyProduct : DefModExtension
    {
        public bool replaceOrigProduct;
        public BonusYieldList bonusYields;
        public bool ProcessProducts(List<Thing> products, IBillGiver giver, Thing maker)
        {
            if (bonusYields?.Get() is not { } bonus) return false;
            if (replaceOrigProduct) products.Clear();
            products.Add(bonus);
            return true;
        }
    }
}
namespace ProjectRimFactory.Industry.Drills
{
    internal static class DrillLights
    {
        internal static void Schedule(GlowGrid grid, CompDrillDisplay drill) => drill.UpdateLight(grid, Find.TickManager.TicksGame);
        internal static void Cancel(Map map, CompDrillDisplay drill) { }
    }
    internal sealed class DrillLightMesh
    {
        internal static bool Capture(GlowGrid grid, int handle, ref Color32[] light) => false;
        internal void Draw() { }
    }
}
namespace RimWorld
{
    public class Building_WorkTable : Building
    {
        internal int Finished;
        public readonly BillStack billStack = new();
        public BillStack BillStack => billStack;
        public bool CurrentlyUsableForBills() => GetComp<CompPowerTrader>()?.PowerOn != false && !this.IsBrokenDown();
    }
    public class CompProperties_FireOverlay : CompProperties { }
    public static class ThingDefOf { public static ThingDef MealSimple = new() { defName = "MealSimple" }, Steel = new() { defName = "Steel" }; public static ThingDef Plasteel => Web.Goods.Get("Plasteel"); }
    public enum FoodKind { Any, Meat, NonMeat }
    public static class FoodUtility { public static FoodKind GetFoodKind(ThingDef d) => FoodKind.Any; }
}
namespace Verse
{
    public static class Widgets { public static Texture GetIconFor(ThingDef d) => d.uiIcon; public static void DrawTextureFitted(Rect area, Texture picture, float scale, Material material) { } }
    public class Graphic_Collection : Graphic { protected Graphic[] subGraphics; }
    public class Graphic_MealVariants : Graphic_Collection { }
    public struct ColorInt(int r, int g, int b, int a)
    {
        public int r = r, g = g, b = b, a = a;
        public ColorInt(Color c) : this((int)(c.r * 255), (int)(c.g * 255), (int)(c.b * 255), (int)(c.a * 255)) { }
        public static ColorInt operator *(ColorInt c, float k) => new((int)(c.r * k), (int)(c.g * k), (int)(c.b * k), (int)(c.a * k));
        public static bool operator ==(ColorInt a, ColorInt b) => a.Equals(b);
        public static bool operator !=(ColorInt a, ColorInt b) => !a.Equals(b);
        public override readonly bool Equals(object o) => o is ColorInt c && (c.r, c.g, c.b, c.a) == (r, g, b, a);
        public override readonly int GetHashCode() => HashCode.Combine(r, g, b, a);
    }
}
