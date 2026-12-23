// What the drone stations of the mod ask from the game. Launch, dock, flight and cargo come from the mod.
// The game's own search for work is replaced by short lists of errands that a scene supplies.
using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Drones;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Waylith.Rendering.Compute
{
    public enum ComputeBindingType { StorageImage }
    public readonly struct ComputeBinding(int slot, ComputeBindingType type) { }
    public sealed class ComputeKernel(string file) { internal readonly int Id = Shader.PropertyToID(file); }
    public static class ComputeKernelCache { public static ComputeKernel Load(string file, string entry, ComputeBinding[] bindings, int size) => new(file); }
    public sealed class ComputeDispatch
    {
        internal ComputeKernel Kernel;
        internal RenderTexture Image;
        internal byte[] Input;
        public static ComputeDispatch Rent(ComputeKernel kernel, int x, int y) => new() { Kernel = kernel };
        public void SetStorageImage(int slot, object image) => Image = (RenderTexture)image;
        public void SetPushConstants<T>(in T value) where T : unmanaged => Input = System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)).ToArray();
    }
    public static class ComputeDispatchQueue
    {
        public static void Enqueue(ComputeDispatch d, object owner) => Web.Frame.Compute(d.Kernel.Id, d.Image, d.Input);
        public static void CancelPending(object owner) { }
    }
}
namespace UnityEngine
{
    public enum RenderTextureFormat { ARGBFloat }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Clamp }
    /// <summary>An image on the graphics card. Its size is part of the name, so the browser can make it on first use.</summary>
    public sealed class RenderTexture(int width, int height, int depth, RenderTextureFormat format) : Texture($"#{next++}:{width}:{height}")
    {
        private static int next;
        public bool enableRandomWrite, useMipMap;
        public string name;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public bool Create() => true;
        public void Release() { }
        public bool IsCreated() => true;
        public object GpuTexture => this;
    }
}
namespace Verse
{
    public static class GenCommandLine { public static bool CommandLineArgPassed(string name) => false; }
    public class PawnKindDef : Def { public ThingDef race; }
    public enum PawnRenderFlags { None, Invisible }
    public static class RenderFlags { public static bool FlagSet(this PawnRenderFlags flags, PawnRenderFlags flag) => false; }
    public struct PawnDrawParms { public Pawn pawn; public bool Portrait, Statue; public PawnRenderFlags flags; }
    public class PawnRenderNode { }
    public class PawnRenderNodeWorker
    {
        private static readonly MaterialPropertyBlock Block = new();
        public virtual MaterialPropertyBlock GetMaterialPropertyBlock(PawnRenderNode node, Material material, PawnDrawParms parms) { Block.Clear(); return Block; }
        public virtual void PostDraw(PawnRenderNode node, PawnDrawParms parms, Mesh mesh, Matrix4x4 matrix) { }
    }
    public class PawnRenderNodeWorker_Carried : PawnRenderNodeWorker { }
    public class Area(AreaManager manager)
    {
        private readonly HashSet<IntVec3> cells = new();
        public Area() : this(null) { }
        public Map Map => manager.map;
        public int ID;
        public int TrueCount => cells.Count;
        public bool this[IntVec3 c] { get => cells.Contains(c); set { if (value) cells.Add(c); else cells.Remove(c); } }
        public virtual string Label => "";
        public virtual Color Color => Color.white;
        public virtual int ListPriority => 0;
        public virtual bool Mutable => false;
        public virtual string GetUniqueLoadID() => "";
        public virtual void ExposeData() { }
        public void Delete() => manager.AllAreas.Remove(this);
    }
    public class AreaManager(Map map) { public readonly Map map = map; public readonly List<Area> AllAreas = new(); }
    public class OverlayDrawer { public void DrawOverlay(Thing t, OverlayTypes type) { } }
    public enum OverlayTypes { ForbiddenBig }
    public static class DroneExtensions
    {
        public static Vector3 ToVector3ShiftedWithAltitude(this IntVec3 c, AltitudeLayer layer) => new(c.x + .5f, layer.AltitudeFor(), c.z + .5f);
        public static Vector3 ToVector3ShiftedWithAltitude(this IntVec3 c, float height) => new(c.x + .5f, height, c.z + .5f);
        public static float MagnitudeHorizontal(this Vector3 v) => MathF.Sqrt(v.x * v.x + v.z * v.z);
        public static void DrawFromDef(this Graphic graphic, Vector3 at, Rot4 rot, ThingDef def, float extra = 0) => graphic.Draw(at, rot, null, extra);
        public static int DistanceToSquared(this IntVec3 a, IntVec3 b) => (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z);
        public static Texture GetMaskTexture(this Material m) => m.Textures.GetValueOrDefault("_MaskTex");
        private static Vector3? DrawPosHeld_(Thing t) => t.Spawned ? t.DrawPos : (t.ParentHolder as Thing)?.DrawPos;
        extension(Thing t) { public Vector3? DrawPosHeld => DrawPosHeld_(t); }
        public static Vector2 Rotated(this Vector2 v) => new(v.y, v.x);
        public static bool Fogged(this IntVec3 c, Map map) => false;
        public static Color GetColor(this Material m, int id) => Color.white;
        public static float GetStatValue(this Thing t, StatDef stat) => t.def.category == ThingCategory.Item && t.def.stackLimit == 1 ? 20 : .4f;
        public static T GetCompProperties<T>(this ThingDef def) where T : CompProperties => def.comps.OfType<T>().FirstOrDefault();
    }
    public static class ShaderPropertyIDs { public static readonly int ColorTwo = Shader.PropertyToID("_ColorTwo"); }
}
namespace RimWorld
{
    public class WorkTypeDef : Def { }
    public class SkillRecord { public SkillDef def; public int levelInt; }
    public class StatDef : Def { }
    public static class StatDefOf { public static readonly StatDef Mass = new(); }
    public class CompPushable : ThingComp { }
    public class ThingCategoryDef : Def { }
    public static class ThingCategoryDefOf { public static readonly ThingCategoryDef StoneChunks = new(); }
    public static class PawnComponentsUtility { public static void CreateInitialComponents(Pawn p) { } }
    public static class PawnTechHediffsGenerator { public static void GenerateTechHediffsFor(Pawn p) { } }
    public class Ideos { public object PrimaryIdeo => null; }
    public class Pawn_IdeoTracker(Pawn pawn) { public void SetIdeo(object ideology) { } }
    public class Pawn_PlayerSettings { public Area AreaRestrictionInPawnCurrentMap; }
}
namespace ProjectRimFactory.Common
{
    public static class PRFDefOf
    {
        public static readonly JobDef PRFDrone_ReturnToStation = new() { defName = "PRFDrone_ReturnToStation" };
        public static ThingDef PRFDrone => field ??= new()
        {
            defName = "PRFDrone", label = "drone", category = ThingCategory.Pawn, thingClass = typeof(Pawn_Drone), altitudeLayer = AltitudeLayer.Pawn,
            graphicData = new() { texPath = "Common/DroneModule" }, race = new() { speed = 6.6f, bodySize = .5f, drawSize = new(1, 1), DeathActionWorker = new DeathActionWorker_Simple() },
        };
        public static PawnKindDef PRFDroneKind => field ??= new() { defName = "PRFDroneKind", race = PRFDrone };
    }
    public partial class PRFMapComponent
    {
        internal Action Disposing;
        internal void KeepUnplacedDroneCargo(ThingOwner cargo, IntVec3 at) { }
    }
}
namespace ProjectRimFactory.Wagons
{
    public static class WagonDefs { public static readonly JobDef RFE_WagonDroneReturn = new() { defName = "RFE_WagonDroneReturn" }; }
}
namespace ProjectRimFactory
{
    public partial class PRFGameComponent { internal DroneLaunchSchedule DroneLaunches { get; } = new(); }
}

