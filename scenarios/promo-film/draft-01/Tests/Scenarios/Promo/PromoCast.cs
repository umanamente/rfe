using HarmonyLib;
using ProjectRimFactory.AnimalStation;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class PromoFactory
    {
        /// <summary>Keeps one grazing animal near its place, so that the picture stays composed.</summary>
        private sealed record Extra(Pawn Pawn,IntVec3 Home,int Radius);
        private readonly List<Extra> herd = [];
        private readonly Dictionary<Building_Slaughterhouse,Queue<Pawn>> orders = [];
        private readonly Queue<IntVec3> stroll = new();
        private Pawn cowboy, scientist;
        private bool rested;
        private readonly List<Pawn> builders = [];

        private void Crew()
        {
            cowboy = Person("Wyatt",-41,3);
            Dress(cowboy,"Apparel_Pants","Apparel_CollarShirt","Apparel_Duster","Apparel_CowboyHat");
            scientist = Person("Ada",28,-13,WorkTypeDefOf.Research);
            builders.Add(Person("Boris",37,-3,WorkTypeDefOf.Construction));
            builders.Add(Person("Chen",41,-4,WorkTypeDefOf.Construction));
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
            orders.Clear();
            foreach (var body in Map.listerBuildings.AllBuildingsColonistOfClass<Building_BeltConveyor>().Select(b => b.Carrying())
                .Concat(Map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse)).OfType<Corpse>().ToHashSet()) body.Destroy();
            // Harvests that the last clips left on the field would bury the plants.
            foreach (var cell in Rect(-20,-21,10,-9))
                foreach (var crop in cell.GetThingList(Map).Where(t => t.def.category == ThingCategory.Item).ToArray()) crop.Destroy();
            Ripen();
            foreach (var filth in Map.listerThings.ThingsInGroup(ThingRequestGroup.Filth).ToArray()) filth.Destroy();
            orders[house] = new([Add("Sheep",-31,5,0),Add("Cow",-28,4,0),Add("Sheep",-30,6,0)]);
            orders[bunker] = new([Add("Boomalope",-30,-6,0),Add("Toxalope",-28,-7,0),Add("Boomalope",-29,-5,0)]);
            foreach (var (kind,x,z) in new[] { ("Sheep",-42,6),("Sheep",-38,1),("Sheep",-36,7),("Cow",-40,-1),("Cow",-44,2),("Cow",-35,3),
                ("Boomalope",-34,0),("Boomalope",-43,8),("Boomalope",-39,-7),("Toxalope",-37,-9),("Sheep",-41,-10),("Cow",-36,-5) }) Add(kind,x,z,2);
            // Two animals stand beside each harvester.
            Add("Sheep",-34,10,0);
            Add("Sheep",-31,11,0);
            Add("Cow",-30,10,0);
            Add("Cow",-27,11,0);
            Add("Sheep",-33,-13,1);
            Add("Cow",-28,-12,1);

            Pawn Add(string kind,int x,int z,int radius)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),Faction.OfPlayer,
                    fixedBiologicalAge: 3,fixedChronologicalAge: 3));
                pawn.health.RemoveAllHediffs();
                GenSpawn.Spawn(pawn,Cell(x,z),Map,Rot4.Random);
                if (Cell(x,z).GetPlant(Map) == null) Grow("Plant_Grass",Cell(x,z),.8f);
                // Expecting animals are exempt from the quota, so only the chosen ones are taken.
                if (z is not (5 or 4 or 6 or -6 or -7 or -5) || x < -31) pawn.health.AddHediff(HediffDefOf.Pregnant).Severity = .05f;
                herd.Add(new(pawn,Cell(x,z),radius));
                return pawn;
            }
        }

        /// <summary>Runs before each filmed step. Animals graze, and a machine takes only the animal chosen for it.</summary>
        internal void Direct(int step)
        {
            herd.RemoveAll(e => e.Pawn.Destroyed || e.Pawn.Dead);
            foreach (var (pawn,home,radius) in herd)
            {
                if (!pawn.Spawned || pawn.CurJobDef == JobDefOf.Wait_MaintainPosture && Taken(pawn)) continue;
                if (pawn.needs.food != null) pawn.needs.food.CurLevelPercentage = .35f;
                if (pawn.needs.rest != null) pawn.needs.rest.CurLevelPercentage = 1f;
                // Animals with some room walk to another tuft now and then.
                bool move = radius > 0 && FilmTick / step % 90 == pawn.thingIDNumber % 90;
                if (!move && pawn.CurJobDef == JobDefOf.Ingest && pawn.CurJob.targetA.Cell.InHorDistOf(home,radius + 1.5f)) continue;
                var grass = GenRadial.RadialCellsAround(home,radius + .9f,true).Where(c => c.InBounds(Map)).Select(c => c.GetPlant(Map))
                    .Where(p => p != null && p.IngestibleNow && pawn.CanReserveAndReach(p,PathEndMode.Touch,Danger.None) && p.def.ingestible.foodType != FoodTypeFlags.Tree).ToList();
                if (grass.Count == 0)
                {
                    if (home.GetPlant(Map) == null) Grow("Plant_Grass",home,.8f);
                    continue;
                }
                pawn.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Ingest,grass.RandomElement()),JobCondition.InterruptForced);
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
                next = JobMaker.MakeJob(JobDefOf.Wait);
                next.expiryInterval = 90;
            }
            rested = !rested;
            cowboy.jobs.StartJob(next,JobCondition.InterruptForced);
        }

        private static Pawn Holding(Building_Slaughterhouse machine) =>
            (Pawn)AccessTools.Property(machine.GetType(),"Working").GetValue(machine);
        private bool Taken(Pawn pawn) => Holding(house) == pawn || Holding(bunker) == pawn;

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

        /// <summary>Wool and milk are ready again. The machines collect them at their next check.</summary>
        private void Replenish()
        {
            foreach (var comp in herd.SelectMany(e => e.Pawn.AllComps.OfType<CompHasGatherableBodyResource>()))
                AccessTools.Field(typeof(CompHasGatherableBodyResource),"fullness").SetValue(comp,1f);
        }

        /// <summary>Gives the drones work for the next pictures.</summary>
        private void Ripen()
        {
            foreach (var plant in new[] { rice,corn }.SelectMany(z => z.Cells).Select(c => c.GetPlant(Map)))
                if (plant != null && plant.LifeStage != PlantLifeStage.Sowing) plant.Growth = Rand.ChanceSeeded(.3f,plant.thingIDNumber ^ FilmTick) ? 1f : Mathf.Max(plant.Growth,.55f);
        }

        internal IEnumerable<int> Stills()
        {
            foreach (var (x,z,zoom) in new[] { (0f,-2f,27f),(-36f,0f,15f),(-14f,1f,10f),(2f,0f,10f),(16f,5f,13f),(33f,-2f,15f),(-2f,-14f,9f) })
                foreach (int wait in stage.Roll("stills",new PromoCamera((0,x,z,zoom)),_ => Direct(2))) yield return wait;
        }

        /// <summary>A quiet pasture, then the arm from outside the picture, then the machines themselves.</summary>
        internal IEnumerable<int> Intro()
        {
            Herd();
            stroll.Clear();
            cowboy.jobs.StopAll();
            cowboy.Position = Cell(-43,4);
            cowboy.Notify_Teleported();
            foreach (var cell in new[] { Cell(-39,3),Cell(-36,1),Cell(-38,5) }) stroll.Enqueue(cell);
            var camera = new PromoCamera((0,-35.4f,3.2f,5),(9.5f,-35.4f,3.2f,5),(13,-27.5f,4.3f,5.6f),(19,-27.5f,4.3f,5.6f),
                (22,-27.5f,-5.8f,5.6f),(33,-27.5f,-5.8f,5.6f),(37,-30.5f,10,4.6f),(46,-30.5f,10,4.6f));
            foreach (int wait in stage.Roll("intro",camera,second =>
            {
                Direct(2);
                if (second > 6) Slaughter(house);
                if (second > 21.5f) Slaughter(bunker);
                if (second > 36) Replenish();
            })) yield return wait;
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
                Slaughter(house);
                Slaughter(bunker);
                if (FilmTick % 200 < 2) Replenish();
            })) yield return wait;
        }
    }
}
