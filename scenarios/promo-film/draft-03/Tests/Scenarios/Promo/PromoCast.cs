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
            scientist = Person("Ada",20,-14,WorkTypeDefOf.Research);
            foreach (var (name,x,z) in new[] { ("Boris",34,-34),("Chen",36,-30),("Dara",44,-35),("Emil",53,-36),("Fay",58,-31),("Goran",62,-35) })
                builders.Add(Person(name,x,z,WorkTypeDefOf.Construction));
            foreach (var (name,x,z) in new[] { ("Hana",-14,-23),("Ivo",26,-1),("Jun",44,-1),("Kira",28,12) }) Person(name,x,z,WorkTypeDefOf.Hauling);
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
            foreach (var cell in fields.SelectMany(f => f.Cells))
                foreach (var crop in cell.GetThingList(Map).Where(t => t.def.category == ThingCategory.Item).ToArray()) crop.Destroy();
            Ripen();
            foreach (var filth in Map.listerThings.ThingsInGroup(ThingRequestGroup.Filth).ToArray()) filth.Destroy();
            // The last herd has grazed the pasture bare.
            foreach (var cell in Rect(-79,-12,-25,12))
            {
                if (cell.GetTerrain(Map).fertility < .9f || cell.GetEdifice(Map) != null || cell.GetFirstItem(Map) != null) continue;
                if (cell.GetPlant(Map) is not { } turf) Grow("Plant_Grass",cell,Rand.Range(.85f,1f));
                else if (!turf.def.plant.IsTree) turf.Growth = Mathf.Max(turf.Growth,.85f);
            }
            // Every machine faces its own part of the pasture.
            orders[house] = new([Add("Sheep",-51,2,0,true),Add("Cow",-50,3,0,true),Add("Sheep",-49,1,0,true),Add("Cow",-51,1,0,true)]);
            orders[houseNorth] = new([Add("Cow",-41,7,0,true),Add("Sheep",-39,8,0,true),Add("Sheep",-41,9,0,true)]);
            orders[bunkerNorth] = new([Add("Boomalope",-36,7,0,true),Add("Boomalope",-35,9,0,true)]);
            orders[bunker] = new([Add("Toxalope",-28,2,0,true),Add("Boomalope",-27,4,0,true),Add("Toxalope",-27,1,0,true)]);
            foreach (var (kind,x,z) in new[] { ("Sheep",-51,9),("Sheep",-46,10),("Cow",-51,-4),("Cow",-49,-10),("Cow",-31,10),("Boomalope",-44,-11),
                ("Boomalope",-50,7),("Toxalope",-27,-10),("Sheep",-36,-11),("Cow",-31,-10),("Sheep",-27,10),("Sheep",-41,-9),("Boomalope",-27,-5) }) Add(kind,x,z,2);
            // The west belongs to the grazing herd of the first shot.
            foreach (var (kind,x,z) in new[] { ("Sheep",-54,4),("Cow",-55,-2),("Boomalope",-56,5),("Cow",-63,3),("Sheep",-61,-2),("Boomalope",-64,0),("Sheep",-59,-3),
                ("Cow",-68,5),("Cow",-70,-1),("Sheep",-67,-3),("Boomalope",-76,3),("Sheep",-75,8),("Cow",-74,-1),("Sheep",-66,9),("Cow",-59,9),("Sheep",-62,-8),("Boomalope",-57,-10),("Toxalope",-77,-11) }) Add(kind,x,z,2);
            // Animals stand on several sides of each harvester.
            foreach (var (kind,x,z) in new[] { ("Sheep",-45,-1),("Sheep",-42,-2),("Sheep",-44,-3),("Cow",-41,-1),("Cow",-38,-2),("Cow",-40,-3),
                ("Sheep",-37,-1),("Cow",-36,-3),("Cow",-34,-1),("Boomalope",-33,-4),("Sheep",-30,-2),("Cow",-31,-4),("Cow",-29,-4) }) Add(kind,x,z,0);

            Pawn Add(string kind,int x,int z,int radius,bool chosen = false)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),Faction.OfPlayer,
                    fixedBiologicalAge: 3,fixedChronologicalAge: 3));
                pawn.health.RemoveAllHediffs();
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
            // Nobody may attack the filmed base.
            foreach (var enemy in Map.mapPawns.AllPawnsSpawned.Where(p => p.HostileTo(Faction.OfPlayer)).ToArray())
            {
                Report("Removed " + enemy.kindDef.defName + " at " + (enemy.Position - Map.Center) + " " + enemy.Faction?.Name);
                enemy.Destroy();
            }
            // Lightning can start a fire that calls the builders away.
            foreach (var fire in Map.listerThings.ThingsOfDef(ThingDefOf.Fire).ToArray()) fire.Destroy();
            if (Map.weatherManager.curWeather.defName != "Clear") Map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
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

        /// <summary>Wool and milk are ready again. The machines collect them at their next check.</summary>
        private void Replenish()
        {
            foreach (var comp in herd.SelectMany(e => e.Pawn.AllComps.OfType<CompHasGatherableBodyResource>()))
                AccessTools.Field(typeof(CompHasGatherableBodyResource),"fullness").SetValue(comp,1f);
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
        internal IEnumerable<int> Intro()
        {
            Herd();
            stroll.Clear();
            cowboy.jobs.StopAll();
            cowboy.Position = Cell(-60,1);
            cowboy.Notify_Teleported();
            foreach (var cell in new[] { Cell(-58,2),Cell(-57,1),Cell(-58,3) }) stroll.Enqueue(cell);
            // The first machine stands just outside the right edge of the first picture.
            var camera = new PromoCamera((0,-56.5f,2,5.1f),(9.5f,-56.5f,2,5.1f),(14,-38.5f,2.3f,5.6f),(24,-38.5f,2.3f,5.6f));
            foreach (int wait in stage.Roll("intro",camera,second =>
            {
                Direct(2);
                if (second > 5) Slaughter(house);
                if (second > 11.5f) Slaughter();
                if (second > 10) Replenish();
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
                Slaughter();
                if (FilmTick % 200 < 2) Replenish();
            })) yield return wait;
        }
    }
}
