// Parts of the mod that the scenes do not contain: windows, commands, other machines. Only the names that the compiled files mention.
// The project of the mod turns this on for every file.
global using System.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Storage.Editables;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common
{
    internal static class TexturePixels { internal static ReadOnlySpan<byte> Read(Texture2D t, int mip, out bool topDown) { topDown = true; return t.isReadable ? t.Pixels : throw new NotSupportedException(); } }
    public interface IXMLThingDescription { string GetDescription(ThingDef def); }
    public interface IHideRightClickMenu { bool HideRightClickMenus { get; } }

    public partial class PRFMapComponent(Map map) : MapComponent(map)
    {
        internal OutputCells OutputCells { get; } = new();
        internal Thing PendingProduct(Building source) => null;
        /// <summary>The belt in the output cell comes first, as in the game. The scenes keep no waiting products.</summary>
        internal void Deliver(Building source, Thing item, IntVec3 cell, Predicate<IntVec3> valid = null, Action<Thing, int> placed = null)
        {
            var belt = cell.GetThingList(map).OfType<ProjectRimFactory.AutoMachineTool.IBeltConveyorLinkable>().FirstOrDefault(b => b.CanReceiveFromLevel(ProjectRimFactory.AutoMachineTool.ConveyorLevel.Ground));
            if (belt?.AcceptsThing(item, source as IPRF_Building) != true) PlaceThingUtility.TryPlaceNear(item, cell, map, valid, placed);
        }
        internal bool OutputBlocked(Building source) => false;
        internal void KeepUnplacedItem(Thing item, IntVec3 position) => GenSpawn.Spawn(item, position, map);
        internal void KeepProduct(Building source, Thing item, IntVec3 destination) => PlaceThingUtility.TryPlaceNear(item, destination, map, null);
        public override void MapComponentTick() => BeltSpeeds.Refresh();
    }
    /// <summary>Lettering on a display of a machine, from pictures of the site.</summary>
    internal sealed class MapDisplayText
    {
        private const string Glyphs = "0123456789.,K";
        private static Mesh Cell(int column, int row, int columns, int rows) => new()
        {
            vertices = MeshPool.plane10.vertices, triangles = MeshPool.plane10.triangles,
            uv = [new((float)column / columns, 1 - (row + 1f) / rows), new((float)column / columns, 1 - (float)row / rows), new((column + 1f) / columns, 1 - (float)row / rows), new((column + 1f) / columns, 1 - (row + 1f) / rows)],
        };
        private static readonly Mesh[] Digits = Glyphs.Select((_, i) => Cell(i, 0, 13, 1)).ToArray();
        private static readonly Material Ink = MaterialPool.MatFrom("Site/Effects/Digits", ShaderDatabase.Transparent);
        // Letters from "!" to "~", a multiplication sign and dots, with their widths in hundredths of the font size. See tools/letters.py.
        private static readonly byte[] Widths = [33, 47, 56, 56, 89, 72, 24, 33, 33, 39, 58, 28, 33, 28, 28, 56, 56, 56, 56, 56, 56, 56, 56, 56, 56, 33, 33, 58, 58, 58, 61, 98, 72, 72, 72, 72, 67, 61, 78, 72, 28, 56, 72, 61, 83, 72, 78, 67, 78, 72, 67, 61, 72, 67, 94, 67, 67, 61, 33, 28, 33, 58, 56, 33, 56, 61, 56, 61, 56, 33, 61, 61, 28, 28, 56, 28, 89, 61, 61, 61, 61, 39, 56, 33, 61, 56, 78, 56, 56, 50, 39, 28, 39, 58, 58, 100];
        private static readonly Mesh[] Letters = Widths.Select((_, i) => Cell(i % 16, i / 16, 16, 6)).ToArray();
        private static readonly Material Print = MaterialPool.MatFrom("Site/Effects/Letters", ShaderDatabase.Transparent);
        internal void Release() { }
        internal void Draw(Vector3 center, Vector2 area, string text, Font font, float size)
        {
            if (text.Any(c => !Glyphs.Contains(c))) { Write(center, area, text, size); return; }
            float step = Math.Min(size * .56f, area.x / text.Length), width = step * 1.12f;
            for (int i = 0; i < text.Length; i++)
                Graphics.DrawMesh(Digits[Glyphs.IndexOf(text[i])], Matrix4x4.TRS(center + new Vector3((i - (text.Length - 1) / 2f) * step, .004f, 0), default, new(width, 1, width * 1.6f)), Ink, 0);
        }
        private static int Place(char c) => c switch { '×' => 94, '…' => 95, > ' ' and <= '~' => c - '!', _ => -1 };
        private static float Width(char c) => Place(c) is >= 0 and var place ? Widths[place] / 100f : .28f;
        private static void Write(Vector3 center, Vector2 area, string text, float size)
        {
            var lines = text.Split('\n');
            size = Math.Min(size, Math.Min(area.x / lines.Max(l => l.Sum(Width)), area.y / (lines.Length * 1.12f)));
            for (int row = 0; row < lines.Length; row++)
            {
                float x = -lines[row].Sum(Width) * size / 2, z = ((lines.Length - 1) / 2f - row) * size * 1.12f;
                foreach (char c in lines[row])
                {
                    float width = Width(c) * size;
                    // A cell of the picture is 1.2 by 1.4 font sizes, and the middle of capital letters lies on its center.
                    if (Place(c) is >= 0 and var place) Graphics.DrawMesh(Letters[place], Matrix4x4.TRS(center + new Vector3(x + width / 2, .004f, z), default, new(size * 1.2f, 1, size * 1.4f)), Print, 0);
                    x += width;
                }
            }
        }
    }
    internal static class MachineOverlay
    {
        internal static void Draw(Building machine, MachineIssue input, Bill order, IngredientCount missing) { }
        internal static void DrawDelivery(Building machine, MachineIssue input = MachineIssue.None) { }
        internal static void Draw(Building machine, MachineIssue input = MachineIssue.None, MachineIssue output = MachineIssue.None, Thing product = null, int queued = 0, bool outputBlocked = false) { }
    }
    internal struct PickupWait
    {
        internal bool HasCandidate => false;
        internal bool Available(ref StockReservations.Scan scan, Thing candidate, int lifetime = 65) => scan.Available(candidate);
        internal void Skipped(Thing candidate, int lifetime = 65) { }
        internal bool Draw(Building machine) => false;
    }
    internal static class ProjectRimFactory_ModSettings { internal static bool AdvancedStorageColors => false; internal static bool CountArchive => false; }
    public class MoteProgressBar2 { public Func<float> progressGetter; }
    internal static class CommonColors { public static Color Instance = Color.white, OtherInstance = Color.white, BlueprintMin = Color.white, BlueprintMax = Color.white, OutputCell = Color.yellow, OutputZone = Color.yellow, InputCell = Color.white, SeedsInputZone = Color.white; }
    internal static class ConstructionTransition { internal static void Created(Thing next, Map map) { } internal static bool Replacing(Thing t) => false; }
    public static class ThingFilterHelper { public static readonly ThingFilter FilterConfigParentNoAnimalNoPlants = new(); }
    internal static class ProjectRimFactory_ModComponent { internal static bool ModSupport_SOS2_MoveShip => false; internal static bool ModSupport_SeedsPlease => false; internal static bool ModSupport_SeedsPleaseLite => false; internal static bool ModSupport_VEF_DualCropExtension => false; }
    internal static class SeedsPleaseSupport { public static CellRect InputArea(Building building) => building.OccupiedRect().ExpandedBy(1); public static void CreatePlantSeeds(Plant p, Building machine, IntVec3 outputCell) { } }
    internal class OutputWindow { }
    internal class Dialog_OutputMinMax(object settings) : Window { }
    public class ModExtension_Graphic : DefModExtension
    {
        private List<GraphicDataListItem> graphicDataList = [];
        public Graphic GetByName(string name) => name == null ? null : graphicDataList.Find(g => g.name == name)?.graphicData.Graphic;
    }
    public class GraphicDataListItem { public string name; public GraphicData graphicData; }
    internal class OutputCommand(CompOutputAdjustable machine) : Gizmo { }
    internal static class ITab_ProductionSettings { internal static void RegisterSetting(params Delegate[] parts) { } }
}
namespace ProjectRimFactory.Common.HarmonyPatches
{
    internal static class ConditionalPatchHelper { internal static void Register(object b) { } internal static void Deregister(object b) { } }
    internal static class PatchStorageUtil
    {
        public static bool SkippAcceptsPatch;
        public static PRFMapComponent GetPRFMapComponent(Map map) => map?.GetComponent<PRFMapComponent>();
        public static T Get<T>(Map map, IntVec3 pos) where T : class => pos.IsValid ? pos.GetFirst<T>(map) : null;
    }
}
namespace ProjectRimFactory.AnimalStation
{
    internal class HarvestModeCommand(Building_GenericBodyResourceGatherer station) : Gizmo { internal static string ChoiceLabel(AnimalHarvestMode mode) => ""; }
}
namespace ProjectRimFactory.Common.Output { }
namespace ProjectRimFactory
{
    using ProjectRimFactory.Common;
    public partial class PRFGameComponent : GameComponent
    {
        internal static Pawn PRF_StaticPawn;
        internal static void GenStaticPawn() { }
        internal TickWorkQueue DeferredSearch { get; } = new();
        public override void GameComponentTick() => DeferredSearch.Run(Find.TickManager.TicksGame, e => Log.Error(e.ToString()));
    }
}
namespace ProjectRimFactory.Common.MachineSettings
{
    internal static class BillConfiguration { internal static ThingStyleDef ProductStyle(Bill bill, ThingDef product) => null; }
}
namespace ProjectRimFactory.SAL3 { }
namespace ProjectRimFactory.SAL3.Things { }
namespace ProjectRimFactory.SAL3.Things.Assemblers { }
namespace ProjectRimFactory.SAL3.Things.Assemblers.Special { }
namespace ProjectRimFactory.SAL3.Tools
{
    public static class ReflectionUtility { public static readonly System.Reflection.FieldInfo CompPropertiesPowerBasePowerConsumption = typeof(CompProperties_Power).GetField("basePowerConsumption"), MapIndexOrState = null; }
}
namespace ProjectRimFactory.Storage
{
    public class Building_ColdStorage : Building_Storage { internal StorageStackIndex<Thing, ThingDef> OutputIndex() => null; }
    internal static class ArchiveStock { internal static int Stacks(Map map, ThingDef item) => 0; }
    public class Building_ColdStoragePowered : Building_ColdStorage { public int StoredItemsCount => 0; public bool Powered => true; }
    internal class ITab_Items { }
    // Nobody gives an order to deconstruct a storage unit in a scene.
    internal interface IClearableStorage { StorageClearing Clearing { get; } }
    internal sealed class StorageClearing(Building building) { internal bool Ordered => false; internal void ExposeData() { } }
    internal sealed class StorageClearings
    {
        private static readonly StorageClearings None = new();
        internal static StorageClearings On(Map map) => None;
        internal void Register(StorageClearing clearing) { }
        internal void Deregister(StorageClearing clearing) { }
        internal void Keep(CellRect cells, ThingOwner<Thing> contents) { }
    }
    internal class Dialog_RenameMassStorageUnit(Building_MassStorageUnit unit) : Window { }
    internal static class StorageConstruction { internal static bool KeepStorageTab(Building b) => false; internal static void Apply(Building b, Map map, StorageSettings settings) { } }
    internal static class PortConstruction { internal static void ReplaceStore(Map map, Building old, Building next) { } internal static bool Available(Thing t, Map map) => false; }
    internal sealed class PortCommand(Building_StorageUnitIOBase port, Texture2D icon) : Gizmo { }
    internal readonly record struct PortOptions(StorageIOMode Direction, bool UseMin, int Min, bool UseMax, int Max, bool Forbid);
    // Mist and frost belong to the refrigerated port.
    internal static class PortCoolingDisplay
    {
        internal static void DrawMist(PortCooling cooling, Vector3 center, int age, bool intake) { }
        internal static void DrawRestingMist(Vector3 center, PortCooling cooling, PortTransfer transfer) { }
        internal static Material FrostLayer(PortSprite sprite) => null;
    }
}
namespace ProjectRimFactory.Storage.UI
{
    using ProjectRimFactory.Storage;
    internal class PawnAccessCommand(Func<bool> has, Action toggle) : Gizmo { }
    internal class Command_StorageColor(StorageAppearance look) : Gizmo { }
    internal class Dialog_StorageAppearance(CompStorageDisplay display) : Window { }
}
namespace ProjectRimFactory.Storage.UI.Ports
{
    using ProjectRimFactory.Storage;
    internal sealed class PortCommand(Building unit) : Gizmo { }
    internal static class PortWindow { internal static string T(string key) => key; }
    internal readonly struct PortEndpoint { internal static PortEndpoint For(Building_StorageUnitIOBase port) => default; internal bool Accepts(Thing t) => false; }
}
namespace ProjectRimFactory.AutoMachineTool
{
    using ProjectRimFactory.Common;
    using ProjectRimFactory.Storage;
    public interface IRecipeProductWorker { Map Map { get; } IntVec3 Position { get; } }
    internal class ArmSettingsCommand(Building_ItemPuller puller) : Gizmo { }
    internal class ArmSettingsWindow : Window { }
    internal class BatchCommand(Building_BeltConveyor belt) : Gizmo { }
    internal class RouteCommand(Building_ItemPuller puller, ArmRoute route) : Gizmo { }
    internal class RouteWindow : Window { }
    internal static class TunnelRepair { internal static Gizmo CommandFor(Building b) => null; }
    internal static class TunnelConstruction
    {
        internal const string EntranceDef = "PRF_Conveyor_Connector_To_UG", ExitDef = "PRF_Conveyor_Connector_To_Floor";
    }
    internal class SplitterTarget { internal static SplitterTarget For(Thing t) => null; }
    internal class SplitterRouteCommand(SplitterTarget target) : Gizmo { }
}
namespace RimWorld
{
    public class Bill_Production : Bill
    {
        public object allowedSkillRange, billStack, hpRange, ingredientFilter, qualityRange, repeatMode, precept, PawnRestriction;
        public bool deleted, includeEquipped, includeTainted, limitToAllowedStuff, paused, pauseWhenSatisfied;
        public float ingredientSearchRadius;
        public int repeatCount, targetCount, unpauseWhenYouHave;
        public object GetIncludeSlotGroup() => null;
        public object GetStoreMode() => null;
        public void SetIncludeGroup(object o) { }
        public void SetPawnRestriction(object o) { }
        public void SetStoreMode(object o) { }
    }
}

// RT Fuse is another mod. This stands in for its rule: a breaker takes a surge up to its limit and turns itself off.
namespace RT_Fuse
{
    public class CompProperties_RTFuse : Verse.CompProperties { public CompProperties_RTFuse() => compClass = typeof(CompRTFuse); public float surgeMitigation; public bool breakdownOnTrip; }
    public class CompRTFuse : Verse.ThingComp
    {
        internal float Limit => ((CompProperties_RTFuse)props).surgeMitigation;
        /// <summary>Returns the part of the surge that is left.</summary>
        internal float Mitigate(float surge)
        {
            var flick = parent.GetComp<RimWorld.CompFlickable>();
            if (!flick.SwitchIsOn || surge <= 0) return surge;
            flick.SwitchIsOn = false;
            return System.Math.Max(0, surge - Limit);
        }
    }
}
