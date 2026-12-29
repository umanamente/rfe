using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Industry;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Web;

/// <summary>
/// The whole factory of the front page. Drills and a scrap chute fill a belt, furnaces melt the slag, and a digital storage
/// unit keeps everything. Its ports feed two assemblers, and drones put the finished goods into a crate.
/// </summary>
internal sealed class FactoryScene() : Scene(28, 14)
{
    /// <summary>Finds of a quarry come once in some hours. The scene runs this part of the quarries this many times faster.</summary>
    private const int Rush = 40;
    private static readonly string[] Stock = ["Steel", "Component", "Gold", "Plasteel"];
    // What the arm and the pusher take out of storage for each order.
    private static readonly (string Main, string Extra)[] Needs = [("Steel", null), ("Gold", "Component"), ("Plasteel", "Component")];
    private static readonly CellRect Yard = new(24, 10, 3, 3);
    private readonly List<Building_DeepQuarry> quarries = new();
    private readonly List<Building_ProgrammableAssembler> furnaces = new(), makers = new();
    private readonly List<Building_StorageUnitIOBase> ports = new();
    private Building_MassStorageUnitPowered store;
    private Building_StorageUnitIOPort port;
    private Building_IOPusher pusher;
    private Building_ItemPuller arm;
    private Building_DroneStationRefuelable station;
    private Building_Crate crate;
    private Building_BeltConveyor rest;
    private RecipeDef[] orders;
    private bool power = true, feed = true;
    private int order = 1, carried;

