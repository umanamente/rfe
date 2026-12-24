using HarmonyLib;
using ProjectRimFactory;
using ProjectRimFactory.AnimalStation;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class PromoFactory
    {
        /// <summary>Keeps one grazing animal near its place, so that the picture stays composed.</summary>
        private sealed record Extra(Pawn Pawn,IntVec3 Home,int Radius);
        private readonly List<Extra> herd = [];
        private readonly Dictionary<Building_Slaughterhouse,Queue<Pawn>> orders = [];
        private readonly Dictionary<Pawn,Rot4> poses = [];
        private readonly Dictionary<Pawn,(int Job,bool Walk)> habits = [];
        private readonly Queue<IntVec3> stroll = new();
        private Pawn cowboy, scientist;
        private Area_Allowed works;
        private bool rested;
        private readonly List<Pawn> builders = [];

        private void Crew()
        {
            cowboy = Person("Wyatt",-41,3);
            Dress(cowboy,"Apparel_Pants","Apparel_CollarShirt","Apparel_Duster","Apparel_CowboyHat");
            scientist = Person("Ada",20,-14,WorkTypeDefOf.Research);
            foreach (var (name,x,z) in new[] { ("Boris",34,-34),("Chen",36,-30),("Dara",44,-35),("Emil",53,-36),("Fay",58,-31),("Goran",62,-35),("Nils",37,-34),("Petra",54,-32),("Olaf",66,-36),("Rhea",70,-31) })
                builders.Add(Person(name,x,z,WorkTypeDefOf.Construction));
            foreach (var (name,x,z) in new[] { ("Hana",-14,-23),("Ivo",26,-1),("Jun",44,-1),("Kira",28,12) }) if (!Lived || x < 9) Person(name,x,z,WorkTypeDefOf.Hauling);
            // Only the cowboy walks among the animals.
            Map.areaManager.TryMakeNewAllowed(out works);
            foreach (var cell in Map.AllCells) works[cell] = cell.x > Cell(-23,0).x && !(Lived && Grounds.Contains(cell));
            foreach (var p in Map.mapPawns.FreeColonistsSpawned) if (p != cowboy) p.playerSettings.AreaRestrictionInPawnCurrentMap = works;
            Herd();
        }

        private Pawn Person(string name,int x,int z,params WorkTypeDef[] work)
        {
            Pawn p;
            int attempt = 0;
            do p = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
            while (attempt++ < 80 && (p.Downed || work.Any(p.WorkTypeIsDisabled) || p.ageTracker.AgeBiologicalYears is < 20 or > 50));
            p.Name = new NameTriple(name,name,"Evolved");
            GenSpawn.Spawn(p,Cell(x,z),Map);
            p.inventory.innerContainer.ClearAndDestroyContents();
            p.equipment.DestroyAllEquipment();
            foreach (var need in p.needs.AllNeeds) need.CurLevelPercentage = 1f;
            for (int hour = 0; hour < 24; hour++) p.timetable.SetAssignment(hour,TimeAssignmentDefOf.Work);
            p.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
            p.workSettings.DisableAll();
            foreach (var type in work) p.workSettings.SetPriority(type,1);
            p.skills.GetSkill(SkillDefOf.Construction).Level = 16;
            return p;
        }

        private static void Dress(Pawn p,params string[] clothes)
        {
            p.apparel.DestroyAll();
            foreach (string name in clothes)
            {
                var def = ThingDef.Named(name);
                p.apparel.Wear((Apparel)ThingMaker.MakeThing(def,def.MadeFromStuff ? name == "Apparel_CollarShirt" ? ThingDefOf.Cloth : ThingDefOf.Leather_Plain : null),false);
            }
        }

        /// <summary>Puts a fresh herd in place. The animals near the two slaughterhouses are the ones to be taken.</summary>
        private void Herd()
        {
            foreach (var extra in herd) if (!extra.Pawn.Destroyed) extra.Pawn.Destroy();
            herd.Clear();
            poses.Clear();
            habits.Clear();
            orders.Clear();
            foreach (var body in Map.listerBuildings.AllBuildingsColonistOfClass<Building_BeltConveyor>().Select(b => b.Carrying())
                .Concat(Map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse)).OfType<Corpse>().ToHashSet()) body.Destroy();
            // Harvests that the last clips left on the field would bury the plants.
            foreach (var cell in fields.SelectMany(f => f.Cells))
                foreach (var crop in cell.GetThingList(Map).Where(t => t.def.category == ThingCategory.Item).ToArray()) crop.Destroy();
            Ripen();
            foreach (var filth in Map.listerThings.ThingsInGroup(ThingRequestGroup.Filth).ToArray()) filth.Destroy();
            // The last herd has grazed the pasture bare.
            foreach (var cell in Rect(-79,-14,-25,15))
            {
                if (cell.GetTerrain(Map).fertility < .9f || cell.GetEdifice(Map) != null || cell.GetFirstItem(Map) != null) continue;
                if (cell.GetPlant(Map) is not { } turf) Grow("Plant_Grass",cell,Rand.Range(.85f,1f));
                else if (!turf.def.plant.IsTree) turf.Growth = Mathf.Max(turf.Growth,.85f);
            }
            // Every machine faces its own part of the pasture.
            orders[house] = new([Add("Sheep",-49,4,0,true),Add("Sheep",-48,5,0,true),Add("Sheep",-50,3,0,true),Add("Sheep",-47,3,0,true),Add("Sheep",-50,5,0,true)]);
            orders[bunker] = new([Add("Boomalope",-30,4,0,true),Add("Boomalope",-28,5,0,true),Add("Boomalope",-29,3,0,true),Add("Boomalope",-27,4,0,true)]);
            foreach (var (kind,x,z) in new[] { ("Sheep",-55,10),("Sheep",-44,11),("Cow",-53,-4),("Cow",-43,-10),("Cow",-39,4),("Boomalope",-39,-10),
                ("Boomalope",-54,7),("Toxalope",-36,10),("Sheep",-37,-10),("Cow",-31,9),("Sheep",-49,9),("Sheep",-49,-10),("Boomalope",-28,-9) }) Add(kind,x,z,1);
            // The west belongs to the grazing herd of the first shot.
            foreach (var (kind,x,z) in new[] { ("Sheep",-54,4),("Cow",-55,-2),("Boomalope",-56,5),("Cow",-67,3),("Sheep",-66,-2),("Boomalope",-70,2),("Sheep",-59,-3),
                ("Cow",-68,5),("Cow",-71,-1),("Sheep",-69,-4),("Boomalope",-76,3),("Sheep",-75,8),("Cow",-74,-1),("Sheep",-66,9),("Cow",-59,9),("Sheep",-62,-8),("Boomalope",-57,-10),("Toxalope",-77,-11) }) Add(kind,x,z,2);
            // Animals stand a few cells away from each harvester and look at it. The opening shot extends the reach to them.
            foreach (var (kind,x,z) in new[] { ("Sheep",-48,-3),("Sheep",-40,-4),("Sheep",-47,-6),("Cow",-37,-2),("Cow",-30,-6),("Cow",-36,-6),("Boomalope",-29,-2) })
                poses[Add(kind,x,z,0)] = x is -40 or -30 or -29 ? Rot4.West : Rot4.East;
            foreach (var pawn in poses.Keys) Report($"{pawn.def.defName} at {pawn.Position - Origin} stands at a harvester: {pawn.gender}");

            Pawn Add(string kind,int x,int z,int radius,bool chosen = false)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),Faction.OfPlayer,
                    fixedBiologicalAge: 3,fixedChronologicalAge: 3));
                pawn.health.RemoveAllHediffs();
                // The generator picks the sex by chance, and a bull stood at the milker. The change after it leaves the other random choices as they were.
                if (kind is "Cow" or "Boomalope")
                {
                    pawn.gender = Gender.Female;
                    pawn.Drawer.renderer.SetAllGraphicsDirty();
                }
                GenSpawn.Spawn(pawn,Cell(x,z),Map,Rot4.Random);
                if (Cell(x,z).GetPlant(Map) == null) Grow("Plant_Grass",Cell(x,z),.8f);
                // Expecting animals are exempt from the quota, so only the chosen ones are taken.
                if (!chosen) pawn.health.AddHediff(HediffDefOf.Pregnant).Severity = .05f;
                herd.Add(new(pawn,Cell(x,z),radius));
                return pawn;
            }
        }

        /// <summary>Runs before each filmed step. Animals graze, and a machine takes only the animal chosen for it.</summary>
        internal void Direct(int step)
        {
            Drill(step);
            Harvest();
            // A random breakdown would stop a machine in the middle of the film.
            foreach (var machine in consumers)
                if (machine.Spawned && machine.GetComp<CompBreakdownable>() is { BrokenDown: true } worn) worn.Notify_Repaired();
            // Nobody may attack the filmed base.
            foreach (var enemy in Map.mapPawns.AllPawnsSpawned.Where(p => p.HostileTo(Faction.OfPlayer)).ToArray())
            {
                Report("Removed " + enemy.kindDef.defName + " at " + (enemy.Position - Origin) + " " + enemy.Faction?.Name);
                enemy.Destroy();
            }
            // Lightning can start a fire that calls the builders away.
            foreach (var fire in Map.listerThings.ThingsOfDef(ThingDefOf.Fire).ToArray()) fire.Destroy();
            if (Map.weatherManager.curWeather.defName != "Clear") Map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
            herd.RemoveAll(e => e.Pawn.Destroyed || e.Pawn.Dead);
            foreach (var (pawn,home,radius) in herd)
            {
                if (!pawn.Spawned || pawn.CurJobDef == JobDefOf.Wait_MaintainPosture && Taken(pawn)) continue;
                if (poses.TryGetValue(pawn,out var side))
                {
                    if (pawn.CurJobDef == JobDefOf.Goto) continue;
                    if (pawn.CurJobDef != JobDefOf.Wait) pawn.jobs.StartJob(Stand(side),JobCondition.InterruptForced);
                    pawn.Rotation = side;
                    continue;
                }
                if (pawn.needs.food != null) pawn.needs.food.CurLevelPercentage = .35f;
                if (pawn.needs.rest != null) pawn.needs.rest.CurLevelPercentage = 1f;
                // The game reuses finished job objects, so only the number tells whether the job is still ours.
                if (habits.TryGetValue(pawn,out var habit) && pawn.CurJob?.loadID == habit.Job) continue;
                var action = Habit(pawn,home,radius);
                habits[pawn] = (action.loadID,action.def == JobDefOf.Goto);
                pawn.jobs.StartJob(action,JobCondition.InterruptForced);
            }
            if (cowboy.CurJobDef == JobDefOf.Goto || cowboy.CurJobDef == JobDefOf.Wait) return;
            Job next;
            if (stroll.Count > 0 && rested)
            {
                next = JobMaker.MakeJob(JobDefOf.Goto,stroll.Dequeue());
                next.locomotionUrgency = LocomotionUrgency.Walk;
            }
            else
            {
                next = Stand(Rot4.South);
            }
            rested = !rested;
            cowboy.jobs.StartJob(next,JobCondition.InterruptForced);
        }

        /// <summary>Grazes, looks around or ambles to another place near home. Every step has its own length, so the herd never moves in time.</summary>
        private Job Habit(Pawn pawn,IntVec3 home,int radius)
        {
            float room = radius == 0 ? .9f : radius * 1.5f + 1;
            var near = GenRadial.RadialCellsAround(home,room,true).Where(c => c.InBounds(Map) && c.Standable(Map) && !(posing && (c.InHorDistOf(Cell(-60,0),2.5f) || Crosses(pawn.Position,c))) && c.GetFirstThing<Building_BeltConveyor>(Map) == null).ToList();
            // A walk follows every pause.
            bool paused = habits.TryGetValue(pawn,out var last) && !last.Walk;
            Job job = null;
            if (radius > 0 && (paused || Rand.Chance(.5f)) && near.Where(c => c.DistanceTo(pawn.Position) > 1.5f && pawn.CanReach(c,PathEndMode.OnCell,Danger.None)).TryRandomElement(out var goal))
            {
                job = JobMaker.MakeJob(JobDefOf.Goto,goal);
                job.locomotionUrgency = LocomotionUrgency.Amble;
                job.expiryInterval = 600;
            }
            else if (Rand.Chance(.6f) && near.Select(c => c.GetPlant(Map)).Where(p => p != null && p.IngestibleNow && !p.def.plant.IsTree &&
                pawn.CanReserveAndReach(p,PathEndMode.Touch,Danger.None)).TryRandomElement(out var tuft))
            {
                job = JobMaker.MakeJob(JobDefOf.Ingest,tuft);
                job.expiryInterval = Rand.Range(60,170);
            }
            if (job != null) return job;
            job = Stand(Rot4.Random);
            job.expiryInterval = Rand.Range(30,110);
            return job;
        }

        /// <summary>Ticks until a walking animal reaches its goal.</summary>
        private static float Remaining(Pawn pawn) => !pawn.pather.Moving || pawn.pather.curPath == null ? 0
            : pawn.pather.nextCellCostLeft + (pawn.pather.curPath.NodesLeftCount - 1) * pawn.pather.nextCellCostTotal;

        /// <summary>The cowboy of the opening shot stands alone. Animals neither graze beside him nor pass him closely.</summary>
        private bool posing;

        private bool Crosses(IntVec3 from,IntVec3 to)
        {
            const float room = 3.4f;
            Vector2 a = new(from.x,from.z), way = new(to.x - from.x,to.z - from.z), man = new(Cell(-63,1).x,Cell(-63,1).z);
            // An animal that is already too close may only walk away.
            if ((a - man).magnitude < room) return (a + way - man).magnitude < room;
            float along = way.sqrMagnitude < .1f ? 0 : Mathf.Clamp01(Vector2.Dot(man - a,way) / way.sqrMagnitude);
            return (a + way * along - man).magnitude < room;
        }

        private static Job Stand(Rot4 side)
        {
            var job = JobMaker.MakeJob(JobDefOf.Wait);
            job.expiryInterval = 90;
            job.overrideFacing = side;
            return job;
        }

        private static Pawn Holding(Building_Slaughterhouse machine) =>
            (Pawn)AccessTools.Property(machine.GetType(),"Working").GetValue(machine);
        private bool Taken(Pawn pawn) => orders.Keys.Any(m => Holding(m) == pawn);

        /// <summary>Opens the quota for one animal at a time in the order of the script.</summary>
        private void Slaughter(Building_Slaughterhouse machine)
        {
            var queue = orders[machine];
            machine.Settings.Clear();
            if (Holding(machine) != null || queue.Count == 0) return;
            var next = queue.Peek();
            if (next.Destroyed || next.Dead) { queue.Dequeue(); return; }
            machine.Settings[next.def] = NoReserve(next.def,true);
        }

        private static SlaughterSettings NoReserve(ThingDef animal,bool open) => new()
        {
            def = animal, doSlaughter = open, hasBonds = true, pregnancy = false, trained = true,
            keepNoneAdultCount = 0, keepNoneYoungCount = 0, keepMaleAdultCount = 0, keepMaleYoungCount = 0,
            keepFemaleAdultCount = 0, keepFemaleYoungCount = 0
        };

        /// <summary>Wool and milk are ready again. The machines collect them at their next check. The wool of three sheep must fit one stack on the belt.</summary>
        private void Replenish()
        {
            foreach (var comp in herd.SelectMany(e => e.Pawn.AllComps.OfType<CompHasGatherableBodyResource>()))
                AccessTools.Field(typeof(CompHasGatherableBodyResource),"fullness").SetValue(comp,comp is CompShearable ? .5f : 1f);
        }

        /// <summary>Gives the drones work for the next pictures.</summary>
        private void Ripen()
        {
            foreach (var plant in fields.SelectMany(z => z.Cells).Select(c => c.GetPlant(Map)))
                if (plant != null && plant.LifeStage != PlantLifeStage.Sowing) plant.Growth = Rand.ChanceSeeded(.3f,plant.thingIDNumber ^ FilmTick) ? 1f : Mathf.Max(plant.Growth,.55f);
        }

        internal IEnumerable<int> Stills()
        {
            Herd();
            StartWork();
            for (int i = 0; i < 90; i++) { Advance(10); Direct(10); if (i % 30 == 0) Replenish(); yield return 0; }
            // The close view stops at the moment when every machine of the pasture holds an animal.
            stroll.Clear();
            cowboy.jobs.StopAll();
            cowboy.Position = Cell(-60,1);
            cowboy.Notify_Teleported();
            foreach (int wait in stage.Roll("stills",new PromoCamera((0,-38,1.5f,6.5f),(1.8f,-38,1.5f,6.5f)),second =>
            {
                Direct(2);
                if (second > .7f) Replenish();
                Slaughter();
            })) yield return wait;
            // Tiles of 32 by 18 cells join into one picture of the whole map. The game stands still.
            for (int z = 0; z < 5; z++)
                for (int x = 0; x < 6; x++)
                {
                    var view = (-84f + 32 * x,36f - 18 * z,9f);
                    foreach (int wait in stage.Settle(view)) yield return wait;
                    foreach (int wait in stage.Snap("stills",view,0)) yield return wait;
                }
        }

        private void Slaughter()
        {
            foreach (var machine in orders.Keys.ToArray()) Slaughter(machine);
        }

        /// <summary>A quiet pasture, then the arm from outside the picture, then the machines themselves.</summary>
        internal IEnumerable<int> Intro(string take = "intro",params (float From,float To)[] windows)
        {
            stride = windows.Length > 0 ? 1 : 2;
            bool Filmed(float second) => windows.Length == 0 || windows.Any(w => second >= w.From - .001f && second < w.To - .001f);
            Herd();
            foreach (var machine in orders.Keys) machine.Settings.Clear();
            stroll.Clear();
            posing = true;
            var h = new Harmony("umanamente.rfe.tests.promo");
            HarmonyMethod Hook(string name) => new(typeof(PromoFactory),name);
            var collect = AccessTools.PropertyGetter(typeof(Building_CompHarvester),"ScannerCells");
            far.Clear();
            far.AddRange(poses.Keys.Select(p => p.Position));
            h.Patch(collect,postfix: Hook(nameof(ReachFar)));
            // In the mod a station serves all its animals at once. In the film they take turns.
            var work = AccessTools.Method(typeof(Building_CompHarvester),nameof(Building_CompHarvester.TickRare));
            var tool = AccessTools.Method(AccessTools.TypeByName("ProjectRimFactory.AnimalStation.HarvestTool"),"Draw");
            h.Patch(work,prefix: Hook(nameof(OnlyInTurn)));
            h.Patch(tool,prefix: Hook(nameof(OwnAge)));
            var print = AccessTools.Method(typeof(PRFGameComponent),"TryPrintMemorial");
            h.Patch(print,prefix: Hook(nameof(Destined)));
            h.Patch(AccessTools.Method(typeof(GenPath),"ShouldNotEnterCell"),postfix: Hook(nameof(StayBeside)));
            TakeTurns();
            // The animals fall out of step with each other, and wool and milk reach the workshops before the first picture.
            waiting.Clear();
            // The long wait before filming has crowded the belts of the workshops. They start empty, without corn and rice.
            var crops = new[] { Machine<Arm>(-18,-9),Machine<Arm>(-9,-9) };
            var extraction = AccessTools.Property(typeof(Arm),"ExtractionEnabled");
            foreach (var arm in crops) extraction.SetValue(arm,false);
            foreach (var cell in Rect(-22,0,8,3).Cells.Concat(Rect(-18,-8,-18,-1).Cells).Concat(Rect(-9,-8,-9,-1).Cells))
                cell.GetFirstThing<Building_BeltConveyor>(Map)?.Carrying()?.Destroy();
            for (int i = 0; i < 90; i++) { Advance(10); Direct(10); Reload(); if (i > 40) Replenish(); if (i % 30 == 0) yield return 0; }
            if (Lived) Settle();
            cowboy.jobs.StopAll();
            cowboy.Position = Cell(-63,1);
            cowboy.Notify_Teleported();
            // One sheep walks to the middle of the first picture, far outside the usual range of the machine.
            star = orders[house].Peek();
            star.jobs.StopAll();
            star.Position = Cell(-62,-2);
            star.Notify_Teleported();
            herd[herd.FindIndex(e => e.Pawn == star)] = new(star,Cell(-60,0),0);
            poses[star] = Rot4.East;
            var walk = JobMaker.MakeJob(JobDefOf.Goto,Cell(-60,0));
            walk.locomotionUrgency = LocomotionUrgency.Amble;
            star.jobs.StartJob(walk,JobCondition.InterruptForced);
            // The whole herd is already on the move in the first picture.
            for (int i = 0; i < 27; i++) { Direct(2); Advance(2); }
            // Some sheep are slower than others. The machine takes this one at 1.9 seconds, and until then it must stand still.
            for (int i = 0; i < 150 && Remaining(star) > 90; i++) { Direct(2); Advance(2); }
            Report($"The first sheep arrives in {Remaining(star):F0} ticks");
            var reach = AccessTools.Method(typeof(Building_BaseRange<Pawn>),"GetTargetCells");
            var pace = AccessTools.Method(typeof(Building_Slaughterhouse),"TryStartWorking");
            h.Patch(reach,postfix: Hook(nameof(ReachStar)));
            h.Patch(pace,postfix: Hook(nameof(SlowArm)));
            // The picture is as high as the house, so that no machine is cut off. The pass over the workshops stays level and keeps one zoom, also on the way out of the food hall. Hardware AV1 decoders of some phones drop frames when the whole picture also moves up or down or changes its scale.
            var camera = new PromoCamera((0,-60,1.6f,5),(4.6f,-60,1.6f,5),(6.8f,-39,.2f,7.1f),(13.8f,-39,.2f,7.1f),
                (15.6f,-5.5f,0,12.5f),(20.5f,-5.5f,0,12.5f),
                (22.6f,27,0,12.5f),(27.4f,39,0,12.5f),(32.4f,53.5f,0,12.5f),(37.4f,68,0,12.5f),(42.6f,82,0,12.5f),(44.6f,82,0,12.5f));
            h.Patch(AccessTools.Method(typeof(GenCelestial),nameof(GenCelestial.CurCelestialSunGlow)),postfix: Hook(nameof(Sunset)));
            // Builders and other people without work gather at the wall of the food hall, because the house is closed to them. They wait outside the picture.
            foreach (var p in Map.mapPawns.FreeColonistsSpawned.Where(p => p != cowboy && !guests.Any(g => g.Person == p) && Rect(-28,-9,8,13).Contains(p.Position)).ToArray())
            {
                p.jobs.StopAll();
                p.Position = Cell(18,-20);
                p.Notify_Teleported();
                p.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait,100000),JobCondition.InterruptForced);
            }
            var carcasses = new Queue<float>([6]);
            foreach (int wait in stage.Roll(take,camera,Cue,stride,Cut,Filmed)) yield return wait;
            // Hard cuts follow. Each scene lasts four bars of the music.
            float start = Cut;
            foreach (var scene in Scenes)
            {
                foreach (int wait in stage.Settle(scene.At(0))) yield return wait;
                float offset = start;
                foreach (int wait in stage.Roll(take,scene,second => Cue(offset + second),stride,null,second => Filmed(offset + second))) yield return wait;
                start += scene.Length;
            }
            h.Unpatch(reach,HarmonyPatchType.All,h.Id);
            h.Unpatch(pace,HarmonyPatchType.All,h.Id);
            h.Unpatch(collect,HarmonyPatchType.All,h.Id);
            h.Unpatch(work,HarmonyPatchType.All,h.Id);
            h.Unpatch(tool,HarmonyPatchType.All,h.Id);
            h.Unpatch(print,HarmonyPatchType.All,h.Id);
            turns.Clear();
            foreach (var arm in crops) extraction.SetValue(arm,true);
            release = 0;
            star = null;
            glow = null;
            breeze = 1;
            stride = 2;

            void Cue(float second)
            {
                Direct(stride);
                if (!cowboy.pather.Moving) cowboy.Rotation = Rot4.South;
                clock = second;
                // The wind drops as the camera leaves the cowboy. Swaying grass would give the video decoders of phones more work.
                breeze = Mathf.Clamp01((4.7f - second) / .4f);
                Mingle();
                Replenish();
                Reload();
                HoldArm();
                Prepare();
                Charge();
                // The meat grinder already has work when the camera arrives. Carcasses of the pasture come later.
                if (carcasses.Count > 0 && second > carcasses.Peek() && Carcass(-21)) carcasses.Dequeue();
                // An animal in the middle of a step would jump back to its cell.
                if (second > 1.9f && star != null && (!star.pather.Moving || Holding(house) == star)) Slaughter(house);
                if (second <= 4.5f) return;
                if (second > 7) posing = false;
                star = null;
                Slaughter();
            }
        }

        /// <summary>The camera leaves the lived-in base here. The moment is on the beat of the music, which has 120 beats per minute.</summary>
        private const float Cut = 38;

        /// <summary>First seconds of the later scenes.</summary>
        private const float Hall = Cut + 16, Crops = Cut + 32, Houses = Cut + 40;

        /// <summary>From the mine to the furnaces, the loading yard, the fields and the building site. The first two last eight bars, the others four.</summary>
        private static readonly PromoCamera[] Scenes =
        [
            new((0,-57,28.2f,7.8f),(3.5f,-53,28.2f,7.8f),(12.5f,8,25.6f,8.9f),(16,14.5f,25.6f,8.9f)),
            new((0,84.5f,-3.6f,9),(16,87,-4.4f,7.6f)),
            new((0,-9,-15,8.6f),(8,-3,-15.5f,7.6f)),
            // As fast as a wagon with one engine upgrade, which stays at its place in the picture.
            new((0,43.5f,-27.4f,10.4f),(8,57.9f,-27.4f,10.4f)) { Steady = true },
            Greenery,
            Ascent
        ];

        private readonly HashSet<string> ready = [];

        /// <summary>Gets each later scene going before the camera cuts to it.</summary>
        private void Prepare()
        {
            Smelting();
            Print();
            if (clock > Cut - 2 && ready.Add("outlet") && exit != null) Leave(exit,12);
            // Crowded belts would stand still. A looser row of goods keeps moving.
            if (clock > Hall - .05f && ready.Add("storage")) Thin(Rect(62,-13,86,12),.5f);
            if (clock > Cut - 7 && ready.Add("mine")) Thin(Rect(-68,20,35,33),.65f);
            if (clock > Cut - 2.5f && ready.Add("shafts")) Thin(Rect(-68,31,-11,31),.6f);
            var view = Scenes[0].At(Mathf.Max(0,clock - Cut));
            float edge = view.X + view.Zoom * 16 / 9 + 1;
            // The furnaces have work when they come into the picture.
            if (clock > Cut - 1)
                foreach (int x in new[] { -4,3,9,15,21 })
                    if (edge < x && Cell(x,29).GetFirstItem(Map) == null) Item("ChunkSlagSteel",1,x,29);
            Load();
            Evening();
            if (clock > Crops - 8 && ready.Add("fields"))
            {
                foreach (var crop in fields.SelectMany(f => f.Cells).SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToArray()) crop.Destroy();
                Ripen();
            }
            if (clock > Houses - 5 && ready.Add("site"))
            {
                StartWork();
                // Only the builders come to the site. Other people would cross the road between the wagons.
                foreach (var p in Map.mapPawns.FreeColonistsSpawned.Where(p => !builders.Contains(p))) p.workSettings?.SetPriority(WorkTypeDefOf.Construction,0);
            }
            if (clock > Houses - .5f && ready.Add("road"))
                foreach (var p in Map.mapPawns.FreeColonistsSpawned.Where(p => !builders.Contains(p) && Rect(22,-42,76,-14).Contains(p.Position)).ToArray())
                {
                    Report($"No place for {p.LabelShort} at {p.Position - Origin}: {p.CurJobDef?.defName}");
                    p.jobs.StopAll();
                    p.Position = Cell(18,-20);
                    p.Notify_Teleported();
                }
            // Without this builders look for repairs all over the base and cross the other scenes.
            if (clock < Houses - 3)
                foreach (var p in builders)
                    if (p.CurJobDef != JobDefOf.Wait) p.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait,100000),JobCondition.InterruptForced);
            if (clock > Houses - 3) Construct();
            Drive();
        }

        /// <summary>Lanes of the road above the building site. The number of engine upgrades gives each wagon its own speed.</summary>
        private static readonly (string Name,int X,int Z,int Goal,int Lane,int Engines,string Goods)[] Convoy =
        [
            ("RFE_WagonPlatform",46,-20,68,-20,0,"BlocksMarble"),("RFE_WagonCaravan",40,-23,68,-21,1,"BlocksLimestone"),("RFE_WagonCourier",57,-23,74,-23,0,"BlocksSlate"),
            ("RFE_WagonCourier",73,-18,42,-18,2,"Plasteel"),("RFE_WagonCaravan",53,-25,29,-25,0,"BlocksGranite")
        ];
        private readonly List<(Wagon Wagon,IntVec3 Goal)> convoy = [];

        /// <summary>Wagons of each kind pass the building site in both directions.</summary>
        private void Drive()
        {
            if (clock > Houses - 7 && ready.Add("convoy"))
            {
                // Nobody steps on the road.
                foreach (var cell in Rect(24,-25,76,-18)) works[cell] = false;
                // The parked wagons of the site are no floor either.
                foreach (var wagon in Map.listerBuildings.AllBuildingsColonistOfClass<Wagon>())
                    foreach (var cell in wagon.OccupiedRect()) works[cell] = false;
                foreach (var (name,x,z,goal,lane,engines,goods) in Convoy)
                {
                    Sweep(x,z,goal,lane);
                    // Every trip has its own rows, because a wagon claims the whole way when it departs.
                    var side = goal > x ? Rot4.East : Rot4.West;
                    int row = 2 * z - (GenAdj.OccupiedRect(Cell(x,z),side,ThingDef.Named(name).size).minZ - Origin.z);
                    var wagon = Put<Wagon>(name,x,row,side);
                    AccessTools.Field(typeof(Wagon),"Enabled").SetValue(wagon,false);
                    var parts = Entries(wagon,"Installed");
                    for (int i = 0; i < engines; i++) parts.Add(Enum.Parse(parts.GetType().GetGenericArguments()[0],"Engine"));
                    // Nobody unloads it: there is no better storage, and the houses need other materials.
                    wagon.settings.Priority = StoragePriority.Critical;
                    // A caravan with more stacks than its capacity does not depart.
                    foreach (var cell in wagon.OccupiedRect().Cells.Take(name == "RFE_WagonPlatform" ? 4 : 2))
                    {
                        var stack = ThingMaker.MakeThing(ThingDef.Named(goods));
                        stack.stackCount = stack.def.stackLimit;
                        GenSpawn.Spawn(stack,cell,Map);
                    }
                    convoy.Add((wagon,Cell(goal,row + lane - z)));
                }
            }
            Manoeuvre();
            if (clock > Houses - 3 && ready.Add("departure"))
            {
                foreach (var (_,x,z,goal,lane,_,_) in Convoy) Sweep(x,z,goal,lane);
                foreach (var (wagon,goal) in convoy)
                {
                    trips[wagon] = (goal,wagon.Rotation,clock + .3f);
                    Order(wagon,goal);
                }
            }
            foreach (var (wagon,_) in convoy) Drive(wagon);

            void Sweep(int x,int z,int goal,int lane)
            {
                foreach (var cell in Rect(Math.Min(x,goal) - 2,z,Math.Max(x,goal) + 2,z == -20 ? z + 1 : lane))
                    if (cell.GetEdifice(Map) is not Wagon)
                        foreach (var thing in cell.GetThingList(Map).Where(t => t is Filth || t.def.category == ThingCategory.Item).ToArray()) thing.Destroy();
            }
        }

        private void Thin(CellRect area,float share)
        {
            foreach (var cell in area)
                if (Rand.Chance(share)) cell.GetFirstThing<Building_BeltConveyor>(Map)?.Carrying()?.Destroy();
        }

        /// <summary>Two builders work on each house. Drones have already brought material, and the first part of the work is done.</summary>
        private void Construct()
        {
            if (ready.Add("materials"))
                foreach (var plan in Map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).OfType<Blueprint_Build>()
                    .Where(b => b.def.entityDefToBuild is ThingDef && (b.Position.x + b.Position.z) / 3 % 2 == 0).ToArray())
                    if (plan.TryReplaceWithSolidThing(builders[0],out var solid,out _) && solid is Frame begun)
                        foreach (var need in begun.TotalMaterialCost())
                        {
                            var goods = ThingMaker.MakeThing(need.thingDef);
                            goods.stackCount = need.count;
                            begun.resourceContainer.TryAdd(goods);
                        }
            if (ready.Add("builders"))
                for (int i = 0; i < builders.Count; i++)
                {
                    var p = builders[i];
                    Report($"{p.LabelShort} at {p.Position - Origin}: {p.CurJobDef?.defName}, {p.MentalStateDef?.defName}");
                    foreach (var need in p.needs.AllNeeds) need.CurLevelPercentage = 1f;
                    p.jobs.StopAll();
                    p.Position = Cell(new[] { 33,30,50,46,65,64,39,54,66,70 }[i],new[] { -34,-29,-35,-29,-33,-29,-31,-33,-37,-31 }[i]);
                    p.Notify_Teleported();
                }
            var frames = Map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame).OfType<Frame>().Where(f => f.IsCompleted()).ToList();
            foreach (var p in builders)
            {
                if (p.CurJobDef == JobDefOf.FinishFrame || p.CurJobDef == JobDefOf.HaulToContainer) continue;
                var frame = frames.Where(f => f.Position.InHorDistOf(p.Position,12) && p.CanReserveAndReach(f,PathEndMode.Touch,Danger.Some))
                    .OrderBy(f => f.Position.DistanceToSquared(p.Position)).FirstOrDefault();
                if (frame == null) continue;
                frame.workDone = Mathf.Max(frame.workDone,frame.WorkToBuild * .8f);
                var job = JobMaker.MakeJob(JobDefOf.FinishFrame,frame);
                p.jobs.StartJob(job,JobCondition.InterruptForced);
            }
        }

        /// <summary>
        /// Milk and chemfuel leave the milker at the same moment, and one of them lands beside the belt.
        /// It follows on the belt as soon as there is room.
        /// </summary>
        private void Reload()
        {
            foreach (var spill in GenAdj.CellsAdjacent8Way(new TargetInfo(Cell(-34,-2),Map)).SelectMany(c => c.GetThingList(Map))
                .Where(t => (t.def.defName is "Chemfuel" or "Milk") && t.Position.GetFirstThing<Building_BeltConveyor>(Map) == null).ToArray())
            {
                spill.DeSpawn();
                waiting.Enqueue(spill);
            }
            if (waiting.Count > 0 && Cell(-34,-2).GetFirstThing<Building_BeltConveyor>(Map) is { } belt && belt.Carrying() == null && Cell(-34,-2).GetFirstItem(Map) == null)
                GenSpawn.Spawn(waiting.Dequeue(),Cell(-34,-2),Map);
        }

        private readonly Queue<Thing> waiting = new();

        /// <summary>Puts a dead sheep on the main belt outside the picture.</summary>
        private bool Carcass(int x)
        {
            if (Cell(x,0).GetFirstItem(Map) != null) return false;
            var sheep = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Sheep"),Faction.OfPlayer));
            GenSpawn.Spawn(sheep,Cell(x,2),Map);
            sheep.Kill(null);
            var corpse = sheep.Corpse;
            corpse.DeSpawn();
            GenSpawn.Spawn(corpse,Cell(x,0),Map);
            return true;
        }

        private static Pawn star;
        private static readonly List<IntVec3> far = [];

        /// <summary>The shearer takes only sheep and the milker only cows, so both may share the list.</summary>
        private static void ReachFar(ref IEnumerable<IntVec3> __result) => __result = far;

        private sealed class Turn
        {
            internal Building_CompHarvester Station;
            internal Pawn Animal;
            internal int Next;
        }

        private readonly List<Turn> turns = [];
        private static readonly Dictionary<object,int> begun = [];
        private static readonly int ToolTime = (int)AccessTools.Field(AccessTools.TypeByName("ProjectRimFactory.AnimalStation.ShearMotion"),"Duration").GetRawConstantValue();
        private static bool inTurn;

        /// <summary>Spreads the animals of each station over the usual cycle of 250 ticks.</summary>
        private void TakeTurns()
        {
            turns.Clear();
            begun.Clear();
            var fits = AccessTools.Method(typeof(Building_CompHarvester),"CompValidator");
            int shift = 0;
            foreach (var station in Map.listerBuildings.AllBuildingsColonistOfClass<Building_CompHarvester>())
            {
                var own = poses.Keys.Where(p => p.AllComps.OfType<CompHasGatherableBodyResource>().Any(c => (bool)fits.Invoke(station,[c]))).ToArray();
                for (int i = 0; i < own.Length; i++)
                    turns.Add(new() { Station = station,Animal = own[i],Next = Find.TickManager.TicksGame + shift + i * GenTicks.TickRareInterval / own.Length });
                shift += 31;
            }
        }

        /// <summary>Runs the usual cycle of a station for one animal. The tools of the other animals keep moving.</summary>
        private void Harvest()
        {
            int tick = Find.TickManager.TicksGame;
            foreach (var turn in turns.Where(t => t.Next <= tick && t.Station.Spawned && t.Animal.Spawned))
            {
                turn.Next += GenTicks.TickRareInterval;
                var tools = (System.Collections.IList)AccessTools.Field(typeof(Building_CompHarvester),"tools").GetValue(turn.Station);
                var busy = tools.Cast<object>().Where(t => begun.TryGetValue(t,out int start) && tick - start < ToolTime).ToArray();
                var all = far.ToArray();
                far.Clear();
                far.Add(turn.Animal.Position);
                inTurn = true;
                try { turn.Station.TickRare(); }
                finally { inTurn = false; far.Clear(); far.AddRange(all); }
                foreach (object tool in tools) begun[tool] = tick;
                foreach (object tool in busy) tools.Add(tool);
            }
        }

        private static bool OnlyInTurn() => inTurn;

        private static bool OwnAge(object __instance,ref int age)
        {
            if (begun.TryGetValue(__instance,out int start)) age = Find.TickManager.TicksGame - start;
            return age < ToolTime;
        }

        private static void ReachStar(object __instance,ref IEnumerable<IntVec3> __result)
        {
            if (star is { Spawned: true } && __instance is Building_Slaughterhouse { Rotation.AsInt: 3 }) __result = [star.Position];
        }

        /// <summary>Moment of the film when the claw closes on the sheep. The music has its cue there.</summary>
        private const float Grab = 3.92f;
        private static float clock;

        /// <summary>
        /// Length of the first way of the arm in ticks. The claw closes after 12 of its 36 parts, on the cue of the music.
        /// </summary>
        private const int Reach = 213;
        private static int release;

        private static void SlowArm(bool __result,Pawn target,ref float workAmount)
        {
            if (!__result || star == null || target != star) return;
            workAmount = Reach + 120;
            release = Find.TickManager.TicksAbs + Mathf.RoundToInt((Grab - clock) * 60 - Reach * 12 / 36f);
            Report($"The arm is ready at {clock:F2} s and starts {release - Find.TickManager.TicksAbs} ticks later");
        }

        /// <summary>The arm waits outside the picture until its cue.</summary>
        private void HoldArm()
        {
            if (release == 0 || Holding(house) == null) return;
            AccessTools.Field(house.GetType(),"workStartTick").SetValue(house,release);
            release = 0;
        }

        /// <summary>One move along the main belt from the pasture to the building site.</summary>
        internal IEnumerable<int> Walkthrough()
        {
            Herd();
            var camera = new PromoCamera((0,-26,0,8),(4,-20,0,8),(9,-13,3,6.5f),(14,-6,3.5f,6.5f),(19,1,-3,7),(24,-1,-12,8),(29,7,0,8),
                (34,15,1,8),(39,11,11,8),(45,31,7,8.5f),(50,37,-1,9),(56,0,-1,25),(60,0,-1,25));
            foreach (int wait in stage.Roll("tour",camera,_ =>
            {
                Direct(2);
                Slaughter();
                if (FilmTick % 200 < 2) Replenish();
            })) yield return wait;
        }
    }
}
