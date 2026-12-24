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
            foreach (var person in guests.Select(g => g.Person))
                if (person?.playerSettings != null) person.playerSettings.AreaRestrictionInPawnCurrentMap = walkways;
            // A bench outside the area of a person is forbidden, and the terminals beside it show a still picture.
            Map.areaManager.TryMakeNewAllowed(out var study);
            foreach (var cell in Map.AllCells) study[cell] = walkways[cell];
            foreach (var bench in Map.listerBuildings.AllBuildingsColonistOfClass<Building_ResearchBench>()) study[bench.Position] = true;
            foreach (var person in researchers.Append(scientist))
                if (person?.playerSettings != null) person.playerSettings.AreaRestrictionInPawnCurrentMap = study;
            // Porters may also fill the crate and the free half of the wagon.
            if (yardCrate != null) foreach (var cell in yardCrate.OccupiedRect().Cells.Append(Cell(99,-6)).Append(Cell(99,-5))) loading[cell] = true;
            foreach (var person in porters) person.playerSettings.AreaRestrictionInPawnCurrentMap = loading;
            foreach (var person in miners.Select(m => m.Miner)) person.playerSettings.AreaRestrictionInPawnCurrentMap = aisles;
        }

        private static bool Device(Building b) => b is not Building_Door && b.def.building?.isSittable != true && b.def.altitudeLayer > AltitudeLayer.Conduits;

        /// <summary>Reports everybody who stands on a machine, once for each person and machine.</summary>
        private void Watch()
        {
            foreach (var person in Map.mapPawns.FreeColonistsSpawned)
                if (person.Position.GetThingList(Map).OfType<Building>().FirstOrDefault(Device) is { } machine && ready.Add($"step {person.thingIDNumber} {machine.thingIDNumber}"))
                    Report($"{person.LabelShort} steps on {machine.def.defName} at {machine.Position - Origin}, {clock:F1} s: {person.CurJobDef?.defName}");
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

        private Wagon truck;
        private readonly HashSet<IntVec3> garage = [];

        /// <summary>
        /// A caravan turns in a garage of four cells with several moves forward and back and leaves through a door.
        /// The usual driver of the mod plans the way.
        /// </summary>
        private void Manoeuvre()
        {
            if (clock > Houses - 7 && ready.Add("steering"))
            {
                Clear();
                truck = Put<Wagon>("RFE_WagonCaravan",58,-33,Rot4.West);
                AccessTools.Field(typeof(Wagon),"Enabled").SetValue(truck,false);
                truck.settings.Priority = StoragePriority.Critical;
                var parts = Entries(truck,"Installed");
                for (int i = 0; i < 3; i++) parts.Add(Enum.Parse(parts.GetType().GetGenericArguments()[0],"Engine"));
                foreach (var cell in truck.OccupiedRect().Cells.Take(2))
                {
                    var stack = ThingMaker.MakeThing(ThingDef.Named("BlocksGranite"));
                    stack.stackCount = stack.def.stackLimit;
                    GenSpawn.Spawn(stack,cell,Map);
                }
                // A builder on the way would stop it.
                foreach (var cell in garage.Concat(Rect(57,-26,59,-24))) works[cell] = false;
            }
            // A wagon does not park on dirt, and builders carry it in on their shoes.
            if (clock > Houses - 3.6f && clock < Houses) Clear();
            if (clock > Houses - 2.9f && ready.Add("truck"))
            {
                trips[truck] = (Cell(58,-25),Rot4.North,clock + .3f);
                Order(truck,Cell(58,-25));
            }
            Drive(truck);

            void Clear()
            {
                foreach (var cell in garage.Concat(Rect(56,-26,60,-24)))
                    if (cell.GetEdifice(Map) is not Wagon)
                        foreach (var thing in cell.GetThingList(Map).Where(t => t is Filth || t.def.category == ThingCategory.Item).ToArray()) thing.Destroy();
            }
        }

        /// <summary>Tools, stocks and lamps of the building site. The lanes of the wagons stay free.</summary>
        private void Furnish()
        {
            Floor("PRF_StripedTileLeft",15,-24,75,-24);
            Floor("PRF_StripedTileLeft",57,-26,59,-26);
            // Floor spotlights of the mod light the road, the alleys and the open rooms.
            foreach (var (x,z) in new[] { (41,-24),(66,-24),(54,-17),(74,-17),(30,-34),(38,-35),(47,-36),(55,-35),(57,-37),(60,-37),(62,-31),(68,-34) })
                Set("PRF_Floorspotlight",x,z);
            foreach (int x in new[] { 44,45,56,57,68,69 }) Set("Barricade",x,-17);
            // Road works close two lanes, so the caravan has to change to the third one.
            Floor("Gravel",52,-23,54,-22);
            foreach (int x in new[] { 52,54 }) foreach (int z in new[] { -23,-22 }) Set("Barricade",x,z);
            Set("PRF_Floorspotlight",53,-22);
            foreach (var (name,x,z) in new[] { ("TableStonecutter",74,-32),("ToolCabinet",37,-31),("AncientBarrel",38,-28),("AncientBarrel",37,-28),("AncientBarrel",54,-29),("ToolCabinet",54,-31),
                ("FirefoamPopper",62,-28),("AncientBarrel",62,-33),("Table2x2c",42,-37),("Stool",41,-37),("Stool",44,-36),("Stool",42,-35),("PlantPot",46,-33),("Shelf",44,-33),
                ("ToolCabinet",27,-34),("Stool",25,-36),("AncientBarrel",65,-36),("SculptureSmall",73,-36) }) Set(name,x,z);
            foreach (var (name,count,x,z) in new[] { ("WoodLog",75,37,-33),("WoodLog",75,38,-33),("WoodLog",60,38,-32),("BlocksGranite",75,54,-33),("BlocksGranite",75,55,-33),("BlocksGranite",40,55,-32),
                ("BlocksSandstone",75,55,-37),("BlocksSandstone",75,54,-37),("Steel",75,64,-34),("Steel",75,65,-34),("Steel",50,64,-35),("ComponentIndustrial",25,66,-34),
                ("BlocksMarble",75,45,-37),("BlocksMarble",75,46,-37),("WoodLog",75,25,-34),("WoodLog",75,25,-33),("BlocksGranite",75,40,-26),("BlocksGranite",75,41,-26),("BlocksGranite",75,51,-26),
                ("Steel",75,65,-26),("Steel",75,64,-26),("WoodLog",75,34,-26),("WoodLog",75,33,-26),("BlocksSlate",75,74,-34),("BlocksSlate",50,75,-34) }) Lay(name,count,x,z);
            foreach (var (name,x,z) in new[] { ("ChunkGranite",73,-34),("ChunkGranite",74,-36),("ChunkSandstone",76,-31),("ChunkSlagSteel",38,-37),("ChunkSandstone",62,-38) }) Lay(name,1,x,z);
        }
    }
}
