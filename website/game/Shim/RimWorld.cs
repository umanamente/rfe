using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorld.Planet { public class Dummy { } }

namespace RimWorld
{
    public class Faction { public static readonly Faction OfPlayer = new(); public Ideos ideos; public void Notify_PawnJoined(Pawn p) { } }
    public class PawnRelationDef : Def { }
    public class TrainableDef : Def { }
    public static class PawnRelationDefOf { public static PawnRelationDef Bond = new(); }
    public static class HediffDefOf { public static HediffDef Pregnant = new(); }
    public static class TrainableDefOf { public static TrainableDef Obedience = new(); }
    public static class JobDefOf { public static JobDef Wait_MaintainPosture = new(), HaulToCell = new() { defName = "HaulToCell" }; }
    public static class DesignationDefOf { public static DesignationDef Slaughter = new(), Deconstruct = new(), Uninstall = new(), Haul = new(); }
    public static class DamageDefOf { public static DamageDef ExecutionCut = new(), ToxGas = new(), Flame = new(); }
    public static class SoundDefOf { public static object Mouseover_ButtonToggle; }
    public static class MapMeshFlagDefOf { public const ulong Buildings = 1, Things = 2, FogOfWar = 4; }
    public class MessageTypeDef : Def { }
    public static class MessageTypeDefOf { public static MessageTypeDef CautionInput, NegativeEvent, RejectInput, NeutralEvent; }
    public static class Messages { public static void Message(string text, Thing at, MessageTypeDef type, bool historical = true) { } public static void Message(string text, MessageTypeDef type) { } }

    public class CompProperties_Power : CompProperties { public float basePowerConsumption; public CompProperties_Power() => compClass = typeof(CompPowerTrader); }
    public class PowerNet { public float CurrentStoredEnergy() => 0; public float CurrentEnergyGainRate() => 0; }
    public class CompPowerTrader : ThingComp
    {
        public const string PowerTurnedOnSignal = "PowerTurnedOn", PowerTurnedOffSignal = "PowerTurnedOff";
        private bool on = true;
        public PowerNet PowerNet => null;
        public CompProperties_Power Props => (CompProperties_Power)props;
        public float powerOutputInt;
        public float PowerOutput { get => powerOutputInt; set => powerOutputInt = value; }
        public override void PostSpawnSetup(bool respawningAfterLoad) => PowerOutput = -Props.basePowerConsumption;
        public bool PowerOn
        {
            get => on;
            set { if (on == value) return; on = value; parent.BroadcastCompSignal(on ? PowerTurnedOnSignal : PowerTurnedOffSignal); }
        }
    }
    public class CompProperties_Battery : CompProperties { public float storedEnergyMax = 1000, efficiency = .5f; public CompProperties_Battery() => compClass = typeof(CompPowerBattery); }
    public class CompPowerBattery : ThingComp
    {
        public CompProperties_Battery Props => (CompProperties_Battery)props;
        public float StoredEnergy { get; private set; }
        public float StoredEnergyPct => StoredEnergy / Props.storedEnergyMax;
        public float AmountCanAccept => parent.IsBrokenDown() ? 0 : (Props.storedEnergyMax - StoredEnergy) / Props.efficiency;
        public void AddEnergy(float amount) => StoredEnergy = Math.Min(Props.storedEnergyMax, StoredEnergy + amount * Props.efficiency);
        public void DrawPower(float amount) => StoredEnergy = Math.Max(0, StoredEnergy - amount);
        public void SetStoredEnergyPct(float share) => StoredEnergy = Props.storedEnergyMax * share;
    }
    public class CompProperties_Flickable : CompProperties { public CompProperties_Flickable() => compClass = typeof(CompFlickable); }
    public class CompFlickable : ThingComp
    {
        public const string FlickedOffSignal = "FlickedOff", FlickedOnSignal = "FlickedOn";
        private bool on = true;
        internal bool Wanted = true;
        public bool SwitchIsOn
        {
            get => on;
            set { if (on == value) return; on = value; parent.BroadcastCompSignal(value ? FlickedOnSignal : FlickedOffSignal); }
        }
        public bool WantsFlick() => Wanted != on;
    }
    public class CompPowerTransmitter : ThingComp { }
    public class CompProperties_Glower : CompProperties { public CompProperties_Glower() => compClass = typeof(CompGlower); public ColorInt glowColor; public float glowRadius, overlightRadius; }
    public class CompProperties_Schedule : CompProperties { public CompProperties_Schedule() => compClass = typeof(CompSchedule); public float startTime, endTime = 1; public string offMessage; }
    public class CompSchedule : ThingComp
    {
        public bool Allowed { get { var p = (CompProperties_Schedule)props; float day = Plant.DayPercent; return day >= p.startTime && day <= p.endTime; } }
    }
    public interface IThingGlower { bool ShouldBeLitNow(); }
    public class CompGlower : ThingComp { private ColorInt? picked; public ColorInt GlowColor { get => picked ?? Props.glowColor; set => picked = value; } public CompProperties_Glower Props => (CompProperties_Glower)props; public void UpdateLit(Map map) { } }
    public class CompProperties_Refuelable : CompProperties { public float fuelConsumptionRate = 1, fuelCapacity = 2; public bool consumeFuelOnlyWhenUsed; public ThingFilter fuelFilter = new(); public CompProperties_Refuelable() => compClass = typeof(CompRefuelable); }
    public class CompRefuelable : ThingComp
    {
        public CompProperties_Refuelable Props => (CompProperties_Refuelable)props;
        public float Fuel { get; private set; }
        public bool HasFuel => Fuel > 0;
        public float TargetFuelLevel { get => target ?? Props.fuelCapacity; set => target = Math.Min(value, Props.fuelCapacity); }
        private float? target;
        public float FuelPercentOfMax => Fuel / Props.fuelCapacity;
        public void Notify_UsedThisTick() => ConsumeFuel(Props.fuelConsumptionRate / GenDate.TicksPerDay);
        public void ConsumeFuel(float amount)
        {
            if (Fuel <= 0) return;
            Fuel = Math.Max(0, Fuel - amount);
            if (Fuel == 0) parent.BroadcastCompSignal("RanOutOfFuel");
        }
        public void Refuel(float amount)
        {
            Fuel = Math.Min(Props.fuelCapacity, Fuel + amount);
            parent.BroadcastCompSignal("Refueled");
        }
    }
    public class Building_TurretGun : Building { public Thing gun; }
    /// <summary>A post for a gunner. Nobody mans the guns of the scenes.</summary>
    public class CompMannable : ThingComp { public bool MannedNow => ManningPawn != null; public Pawn ManningPawn => null; }
    public class CompChangeableProjectile : ThingComp
    {
        public ThingDef LoadedShell { get; private set; }
        public bool Loaded => LoadedShell != null;
        public StorageSettings allowedShellsSettings = new();
        public void LoadShell(ThingDef shell, int count) => LoadedShell = shell;
        public void Notify_ProjectileLaunched() => LoadedShell = null;
    }
    public class CompProperties_Breakdownable : CompProperties { public CompProperties_Breakdownable() => compClass = typeof(CompBreakdownable); }
    public class CompBreakdownable : ThingComp
    {
        public const string BreakdownSignal = "Breakdown";
        public bool BrokenDown { get; private set; }
        public void DoBreakdown() { BrokenDown = true; parent.BroadcastCompSignal(BreakdownSignal); }
        internal void Repair() => BrokenDown = false;
    }