namespace ProjectRimFactory.Drones
{
    using ProjectRimFactory.Common;
    using ProjectRimFactory.Wagons;

    internal class DroneControlCommand(Building_DroneStation station) : Gizmo { }
    internal class DroneAreaSelector : Command_Action { public Action<Area> SelectAction; }
    internal class ITab_DroneStation_Def(object station) : IPRF_SettingsContent
    {
        public float ITab_Settings_Minimum_x => 0;
        public float ITab_Settings_Additional_y => 0;
        public Listing_Standard ITab_Settings_AppendContent(Listing_Standard list, Rect parent) => list;
    }

    /// <summary>Asks the scene for errands instead of the work givers of the game. Sleeping hours come from the mod's data.</summary>
    public abstract class Building_WorkGiverDroneStation : Building_DroneStation
    {
        internal static Func<Building_WorkGiverDroneStation, Pawn_Drone, Job> Errands;
        internal static float Hour = 12;
        internal bool IsSleeping => CachedSleepTimeList.Length != 0 && Array.IndexOf(CachedSleepTimeList, (int)Hour) >= 0;
        internal IReadOnlyList<IntVec3> GrowingCoverage => CashedGetCoverageCells;
        internal bool Does(string work) => WorkSettings.Any(w => w.Value && w.Key.defName == work);
        internal int Home => DronesLeft;
        internal int Out => SpawnedDrones.Count;
        internal override SearchProgress BeforeDroneLaunch() => IsSleeping ? SearchProgress.Exhausted : SearchProgress.Found;
        public override Job TryGiveJob(Pawn pawn) => CanSearchForJobs && !IsSleeping ? Errands?.Invoke(this, (Pawn_Drone)pawn) : null;
    }

