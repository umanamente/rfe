// Animals of the scene. Wandering replaces the job system of the game. Drawing goes through the patches of the mod.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse.AI;

namespace Verse.AI
{
    public class JobDef : Def { }
    public class Job
    {
        public JobDef def;
        public int loadID;
        public bool playerForced;
        public LocalTargetInfo targetA, targetB;
        /// <summary>What a drone does, step by step. Each number is a pause in ticks after the step.</summary>
        internal Func<ProjectRimFactory.Drones.Pawn_Drone, IEnumerable<int>> Steps;
        public Job() { }
        public Job(JobDef def, LocalTargetInfo target) { this.def = def; targetA = target; }
    }
    public class JobDriver(Job job) { public Job job = job; public bool ended; }
    public enum JobCondition { None, InterruptForced }
}

namespace Verse
{
    public class RaceProperties
    {
        public ThingDef BloodDef;
        public DeathActionWorker DeathActionWorker;
        public float bodySize = 1, speed = 2.4f;
        public Vector2 drawSize = new(1.5f, 1.5f);
    }
    public class DeathActionWorker { public object props; public virtual void PawnDied(Corpse corpse) { } }
    public class DeathActionWorker_Simple : DeathActionWorker { }
    public class DeathActionWorker_BigExplosion : DeathActionWorker
    {
        public override void PawnDied(Corpse corpse) => GenExplosion.DoExplosion(corpse.Position, corpse.InnerPawn.LastMap, 4.9f, DamageDefOf.Flame, corpse.InnerPawn);
    }
    public class DeathActionWorker_SmallExplosion : DeathActionWorker { }
    public class DeathActionWorker_ToxCloud : DeathActionWorker
    {
        public override void PawnDied(Corpse corpse) => GenExplosion.DoExplosion(corpse.Position, corpse.InnerPawn.LastMap, 4.9f, DamageDefOf.ToxGas, corpse.InnerPawn);
    }