    // Wool and milk grow back in seconds here, not in days.
    public abstract class CompHasGatherableBodyResource : ThingComp
    {
        protected float fullness;
        internal ThingDef Product;
        internal int Amount, Ticks = 1200;
        protected int ResourceAmount => Amount;
        protected ThingDef ResourceDef => Product;
        public float Fullness => fullness;
        internal void Start(float value) => fullness = value;
        public override void CompTick() => fullness = Math.Min(1, fullness + 1f / Ticks);
    }
    public class CompShearable : CompHasGatherableBodyResource { }
    public class CompMilkable : CompHasGatherableBodyResource { }

    public class HediffCompProperties_ExplodeOnDeath { public bool destroyBody; }
    public class HediffComp_ExplodeOnDeath : HediffComp { public HediffCompProperties_ExplodeOnDeath Props = new(); }

    public static class GenExplosion
    {
        public static void DoExplosion(IntVec3 center, Map map, float radius, DamageDef damType, Thing instigator)
        {
            (string, object)[] values = [("center", center), ("map", map), ("damType", damType), ("instigator", instigator)];
            if (!Patches.Prefix(typeof(GenExplosion), nameof(DoExplosion), null, values)) return;
            Web.Effects.Explosion(map, (IntVec3)values[0].Item2, radius, damType == DamageDefOf.ToxGas);
        }
    }
    public class GasGrid(Map map) { public bool GasCanMoveTo(IntVec3 c) => c.InBounds(map) && !c.Impassable(map); }
    public class FleckDef : Def { }
    public static class FleckDefOf { public static readonly FleckDef MicroSparks = new(); }
    public struct FleckCreationData { public Vector3 At; public float Size, rotationRate, velocityAngle, velocitySpeed; }
    public class FleckManager { public void CreateFleck(FleckCreationData f) => Web.Effects.Spark(f.At, f.velocityAngle, f.velocitySpeed); }
    public static class FleckMaker
    {
        public static void ThrowSmoke(Vector3 at, Map map, float size) => Web.Effects.Smoke(at, size);
        public static FleckCreationData GetDataStatic(Vector3 at, Map map, FleckDef def, float size) => new() { At = at, Size = size };
        public static void ThrowMetaPuffs(TargetInfo target)
        {
            (string, object)[] values = [("targ", target)];
            Patches.Prefix(typeof(FleckMaker), nameof(ThrowMetaPuffs), null, values);
            var at = (TargetInfo)values[0].Item2;
            Web.Effects.Puff(at.Map, at.Cell);
        }
    }
    public class Filth : Thing { public string Source; internal int Age; protected override void Tick() { if (++Age > 1800) Destroy(); } 
        protected override void DrawAt(Vector3 at, bool flip = false)
        {
            int seed = thingIDNumber * 7919 % 360;
            Web.Frame.Sprite(def.graphicData.texPath + (thingIDNumber % 3 + 1), at.x + (seed % 9 - 4) * .04f, at.z + (seed % 7 - 3) * .05f, at.y, 1.05f, 1.05f, seed, def.graphicData.color, Math.Min(1, (1800 - Age) / 300f));
        }
    }
    public static class FilthMaker
    {
        public static bool TryMakeFilth(IntVec3 c, Map map, ThingDef def, out Filth filth, string source, bool shouldPropagate = true)
        {
            filth = c.GetThingList(map).OfType<Filth>().FirstOrDefault();
            if (filth != null) { filth.Age = 0; return true; }
            if (c.Impassable(map)) return false;
            filth = (Filth)GenSpawn.Spawn(new Filth { def = def }, c, map);
            return true;
        }
    }
    public static class PawnUtility
    {
        public static void ForceWait(Pawn p, int ticks, Thing face, bool posture) => p.jobs.curJob = new() { def = JobDefOf.Wait_MaintainPosture };
    }
    public static class StoreUtility
    {
        private static bool NoStorageBlockersIn(IntVec3 c, Map map, Thing t)
        {
            foreach (var other in c.GetThingList(map))
            {
                if (other.def.category == ThingCategory.Item && (!other.CanStackWith(t) || other.stackCount >= other.def.stackLimit)) return false;
                if (other.def.passability != Traversability.Standable && other.def.surfaceType == SurfaceType.None) return false;
            }
            return true;
        }
    }