    internal override void Build()
    {
        Ground("ChunkGranite", 1, 0, 0, 0);
        Ground("ChunkSlate", 1, 0, 0, 0);
        Ground("Steel", 40, 1, 20, 40);
        Fill(new(0, 0, 28, 14), Concrete);
        Fill(new(0, 0, 12, 9), Dark);
        Fill(new(0, 9, 12, 4), Soil);
        Fill(new(12, 0, 6, 14), Dark);
        Fill(new(13, 5, 4, 5), Stripes);
        Fill(new(18, 0, 10, 8), Dark);
        Fill(new(18, 8, 10, 1), Stripes);
        Fill(Yard, White);
        Zone(new Zone_Stockpile(), Yard);
        Walls(new(0, 13, 28, 1));
        Walls(new(12, 0, 1, 13));
        Walls(new(17, 0, 1, 13));

        // Raw goods: along the drills, down the left side and past the furnaces.
        Belt(11, 8, 1, 8);
        Belt(0, 8, 0, 3);
        Belt(0, 2, 10, 2);
        foreach (var (def, x) in new[] { ("PRF_DeepQuarry_mkII", 2), ("PRF_DeepQuarry_mkI", 6), ("PRF_DeepQuarry_mkI", 9) }) Quarry(def, x);
        var melt = Recipe("PRF_MetalFromSlagBulk", 600, "Steel", 60, ("Slag", 3));
        furnaces.Add(Machine("PRF_FurnaceII", 4, 4, new(4, 0, 6), melt));
        furnaces.Add(Machine("PRF_FurnaceII", 8, 4, new(8, 0, 6), melt));
        Belt(3, 6, 10, 6);

        store = (Building_MassStorageUnitPowered)Place("PRF_DigitalStorageUnit_I", 14, 7);
        for (int i = 0; i < 80; i++) store.HandleNewItem(Goods.Make(Stock[i % 4], 75));
        Link(Place("PRF_IOPort_I", 11, 2));
        Link(Place("PRF_IOPort_I", 11, 6));
        port = (Building_StorageUnitIOPort)Link(Place("PRF_IOPort_I", 18, 2));
        arm = (Building_ItemPuller)Place("PRF_SimplePuller_II", 19, 2, Rot4.East.AsInt);
        arm.SetRoute(Rot4.West, Rot4.East);
        arm.ExtractionEnabled = true;
        arm.TakeSingleItems = false;
        pusher = (Building_IOPusher)Link(Place("PRF_IOPPusher_I", 20, 1));

        rest = Belt(20, 2, 27, 2);
        orders =
        [
            Recipe("Make_ComponentIndustrial", 700, "Component", 1, ("Steel", 12)),
            Recipe("Make_PRF_ElectronicChip_I", 900, "PRF_ElectronicChip_I", 1, ("Gold", 5), ("Component", 1)),
            Recipe("Make_Apparel_PowerArmorHelmet", 1100, "Helmet", 1, ("Plasteel", 20), ("Component", 1)),
        ];
        makers.Add(Machine("PRF_TypeTwoAssembler_I", 21, 4, new(21, 0, 6), orders));
        makers.Add(Machine("PRF_TypeTwoAssembler_II", 25, 4, new(25, 0, 6), orders));
        foreach (var m in makers.OfType<Building_Assembler_Learning>()) m.Lessons = 120;
        Belt(19, 6, 26, 6);
        Belt(27, 6, 27, 10);
        Belt(27, 11, 27, 11).Rotation = Rot4.West;

        station = (Building_DroneStationRefuelable)Place("PRF_MiniHelper", 22, 10);
        var reach = station.GetComp<CompPowerWorkSetting>();
        reach.SupplyPowerForRange = 4 * reach.Props.powerPerStepRange;
        Building_WorkGiverDroneStation.Errands = Next;
        crate = (Building_Crate)Place("PRF_SteelCrate_II", 19, 10);
        for (int i = 0; i < 9; i++) Put(Goods.Make("PRF_ElectronicChip_I", 75));

        Decor("Rack", 14.9f, 11.7f, 3.4f, 1.7f);
        Decor("Cabinet", 13.9f, 1.4f, 1.6f, 1.6f);
        Decor("Barrels", 15.8f, 1.4f, 1.6f, 1.6f);
        Decor("Barrels", 11, 4.3f, 1.3f, 1.3f);
        Decor("Crates", 2, 4.4f, 1.4f, 1.2f);
        Order(order);
        Apply();
    }
    private static void Ground(string name, int yield, float commonality, int min, int max) => DefDatabase<ThingDef>.Add(new()
    {
        defName = "Mineable" + name,
        building = new()
        {
            isNaturalRock = true, isResourceRock = commonality > 0, mineableThing = Goods.Get(name), mineableYield = yield, mineableScatterCommonality = commonality, mineableScatterLumpSizeRange = new(min, max),
        },
    });
    private void Quarry(string def, int x)
    {
        var size = DefDatabase<ThingDef>.GetNamed(def).size;
        var quarry = (Building_DeepQuarry)Place(def, x + (size.x - 1) / 2, 9 + (size.z - 1) / 2);
        var output = quarry.GetComp<CompOutputAdjustable>();
        output.SetOutput(output.OutputCells.ToList().FindIndex(c => c.z == 8 && c.x == quarry.Position.x));
        quarries.Add(quarry);
    }
    private Building_StorageUnitIOBase Link(Thing thing)
    {
        var item = (Building_StorageUnitIOBase)thing;
        item.BoundStorageUnit = store;
        ports.Add(item);
        return item;
    }
    private void Put(Thing item)
    {
        item.Position = crate.Position;
        crate.HandleNewItem(item);
    }
    private void Order(int number)
    {
        order = number;
        foreach (var m in makers) for (int i = 0; i < orders.Length; i++) m.BillStack.Bills[i].suspended = i != number;
        var (main, extra) = Needs[number];
        foreach (string good in Stock)
        {
            port.SettingsForCopy.filter.SetAllow(Goods.Get(good), good == main);
            pusher.SettingsForCopy.filter.SetAllow(Goods.Get(good), good == extra);
        }
        // Small portions, so that the belt always carries both goods.
        port.ConfigurePort(store, new(StorageIOMode.Output, false, 0, true, 40, false));
        pusher.ConfigurePort(store, new(StorageIOMode.Output, false, 0, true, 2, false));
        foreach (var p in ports) p.RefreshPort();
    }
    private void Apply()
    {
        foreach (var b in Map.listerThings.AllThings.OfType<Building>())
        {
            if (b.GetComp<CompPowerTrader>() is { } line) line.PowerOn = power;
            if (b.GetComp<CompRefuelable>() is { } tank) tank.Refuel(100);
        }
        foreach (var p in ports) p.RefreshPort();
    }
    private Job Next(Building_WorkGiverDroneStation from, Pawn_Drone drone)
    {
        var item = Yard.Cells.Select(c => c.GetFirstItem(Map)).Where(t => t != null && !Pawn_Drone.Taken.Contains(t)).OrderByDescending(t => t.stackCount).ThenBy(t => t.Position.DistanceToSquared(drone.Position)).FirstOrDefault();
        return item == null ? null : new(JobDefOf.HaulToCell, item.Position) { Steps = d => Haul(d, item) };
    }
    private IEnumerable<int> Haul(Pawn_Drone d, Thing item)
    {
        if (!d.Take(item)) yield break;
        yield return d.GoTo(item.Position);
        if (!item.Spawned) yield break;
        d.PickUp(item);
        yield return 0;
        yield return d.GoTo(crate.Position + new IntVec3(crate.def.size.x, 0, 0));
        if (d.carryTracker.CarriedThing is { } held)
        {
            carried += held.stackCount;
            d.carryTracker.innerContainer.Remove(held);
            Put(held);
        }
        yield return 10;
    }
    internal override void Tick()
    {
        rest.GetThingBy()?.Destroy();
        for (int i = 0; i < quarries.Count; i++) if (power && (Now + i * 37) % (GenTicks.TickLongInterval / Rush) == 0) quarries[i].TickLong();
        if (feed && Now % 80 == 0) Send(11, 8, "Slag", 1);
        if (Now % 300 != 0) return;
        foreach (var b in quarries.Cast<Building>().Concat(furnaces)) b.GetComp<CompRefuelable>()?.Refuel(50);
        // The colony uses what the factory has too much of and brings what it runs short of.
        while (store.StoredItemsCount > 100) store.StoredItems.GroupBy(t => t.def).MaxBy(g => g.Count()).First().Destroy();
        foreach (string good in Stock) if (store.StoredItems.Count(t => t.def == Goods.Get(good)) < 6) store.HandleNewItem(Goods.Make(good, 75));
        while (crate.StoredItemsCount > 24) crate.StoredItems[0].Destroy();
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", 11.9f, 8.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 180, Color.white, 1);
        foreach (var f in furnaces) if (f.DisplayPowered && f.DisplayOrder != null) Glow(f, new(1, .55f, .18f), .45f);
        foreach (var m in makers) if (m.DisplayPowered && m.DisplayOrder != null) Glow(m, new(.45f, .85f, 1), .3f);
        if (power) Glow(store, new(.4f, .9f, .85f), .35f, 4);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "order": Order((int)value); return;
            case "feed": feed = value > 0; return;
            case "drones": station.SetDroneLockdown(value <= 0); return;
            case "power": power = value > 0; Apply(); return;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("steel", furnaces.Sum(f => f.Made.GetValueOrDefault(Goods.Get("Steel"))));
        yield return ("stacks", store.StoredItemsCount);
        yield return ("made", makers.Sum(m => m.Finished));
        yield return ("carried", carried);
        yield return ("watts", power ? -Map.listerThings.AllThings.OfType<Building>().Sum(b => b.GetComp<CompPowerTrader>()?.PowerOutput ?? 0) : 0);
    }
}