    /// <summary>The body of a drone. It walks the steps of one errand and then asks its station for the next.</summary>
    public class Pawn_Drone : Pawn
    {
        public Building_DroneStation BaseStation;
        public Wagon WagonStation;
        internal DroneFlight Flight;
        internal DroneCargo Cargo;
        private IEnumerator<int> steps;
        private int wait;
        private static readonly DroneFlightWorker Worker = new();
        private static readonly PawnRenderNode Node = new();
        private static readonly Material Look = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_DroneFlight").Shader) { mainTexture = ContentFinder<Texture2D>.Get("Common/DroneModule") };
        internal static readonly HashSet<object> Taken = new();
        private readonly List<object> mine = new();

        public Pawn_Drone()
        {
            jobs.Started = job => { Drop(); steps = (job.Steps ?? (job.def == PRFDefOf.PRFDrone_ReturnToStation ? Return : _ => []))(this).GetEnumerator(); wait = 0; };
            jobs.Stopped = Drop;
        }
        private void Drop() { foreach (var t in mine) Taken.Remove(t); mine.Clear(); }
        internal bool Take(object target) { if (!Taken.Add(target)) return false; mine.Add(target); return true; }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            Flight = default;
            Flight.Observe(Find.TickManager.TicksGame, 0, 0, false, 0);
            base.SpawnSetup(map, respawningAfterLoad);
        }
        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Drop();
            Cargo = null;
            base.DeSpawn(mode);
            BaseStation?.Notify_DroneMayBeLost(this);
        }
        protected override void Tick()
        {
            if (pather.MovingNow) { pather.Fly(); if (pather.MovingNow) return; }
            if (wait > 0 && --wait > 0) return;
            if (steps != null && steps.MoveNext()) { wait = steps.Current; return; }
            if (!Spawned) return;
            steps = null;
            Drop();
            if (BaseStation is { Spawned: true })
                jobs.StartJob((BaseStation.CanSearchForJobs ? BaseStation.FindDroneJob(this, false, out _) : null) ?? new Job(PRFDefOf.PRFDrone_ReturnToStation, BaseStation));
        }
        private static IEnumerable<int> Return(Pawn_Drone d)
        {
            d.pather.StartPath(d.BaseStation.Position);
            yield return 0;
            d.carryTracker.innerContainer.DropAll(d.Position, d.Map);
            d.Flight.Returned = true;
            d.Destroy();
            d.BaseStation.Notify_DroneGained();
        }
        // The steps that errands are made of.
        internal int GoTo(IntVec3 c) { pather.StartPath(c); return 0; }
        internal void PickUp(Thing t, int count = int.MaxValue)
        {
            var at = t.Position;
            var part = t.SplitOff(Math.Min(count, t.stackCount));
            part.Position = at;
            carryTracker.innerContainer.TryAdd(part);
        }
        internal bool Deliver(IntVec3 c)
        {
            if (carryTracker.CarriedThing is not { } t) return false;
            return carryTracker.innerContainer.TryDrop(t, c, Map, ThingPlaceMode.Direct, out _) || carryTracker.innerContainer.TryDrop(t, c, Map, ThingPlaceMode.Near, out _);
        }

        public override Vector3 DrawPos
        {
            get
            {
                var at = Position.ToVector3Shifted();
                if (pather.MovingNow) at = Vector3.Lerp(at, pather.nextCell.ToVector3Shifted(), pather.MovePercentage);
                at.y = AltitudeLayer.Pawn.AltitudeFor() + .2f + thingIDNumber % 13 * .012f;
                return at;
            }
        }
        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 at, bool flip = false)
        {
            if (phase != DrawPhase.Draw) return;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.Translate(at), Look, 0, null, 0, Worker.GetMaterialPropertyBlock(Node, Look, new() { pawn = this }));
        }
    }
}

namespace ProjectRimFactory.Misc
{
    /// <summary>The colours that a lamp of the mod offers.</summary>
    public class CompProperties_Glower_ColorPick : CompProperties_Glower { public string key; public List<KeyedColor> moreColors; }
    public class KeyedColor { public string key; public ColorInt color; }
}
