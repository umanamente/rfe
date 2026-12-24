using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>Ways of people between the machines, and two caravans that show how they steer.</summary>
    private sealed partial class PromoFactory
    {
        private Area_Allowed walkways;

        /// <summary>
        /// People could step over belts, ports and crates. In the film they keep to the floor between them.
        /// Workers who fill crates need an area with storage, because goods never go to a forbidden cell.
        /// </summary>
        private void Pave()
        {
            Map.areaManager.TryMakeNewAllowed(out walkways);
            Map.areaManager.TryMakeNewAllowed(out var aisles);
            Map.areaManager.TryMakeNewAllowed(out var loading);
            var planted = beds.SelectMany(b => b.Cells).ToHashSet();
            // The loading yard: wagons stop and drive here.
            var lanes = new[] { Rect(91,-21,91,-4),Rect(93,-21,93,-4),Rect(98,-21,99,-4) };
            foreach (var cell in Map.AllCells)
            {
                var devices = cell.GetThingList(Map).OfType<Building>().Where(Device).ToArray();
                aisles[cell] = devices.All(d => d is Building_Storage);
                loading[cell] = walkways[cell] = devices.Length == 0 && !planted.Contains(cell) && !lanes.Any(l => l.Contains(cell));
            }
            foreach (var cell in Map.AllCells)
                if (works[cell] && !aisles[cell]) works[cell] = false;
            foreach (var person in guests.Select(g => g.Person).Concat(researchers).Append(scientist))
                if (person?.playerSettings != null) person.playerSettings.AreaRestrictionInPawnCurrentMap = walkways;
            // Porters may also fill the crate and the free half of the wagon.
            if (yardCrate != null) foreach (var cell in yardCrate.OccupiedRect().Cells.Append(Cell(99,-6)).Append(Cell(99,-5))) loading[cell] = true;
            foreach (var person in porters) person.playerSettings.AreaRestrictionInPawnCurrentMap = loading;
            foreach (var person in miners.Select(m => m.Miner)) person.playerSettings.AreaRestrictionInPawnCurrentMap = aisles;

            static bool Device(Building b) => b is not Building_Door && b.def.building?.isSittable != true && b.def.altitudeLayer > AltitudeLayer.Conduits;
        }

        /// <summary>Cells near a person that need no step over a machine.</summary>
        private List<IntVec3> Surroundings(IntVec3 home)
        {
            var near = new List<IntVec3>();
            Map.floodFiller.FloodFill(home,c => c == home || c.InHorDistOf(home,3.9f) && walkways[c] && c.Standable(Map) && c.GetRoom(Map) == home.GetRoom(Map),
                (IntVec3 c) => { if (walkways[c] && c.Standable(Map)) near.Add(c); });
            return near;
        }

        /// <summary>People put goods into a crate or a wagon from the side instead of climbing on it.</summary>
        private static void StayBeside(Pawn pawn,Map map,IntVec3 dest,ref bool __result)
        {
            if (!__result && pawn?.RaceProps.Humanlike == true && dest.InBounds(map) && dest.GetEdifice(map) is ProjectRimFactory.Storage.Building_Crate or Wagon) __result = true;
        }

        private Wagon snake, truck;
        private readonly HashSet<IntVec3> garage = [];

        /// <summary>
        /// An articulated caravan bends through two doors in a row. An ordinary one turns in a garage of four cells with
        /// several moves forward and back and leaves through a door. The usual driver of the mod plans both ways.
        /// </summary>
        private void Manoeuvre()
        {
            if (clock > Houses - 7 && ready.Add("steering"))
            {
                Clear();
                foreach (var cell in Rect(39,-42,53,-27).Cells.Concat(garage)) Map.areaManager.BuildRoof[cell] = false;
                snake = Caravan(37,-26,Rot4.East,"BlocksLimestone","Steering","Steering","Steering","Steering");
                truck = Caravan(58,-33,Rot4.West,"BlocksGranite");
                // A builder on the way would stop them.
                foreach (var cell in Rect(41,-41,45,-23).Cells.Concat(Rect(36,-26,45,-23)).Concat(garage).Concat(Rect(57,-26,59,-24))) works[cell] = false;
            }
            // A wagon does not park on dirt, and builders carry it in on their shoes.
            if (clock > Houses - 3.6f && clock < Houses) Clear();
            if (clock > Houses - 2.9f && ready.Add("truck")) Go(truck,Cell(58,-25),Rot4.North);
            if (clock > Houses - 2.6f && ready.Add("snake")) Go(snake,Cell(43,-37),Rot4.South);
            Drive(snake);
            Drive(truck);

            void Go(Wagon wagon,IntVec3 goal,Rot4 side)
            {
                trips[wagon] = (goal,side,clock + .3f);
                Order(wagon,goal);
            }

            void Clear()
            {
                foreach (var cell in Rect(35,-26,45,-23).Cells.Concat(Rect(41,-41,45,-28)).Concat(garage).Concat(Rect(56,-26,68,-23)))
                    if (cell.GetEdifice(Map) is not Wagon)
                        foreach (var thing in cell.GetThingList(Map).Where(t => t is Filth || t.def.category == ThingCategory.Item).ToArray()) thing.Destroy();
            }

            Wagon Caravan(int x,int z,Rot4 side,string goods,params string[] upgrades)
            {
                var wagon = Put<Wagon>("RFE_WagonCaravan",x,z,side);
                AccessTools.Field(typeof(Wagon),"Enabled").SetValue(wagon,false);
                wagon.settings.Priority = StoragePriority.Critical;
                var parts = Entries(wagon,"Installed");
                foreach (string part in upgrades.Concat(["Engine","Engine","Engine"])) parts.Add(Enum.Parse(parts.GetType().GetGenericArguments()[0],part));
                foreach (var cell in wagon.OccupiedRect().Cells.Take(2))
                {
                    var stack = ThingMaker.MakeThing(ThingDef.Named(goods));
                    stack.stackCount = stack.def.stackLimit;
                    GenSpawn.Spawn(stack,cell,Map);
                }
                return wagon;
            }
        }
    }
}