    public class Bill { public bool DeletedOrDereferenced => false; public RecipeDef recipe; public int? graphicIndexOverride; public object precept; public bool suspended; }
    public class BillStack { public readonly List<Bill> Bills = new(); public bool AnyShouldDoNow => Bills.Exists(b => !b.suspended); }
    public interface IBillGiver { }

    public interface ISlotGroupParent : IStoreSettingsParent { string SlotYielderLabel(); bool Accepts(Thing t); }
    public class SlotGroup { public ISlotGroupParent parent; public List<IntVec3> CellsList = new(); public Map Map; public IEnumerable<Thing> HeldThings => CellsList.SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item); }
    public static class StorageSettingsClipboard { public static IEnumerable<Gizmo> CopyPasteGizmosFor(StorageSettings s) => []; }
    public class HaulDestinationManager { public IEnumerable<SlotGroup> AllGroups => []; }
    public class ResourceCounter { public int GetCount(ThingDef d) => 0; }
    public enum StoragePriority { Unstored, Low, Normal, Preferred, Important, Critical }
    public class StorageSettings { public StorageSettings() { } public StorageSettings(object owner) { } public StoragePriority Priority = StoragePriority.Normal; public bool AllowedToAccept(Thing t) => filter.Allows(t); public ThingFilter filter = new(); public void CopyFrom(StorageSettings o) => filter.CopyAllowancesFrom(o.filter); }
    public interface IStoreSettingsParent { }
    public interface IHaulDestination { bool HaulDestinationEnabled { get; } }
    public class Building_Storage : Building, ISlotGroupParent, IHaulDestination
    {
        public StorageSettings settings = new();
        public bool HaulDestinationEnabled => true;
        public string SlotYielderLabel() => LabelCap;
        public bool Accepts(Thing t) => settings.AllowedToAccept(t);
        public StorageSettings GetStoreSettings() => settings;
        private SlotGroup slots;
        public SlotGroup GetSlotGroup() => Spawned ? slots ??= new() { parent = this, Map = Map, CellsList = this.OccupiedRect().Cells.ToList() } : null;
        public List<IntVec3> AllSlotCells() => GetSlotGroup()?.CellsList;
        public virtual void Notify_ReceivedThing(Thing item) { }
        public virtual void Notify_LostThing(Thing item) { }
    }
    public class Gravship { public Rot4 Rotation; }
    public static class GravshipPlacementUtility { public static bool placingGravship; }
    public static class GravshipUtility { public static bool generatingGravship; }
    public class MainTabWindow_Architect { public ArchitectCategoryTab selectedDesPanel; }
    public class ArchitectCategoryTab { public Def def; }
}
