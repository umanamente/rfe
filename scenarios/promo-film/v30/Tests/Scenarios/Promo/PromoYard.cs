using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>The loading yard in the storage hall: wagons, transfer arms, porters and drones.</summary>
    private sealed partial class PromoFactory
    {
        private readonly List<Arm> bayArms = [], trainArms = [];
        private readonly List<Building_Storage> buffers = [];
        private readonly List<Pawn> porters = [];
        private Building_Storage yardCrate;
        private Wagon lorry, train, van;

        /// <summary>
        /// The storage fills its last crate by belt. An arm and a second belt bring the goods to a buffer,
        /// and arms load two wagons from there. The third wagon draws from the storage without wires.
        /// </summary>
        private void LoadingYard()
        {
            // A wide gate in the lower wall and a road that leads away from it.
            foreach (var cell in Rect(35,-24,45,-11))
            {
                foreach (var thing in cell.GetThingList(Map).Where(t => t is not Pawn).ToArray()) if (!thing.Destroyed) thing.Destroy();
                Map.roofGrid.SetRoof(cell,null);
                Map.areaManager.NoRoof[cell] = true;
            }
            foreach (var cell in Rect(36,-10,44,-10)) cell.GetEdifice(Map)?.Destroy();
            Floor("Concrete",35,-24,45,-11);
            Floor("PRF_StripedTileLeft",36,-10,44,-10);
            Floor("Concrete",35,-9,44,-1);
            Floor("PRF_StripedTileLeft",37,-8,37,-4);
            Floor("PRF_StripedTileLeft",42,-8,42,-4);

            Haul(43,0,Rot4.South,false);
            Line("II",[(43,-1),(41,-1)]);
            buffers.Add(Crate(40,-3,"PRF_SteelCrate_II",10,"Steel","ComponentIndustrial"));
            Put<Building_BeltConveyor>("PRF_Conveyor_Simple_II",40,-1,Rot4.South);
            foreach (int x in new[] { 40,41 }) Haul(x,-4,Rot4.South,false);
            buffers.Add(Crate(40,-6,"PRF_SteelCrate_II",12,"Steel","ComponentIndustrial"));
            bayArms.Add(Haul(42,-6,Rot4.East,true,"Steel"));
            bayArms.Add(Haul(42,-5,Rot4.East,true,"ComponentIndustrial"));
            trainArms.Add(Haul(39,-6,Rot4.West,true,"Steel"));
            trainArms.Add(Haul(39,-5,Rot4.West,true,"ComponentIndustrial"));
            foreach (var arm in bayArms.Concat(trainArms)) Work(arm,false);

            yardCrate = Crate(27,-5,"PRF_WoodCrate_II",0);
            yardCrate.settings.filter.SetAllowAll(null);
            foreach (var (x,z) in new[] { (24,-6),(34,-9),(37,-2) })
                if (Cell(x,z).GetEdifice(Map) == null)
                {
                    var reach = Put<Building_DroneStation>("PRF_MiniHelper",x,z).GetComp<CompPowerWorkSetting>();
                    reach.SupplyPowerForRange = reach.MaxPowerForRange;
                }
            Set("PRF_SmartHopper",35,-6);
            Visit(("Vera",41,-7),("Gleb",35,-7),("Dina",33,-3));
            Later(() => porters.AddRange(guests.Skip(guests.Count - 3).Select(g => g.Person)));

            Arm Haul(int x,int z,Rot4 heading,bool single,params string[] allowed)
            {
                var arm = Put<Arm>("PRF_SimplePuller_II",x,z,heading);
                if (allowed.Length > 0) arm.settings.filter.SetDisallowAll(); else arm.settings.filter.SetAllowAll(null);
                foreach (string name in allowed) arm.settings.filter.SetAllow(ThingDef.Named(name),true);
                arm.TakeSingleItems = single;
                Work(arm,true);
                return arm;
            }
        }

        private static void Work(Arm arm,bool on) => AccessTools.Property(typeof(Arm),"ExtractionEnabled").SetValue(arm,on);

        /// <summary>The yard scene. Wagons get orders, porters get loads, and everything else runs by itself.</summary>
        private void Load()
        {
            if (yardCrate == null) return;
            if (clock > Hall - 6 && ready.Add("yard"))
            {
                foreach (var cell in Rect(91,-21,99,-4)) Tidy(cell);
                lorry = Park("RFE_WagonPlatform",98,-6,Rot4.South);
                van = Park("RFE_WagonCourier",91,-6,Rot4.South);
                train = Park("RFE_WagonCaravan",93,-20,Rot4.North);
                Entries(van,"Links").Add(new SupplyLink { Store = store });
                Demand(van,("Steel",75),("ComponentIndustrial",50));
                Demand(lorry,("Steel",75),("ComponentIndustrial",50),("BlocksMarble",150));
                // People and arms load the caravan, so its wireless link is off.
                AccessTools.Field(typeof(Wagon),"Wireless").SetValue(train,false);
                // It takes nothing before it arrives. A reserved wagon does not depart.
                AccessTools.Field(typeof(Wagon),"Enabled").SetValue(train,false);
                AccessTools.Method(typeof(Wagon),"Changed").Invoke(train,[]);
            }
            if (clock > Hall - 1.5f && ready.Add("loose"))
            {
                Leave(exit,12);
                foreach (var crate in buffers) Leave(crate,8);
                Leave(yardCrate,0);
                foreach (var (x,z) in new[] { (95,-9),(96,-9),(95,-8),(96,-8) }) { Tidy(Cell(x,z)); Item("BlocksMarble",75,x,z); }
                string[] goods = ["Steel","Cloth","Plasteel","WoodLog","BlocksSlate","ComponentIndustrial"];
                foreach (var (x,z) in new[] { (81,-9),(82,-9),(81,-7),(83,-7),(86,-5),(85,-4),(85,-3),(88,-8),(89,-7),(87,-9),(80,-8),(84,-6) })
                    if (Cell(x,z).Standable(Map) && Cell(x,z).GetFirstItem(Map) == null) Item(goods[(x + 20 - z) % goods.Length],25,x,z);
            }
            if (clock > Hall - 1 && ready.Add("bay")) foreach (var arm in bayArms) Work(arm,true);
            if (clock > Hall - .5f && ready.Add("train")) Send(train,93,-7,Rot4.North);
            if (clock > Hall + 2 && train is { Spawned: true } && train.OccupiedRect().Contains(Cell(93,-6)) && ready.Add("train arms"))
            {
                Demand(train,("Steel",75),("ComponentIndustrial",50));
                foreach (var arm in trainArms) Work(arm,true);
            }
            if (clock > Hall + 6.5f && ready.Add("bay closed")) foreach (var arm in bayArms) Work(arm,false);
            if (clock > Hall + 7.5f && ready.Add("lorry")) Send(lorry,98,-20,Rot4.South);
            // A porter who comes too late drops the load. The way of the wagon stays free.
            if (clock > Hall + 4 && clock < Crops && lorry != null)
                foreach (var cell in Rect(97,-21,99,-1))
                    if (cell.GetEdifice(Map) == null && !(lorry.Spawned && lorry.OccupiedRect().Contains(cell))) Tidy(cell);
            if (clock > Hall + 11 && ready.Add("van")) Send(van,91,-20,Rot4.South);
            if (clock > Hall - 1 && clock < Crops) Carry();
            Drive(lorry); Drive(train); Drive(van);
        }

        /// <summary>Stock targets of a wagon, as the player sets them in its window.</summary>
        private static void Demand(Wagon wagon,params (string Name,int Count)[] stock)
        {
            foreach (var (name,count) in stock)
                Entries(wagon,"Pins").Add(new StockPin { Material = ThingDef.Named(name),Minimum = count,Maximum = count });
            AccessTools.Field(typeof(Wagon),"Auto").SetValue(wagon,false);
            AccessTools.Field(typeof(Wagon),"Enabled").SetValue(wagon,true);
            AccessTools.Method(typeof(Wagon),"Changed").Invoke(wagon,[]);
        }

        /// <summary>Repeats an order that found no way: a person or a loose stack can block the goal for a moment.</summary>
        private void Drive(Wagon wagon)
        {
            if (wagon == null || !trips.TryGetValue(wagon,out var trip) || clock < trip.Next) return;
            var destination = (IntVec3)AccessTools.Field(typeof(Wagon),"Destination").GetValue(wagon);
            if (wagon.Spawned && wagon.OccupiedRect().Contains(trip.Goal)) { trips.Remove(wagon); return; }
            if (!wagon.Spawned) { trips[wagon] = (trip.Goal,trip.Side,clock + .5f); return; }
            foreach (var cell in GenAdj.OccupiedRect(trip.Goal,trip.Side,wagon.def.size).ExpandedBy(1))
                if (cell.GetEdifice(Map) == null) Tidy(cell);
            Report($"{wagon.def.defName} still waits at {clock:F1} s with {wagon.OccupiedRect().Cells.Sum(c => c.GetItemCount(Map))} stacks: {AccessTools.Field(typeof(Wagon),"Status").GetValue(wagon)}");
            var load = wagon.OccupiedRect();
            // A claim of a person or a drone on the wagon or its goods would hold it back.
            var claims = Map.reservationManager.ReservationsReadOnly.Where(r => load.Contains(r.Target.Cell)).Select(r => r.Claimant)
                .Concat(Map.mapPawns.AllPawnsSpawned.Where(p => load.Contains(p.Position) || p.CurJobDef == JobDefOf.HaulToCell && load.Contains(p.CurJob.targetB.Cell))).Distinct().ToArray();
            foreach (var claimant in claims)
            {
                Report($"{claimant.LabelShort} gives way: {claimant.CurJobDef?.defName} at {claimant.Position - Origin}");
                claimant.jobs?.EndCurrentJob(JobCondition.InterruptForced);
            }
            if (!destination.IsValid) Order(wagon,trip.Goal);
            trips[wagon] = (trip.Goal,trip.Side,clock + .2f);
        }

        private readonly Dictionary<Wagon,(IntVec3 Goal,Rot4 Side,float Next)> trips = [];

        private void Order(Wagon wagon,IntVec3 goal) =>
            AccessTools.Method(typeof(WagonFleet),"Order").Invoke(Map.GetComponent<WagonFleet>(),[wagon,goal]);

        private bool OnDuty(Pawn person) => clock > Hall - 1 && clock < Crops && porters.Contains(person);

        /// <summary>Porters fill the free half of the big wagon. Later they put the timber from the pallet into a crate.</summary>
        private void Carry()
        {
            bool open = clock < Hall + 4 && lorry is { Spawned: true };
            foreach (var person in porters)
            {
                if (person.CurJobDef == JobDefOf.HaulToCell) continue;
                var goals = open ? new[] { Cell(99,-6),Cell(99,-5) } : yardCrate.OccupiedRect().Cells.ToArray();
                var loads = (open ? Rect(95,-9,96,-8) : Rect(89,-4,91,-3)).Cells.Select(c => c.GetFirstItem(Map)).Where(t => t != null && person.CanReserveAndReach(t,PathEndMode.ClosestTouch,Danger.Some))
                    .OrderBy(t => t.Position.DistanceToSquared(person.Position));
                var load = loads.FirstOrDefault();
                var goal = goals.Where(c => person.CanReserveAndReach(c,PathEndMode.Touch,Danger.Some) && load != null &&
                    (c.GetItemCount(Map) < c.GetMaxItemsAllowedInCell(Map) || c.GetThingList(Map).Any(t => t.def == load.def && t.stackCount < t.def.stackLimit))).ToArray();
                if (load == null || goal.Length == 0)
                {
                    if (person.CurJobDef != JobDefOf.Wait) person.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait,240),JobCondition.InterruptForced);
                    continue;
                }
                var job = JobMaker.MakeJob(JobDefOf.HaulToCell,load,goal[0]);
                job.count = Mathf.Min(25,load.stackCount);
                job.haulMode = HaulMode.ToCellStorage;
                job.locomotionUrgency = LocomotionUrgency.Jog;
                person.jobs.StartJob(job,JobCondition.InterruptForced);
            }
        }

        private void Tidy(IntVec3 cell)
        {
            if (cell.GetEdifice(Map) != null) return;
            foreach (var thing in cell.GetThingList(Map).Where(t => t.def.category is ThingCategory.Item or ThingCategory.Plant).ToArray()) thing.Destroy();
        }

        private static System.Collections.IList Entries(Wagon wagon,string field) =>
            (System.Collections.IList)AccessTools.Field(typeof(Wagon),field).GetValue(wagon);

        /// <summary>A wagon whose lowest left cell is the given one. It obeys only the orders of the scenario.</summary>
        private Wagon Park(string name,int x,int z,Rot4 side)
        {
            var root = Root(name,x,z,side) - Origin;
            var wagon = Put<Wagon>(name,root.x,root.z,side);
            // Nobody unloads it: there is no better storage.
            wagon.settings.Priority = StoragePriority.Critical;
            var parts = Entries(wagon,"Installed");
            // Arms and porters bring more stacks than the basic hold takes, and an overloaded wagon does not depart.
            foreach (string part in new[] { "Engine","Engine","Jacks","Jacks","Receiver","Receiver","Hold","Hold","Hold" })
                parts.Add(Enum.Parse(parts.GetType().GetGenericArguments()[0],part));
            return wagon;
        }

        private IntVec3 Root(string name,int x,int z,Rot4 side)
        {
            var place = GenAdj.OccupiedRect(Cell(x,z),side,ThingDef.Named(name).size);
            return Cell(x,z) + Cell(x,z) - new IntVec3(place.minX,0,place.minZ);
        }

        private void Send(Wagon wagon,int x,int z,Rot4 side)
        {
            var goal = Root(wagon.def.defName,x,z,side);
            trips[wagon] = (goal,side,clock + .3f);
            Order(wagon,goal);
        }
    }
}