    public class Graphic_Pawn : Graphic
    {
        private readonly Mesh plane, flipped;
        public Graphic_Pawn(string path, Vector2 size) { Path = path; plane = MeshPool.Plane(size.x, size.y); flipped = MeshPool.Plane(-size.x, size.y); }
        public override Material MatAt(Rot4 rot, Thing thing = null) => MaterialPool.MatFrom(Path + rot.AsInt switch { 0 => "_north", 2 => "_south", _ => "_east" }, ShaderDatabase.Cutout);
        public override Mesh MeshAt(Rot4 rot) => rot == Rot4.West ? flipped : plane;
    }
    public class PawnRenderer(Pawn pawn)
    {
        public Graphic BodyGraphic { get; private set; }
        public void EnsureGraphicsInitialized() => BodyGraphic ??= new Graphic_Pawn(pawn.def.graphicData.texPath, pawn.RaceProps.drawSize);
        public void DynamicDrawPhaseAt(DrawPhase phase, Vector3 at) { }
        public void RenderPawnAt(Vector3 at)
        {
            EnsureGraphicsInitialized();
            float walk = pawn.pather.Moving ? MathF.Sin((Find.TickManager.TicksGame + pawn.thingIDNumber * 7) * .35f) : 0;
            Graphics.DrawMesh(BodyGraphic.MeshAt(pawn.Rotation), Matrix4x4.TRS(new(at.x, at.y, at.z + MathF.Abs(walk) * .035f), Quaternion.AngleAxis(walk * 2.2f, Vector3.up), Vector3.one), BodyGraphic.MatAt(pawn.Rotation, pawn), 0);
        }
        internal void RenderDead(Vector3 at, float scale)
        {
            EnsureGraphicsInitialized();
            Graphics.DrawMesh(BodyGraphic.MeshAt(Rot4.East), Matrix4x4.TRS(at, Quaternion.AngleAxis(178, Vector3.up), new(scale, 1, scale)), BodyGraphic.MatAt(Rot4.East, pawn), 0);
        }
    }
    public class Pawn_DrawTracker(Pawn pawn) { public PawnRenderer renderer = new(pawn); }
    public class Pawn_JobTracker
    {
        public Job curJob;
        public JobDriver curDriver;
        internal Action<Job> Started;
        internal Action Stopped;
        public void EndCurrentJob(JobCondition c, bool next) => curJob = null;
        public void StartJob(Job job, JobCondition lastJobEndCondition = JobCondition.None) { curJob = job; Started?.Invoke(job); }
        public void StopAll() { curJob = null; Stopped?.Invoke(); }
    }
    public class Pawn_RelationsTracker { public Pawn_RelationsTracker(Pawn pawn = null) { } public Pawn GetFirstDirectRelationPawn(PawnRelationDef d) => null; }
    public class Pawn_HealthTracker { public HediffSet hediffSet = new(); }
    public class Pawn_TrainingTracker { public bool HasLearned(TrainableDef d) => false; }
    public class Pawn_AgeTracker { public long AgeChronologicalTicks, AgeBiologicalTicks; public int CurLifeStageIndex = 2; public LifeStageDef CurLifeStage { get; } = new(); }
    public class LifeStageDef : Def { public bool reproductive = true; }
    /// <summary>The slaughter rules of the colony. The machines in the scenes use their own limits.</summary>
    public class AutoSlaughterConfig { public bool allowSlaughterBonded, allowSlaughterPregnant; }
    public class AutoSlaughterManager { public List<Pawn> AnimalsToSlaughter { get; } = new(); public void Notify_ConfigChanged() { } public static bool CanEverAutoSlaughter(Pawn animal) => true; }
    public static class SlaughterDesignatorUtility { public static bool ShouldBeSlaughtered(this Pawn animal) => false; }
    public class Pawn_MutantTracker { public MutantDef Def; }
    public class MutantDef : Def { public ThingDef bloodDef; }
    public class Pawn_CarryTracker : IThingHolder
    {
        public readonly ThingOwner<Thing> innerContainer;
        public Pawn_CarryTracker() => innerContainer = new(this);
        public Thing CarriedThing => innerContainer.Any ? innerContainer[0] : null;
        public ThingOwner GetDirectlyHeldThings() => innerContainer;
    }
    public class Pawn_InventoryTracker { public ThingOwner innerContainer; }

    /// <summary>A way over the map, from the next cell to the last one.</summary>
    public class PawnPath { internal readonly Queue<IntVec3> Cells = new(); public int NodesLeftCount => Cells.Count; public IntVec3 LastNode { get; internal set; } }

    public class Pawn_PathFollower(Pawn pawn)
    {
        // Drones follow a planned way with the walking costs of the game.
        public PawnPath curPath;
        public IntVec3 nextCell = IntVec3.Invalid;
        public float nextCellCostLeft, nextCellCostTotal = 1;
        public bool MovingNow => curPath != null;
        public float MovePercentage => MovingNow ? 1 - nextCellCostLeft / nextCellCostTotal : 0;
        public void StartPath(IntVec3 to)
        {
            // Turning round in the middle of a step would tear the drone away from its place.
            var from = MovingNow && MovePercentage > .5f ? nextCell : pawn.Position;
            if (from != pawn.Position) pawn.Position = from;
            curPath = null;
            if (from == to) return;
            var map = pawn.Map;
            var cost = new Dictionary<IntVec3, float> { [to] = 0 };
            var next = new Dictionary<IntVec3, IntVec3>();
            var open = new PriorityQueue<IntVec3, float>();
            open.Enqueue(to, 0);
            while (open.TryDequeue(out var c, out _) && c != from)
                for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++)
                {
                    var o = new IntVec3(c.x + x, 0, c.z + z);
                    if (x == 0 && z == 0 || !o.InBounds(map) || o.Impassable(map) && o != from) continue;
                    if (x != 0 && z != 0 && (new IntVec3(c.x, 0, o.z).Impassable(map) || new IntVec3(o.x, 0, c.z).Impassable(map))) continue;
                    float sum = cost[c] + Cost(o, c, map);
                    if (cost.TryGetValue(o, out float known) && known <= sum) continue;
                    cost[o] = sum;
                    next[o] = c;
                    open.Enqueue(o, sum + MathF.Sqrt(o.DistanceToSquared(from)) * 9);
                }
            if (!next.ContainsKey(from)) return;
            curPath = new() { LastNode = to };
            for (var c = from; c != to;) curPath.Cells.Enqueue(c = next[c]);
            Enter();
        }
        private float Cost(IntVec3 a, IntVec3 b, Map map)
        {
            float cost = 60 / pawn.RaceProps.speed * (a.x != b.x && a.z != b.z ? 1.41421f : 1);
            foreach (var t in b.GetThingList(map)) cost += t.def.pathCost;
            return cost;
        }
        private void Enter()
        {
            nextCell = curPath.Cells.Peek();
            nextCellCostTotal = nextCellCostLeft = Cost(pawn.Position, nextCell, pawn.Map);
        }
        internal void Fly()
        {
            if (--nextCellCostLeft > 0) return;
            pawn.Position = curPath.Cells.Dequeue();
            if (curPath.Cells.Count > 0) Enter(); else { curPath = null; nextCell = IntVec3.Invalid; }
        }
        internal IntVec3 Next;
        internal float Progress = 1;
        private IntVec3 target;
        private int wait = Rand.Range(5, 200);
        public bool Moving => Progress < 1;
        internal static Func<IntVec3, bool> Pen = _ => true;
        /// <summary>The part of the pen this animal keeps to. It may still be outside when it arrives.</summary>
        internal Func<IntVec3, bool> Home = _ => true;
        internal void Send(IntVec3 to) { target = to; wait = 0; }
        internal void Tick()
        {
            if (pawn.Faded > 0) pawn.Faded--;
            if (pawn.jobs.curJob != null) { Progress = 1; return; }
            if (Progress < 1)
            {
                var d = Next - pawn.Position;
                Progress += pawn.RaceProps.speed / 60 / (d.x != 0 && d.z != 0 ? 1.414f : 1);
                if (Progress < 1) return;
                Progress = 1;
                pawn.Position = Next;
            }
            if (wait > 0) { if (--wait == 0) Choose(); return; }
            if (pawn.Position == target || !Step()) wait = Home(pawn.Position) ? Rand.Range(60, 420) : 10;
        }
        private void Choose()
        {
            for (int i = 0; i < 24; i++)
            {
                target = new(pawn.Position.x + Rand.Range(-6, 7), 0, pawn.Position.z + Rand.Range(-5, 6));
                if (Home(target) && Open(target) && target != pawn.Position) return;
            }
            target = pawn.Position;
        }
        private bool Open(IntVec3 c) => c.InBounds(pawn.Map) && Pen(c) && !c.Impassable(pawn.Map) && !c.GetThingList(pawn.Map).Any(t => t is Pawn p && p != pawn);
        private bool Step()
        {
            var best = pawn.Position;
            float left = Distance(best);
            for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++)
            {
                var c = new IntVec3(pawn.Position.x + x, 0, pawn.Position.z + z);
                if (Distance(c) >= left || !Open(c)) continue;
                if (x != 0 && z != 0 && (new IntVec3(c.x, 0, pawn.Position.z).Impassable(pawn.Map) || new IntVec3(pawn.Position.x, 0, c.z).Impassable(pawn.Map))) continue;
                if (x != 0 && z != 0 && !(Pen(new(c.x, 0, pawn.Position.z)) && Pen(new(pawn.Position.x, 0, c.z)))) continue;
                best = c;
                left = Distance(c);
            }
            if (best == pawn.Position) return false;
            var d = best - pawn.Position;
            pawn.Rotation = d.x != 0 ? d.x > 0 ? Rot4.East : Rot4.West : d.z > 0 ? Rot4.North : Rot4.South;
            Next = best;
            Progress = 0;
            return true;
        }
        private float Distance(IntVec3 c) => MathF.Sqrt((c.x - target.x) * (c.x - target.x) + (c.z - target.z) * (c.z - target.z));
    }

    public class Pawn : ThingWithComps
    {
        public Gender gender;
        public bool Dead { get; private set; }
        public Corpse Corpse { get; private set; }
        public bool IsMutant => false;
        public Pawn_MutantTracker mutant = new();
        public Pawn_JobTracker jobs = new();
        public Job CurJob => jobs.curJob;
        public Pawn_RelationsTracker relations = new();
        public Pawn_HealthTracker health = new();
        public Pawn_TrainingTracker training = new();
        public Pawn_AgeTracker ageTracker = new();
        public Pawn_PathFollower pather;
        public Pawn_CarryTracker carryTracker = new();
        public Pawn_InventoryTracker inventory = new();
        public Pawn_PlayerSettings playerSettings = new();
        public Pawn_IdeoTracker ideo;
        public PawnKindDef kindDef;
        public JobDef CurJobDef => jobs.curJob?.def;
        public void SetFactionDirect(Faction f) { }
        public Pawn_DrawTracker Drawer;
        internal Map LastMap;
        internal int Faded = 30;
        public Pawn() { pather = new(this); Drawer = new(this); }
        public RaceProperties RaceProps => def.race;
        public float BodySize => def.race.bodySize;
        public override Vector3 DrawPos
        {
            get
            {
                var at = Position.ToVector3Shifted();
                if (pather.Moving) at = Vector3.Lerp(at, pather.Next.ToVector3Shifted(), pather.Progress);
                // Animals nearer to the viewer cover the ones behind them.
                at.y = AltitudeLayer.Pawn.AltitudeFor() + (1 - at.z / 200) * .3f;
                return at;
            }
        }
        protected override void Tick() { base.Tick(); pather.Tick(); }
        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 at, bool flip = false)
        {
            if (phase == DrawPhase.EnsureInitialized) Drawer.renderer.EnsureGraphicsInitialized();
            if (phase != DrawPhase.Draw) return;
            Drawer.renderer.RenderPawnAt(at);
            DrawShadowAt(at);
        }
        public void DrawShadowAt(Vector3 at)
        {
            if (Patches.Prefix(typeof(Pawn), nameof(DrawShadowAt), this)) Web.Frame.Shadow(at.x, at.z - BodySize * .22f, RaceProps.drawSize.x * .62f, RaceProps.drawSize.y * .3f);
        }
        public void Kill(DamageInfo info)
        {
            if (Dead) return;
            Dead = true;
            FleckMaker.ThrowMetaPuffs(this);
            LastMap = Map;
            var cell = Position;
            DeSpawn();
            Corpse = new Corpse { InnerPawn = this, def = CorpseDef(def), Position = cell };
            RaceProps.DeathActionWorker?.PawnDied(Corpse);
        }
        private static readonly Dictionary<ThingDef, ThingDef> Corpses = new();
        private static ThingDef CorpseDef(ThingDef race) => Corpses.TryGetValue(race, out var d) ? d :
            Corpses[race] = new() { defName = "Corpse_" + race.defName, label = race.label + " corpse", category = ThingCategory.Item, altitudeLayer = AltitudeLayer.Item, IsCorpse = true };
    }

    public class Corpse : ThingWithComps
    {
        public Pawn InnerPawn;
        public override bool CanStackWith(Thing other) => false;
        protected override void DrawAt(Vector3 at, bool flip = false) => InnerPawn.Drawer.renderer.RenderDead(at, 1);
        // On a belt the game draws the body at its own size too.
        public override void DrawNowAt(Vector3 at) => InnerPawn.Drawer.renderer.RenderDead(at, 1);
    }
}
