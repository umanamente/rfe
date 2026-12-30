using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>
/// A closed vault with a digital storage unit. Two ports bring mixed goods in. On the other side a port with an arm, a
/// pusher and an advanced port with two arms take them out again.
/// </summary>
internal sealed class PortScene() : Scene(28, 14)
{
    private static readonly string[] Sorts = ["Steel", "Cloth", "Wood", "Gold"];
    // The two arms at the advanced port take whole stacks, so their goods arrive twice as often.
    private static readonly int[] Load = [0, 2, 3, 1, 2, 3];
    private Building_MassStorageUnitPowered store;
    private Building_StorageUnitIOPort port;
    private Building_IOPusher pusher;
    private Building_AdvancedStorageUnitIOPort advanced;
    private readonly List<Building_StorageUnitIOBase> ports = new();
    private readonly List<Building_ItemPuller> arms = new();
    private readonly List<Building_BeltConveyor> ends = new();
    private bool feed = true, power = true;
    private int received, given, turn, portGood, pushGood = 1;

    internal override void Build()
    {
        Fill(new(0, 0, 26, 14), Concrete);
        Fill(new(8, 0, 10, 14), Dark);
        Fill(new(10, 5, 5, 5), Stripes);
        Fill(new(11, 6, 3, 3), Dark);
        Walls(new(8, 0, 1, 14));
        Walls(new(17, 0, 1, 14));
        store = (Building_MassStorageUnitPowered)Place("PRF_DigitalStorageUnit_I", 12, 7);

        Line(0, 10, 7);
        Link(Place("PRF_IOPort_I", 7, 10));
        Line(0, 4, 7);
        Link(Place("PRF_IOPort_I", 7, 4));

        port = (Building_StorageUnitIOPort)Place("PRF_IOPort_I", 18, 11);
        Link(port);
        Arm(19, 11, Rot4.West, Rot4.East);
        Line(20, 11, 6);
        pusher = (Building_IOPusher)Place("PRF_IOPPusher_I", 18, 8, 1);
        Link(pusher);
        Line(19, 8, 7);
        advanced = (Building_AdvancedStorageUnitIOPort)Place("PRF_IOPort_II", 18, 4);
        Link(advanced);
        Arm(19, 4, Rot4.West, Rot4.East);
        Line(20, 4, 6);
        Arm(18, 3, Rot4.North, Rot4.South);
        Line(18, 2, 8);

        for (int i = 0; i < 96; i++) store.HandleNewItem(Goods.Make(Sorts[i % 4], 75));
        Decor("Rack", 12.5f, 12.4f, 3.6f, 1.8f);
        Decor("Rack", 12.5f, 2.2f, 3.6f, 1.8f);
        Decor("Cabinet", 15.6f, 12.3f, 1.7f, 1.7f);
        Decor("Cabinet", 9.9f, 2.2f, 1.7f, 1.7f);
        Decor("Crates", 2.6f, 7.2f, 2, 1.8f);
        Decor("Crates", 5.2f, 12.5f, 1.8f, 1.6f);
        Decor("Barrels", 5.4f, 7, 1.6f, 1.6f);
        Decor("Barrels", 2.2f, 1.8f, 1.7f, 1.7f);
        Decor("Barrels", 23.6f, 6.3f, 1.6f, 1.6f);
        Decor("Crates", 23.4f, 9.8f, 1.7f, 1.4f);
        Apply();
    }
    private void Line(int x, int z, int count)
    {
        for (; count > 0; count--, x++)
        {
            var belt = (Building_BeltConveyor)Place("PRF_Conveyor_Simple_II", x, z, 1);
            if (x == 25) ends.Add(belt);
        }
    }
    private void Link(Thing thing)
    {
        var item = (Building_StorageUnitIOBase)thing;
        item.BoundStorageUnit = store;
        ports.Add(item);
    }
    private void Arm(int x, int z, Rot4 from, Rot4 to)
    {
        var arm = (Building_ItemPuller)Place("PRF_SimplePuller_II", x, z, from.Opposite.AsInt);
        arm.SetRoute(from, to);
        arm.ExtractionEnabled = true;
        var setting = arm.GetComp<CompPowerWorkSetting>();
        setting.SupplyPowerForSpeed = 0;
        arms.Add(arm);
    }
    private static void Only(StorageSettings settings, int good) { for (int i = 0; i < 4; i++) settings.filter.SetAllow(Goods.Get(Sorts[i]), i == good); }
    private void Apply()
    {
        Only(port.SettingsForCopy, portGood);
        Only(pusher.SettingsForCopy, pushGood);
        // Small portions, so that the stock lasts.
        port.ConfigurePort(store, new(StorageIOMode.Output, false, 0, true, 25, false));
        pusher.ConfigurePort(store, new(StorageIOMode.Output, false, 0, true, 10, false));
        Only(arms[1].GetStoreSettings(), 2);
        Only(arms[2].GetStoreSettings(), 3);
        foreach (var arm in arms) arm.TakeSingleItems = false;
        foreach (var thing in Map.listerThings.AllThings.OfType<Building>()) if (thing.GetComp<CompPowerTrader>() is { } line) line.PowerOn = thing != store || power;
        foreach (var p in ports) p.RefreshPort();
    }

    internal override void Tick()
    {
        if (feed && Now % 45 == 0)
        {
            int i = turn++;
            foreach (int z in new[] { 10, 4 })
            {
                var belt = new IntVec3(0, 0, z).GetFirst<Building_BeltConveyor>(Map);
                var item = Goods.Make(Sorts[Load[(i + (z == 4 ? 3 : 1)) % 6]], 75);
                item.Position = belt.Position;
                if (belt.CanAcceptNow(item) && belt.AcceptsThing(item)) received += item.stackCount;
            }
        }
        foreach (var end in ends) if (end.GetThingBy() is { } taken) { given += taken.stackCount; taken.Destroy(); }
        // The road takes away what the storage unit has too much of.
        if (Now % 300 == 0 && store.StoredItemsCount > 160) store.StoredItems[0].Destroy();
    }
    internal override void Draw()
    {
        base.Draw();
        foreach (int z in new[] { 10, 4 }) Frame.Sprite("Site/Scenery/Chute", .1f, z + .5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "feed": feed = value > 0; return;
            case "power": power = value > 0; break;
            case "port": portGood = (int)value; break;
            case "push": pushGood = (int)value; break;
            case "machines": advanced.SetAccess(true, value > 0); return;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("stacks", store.StoredItemsCount);
        yield return ("received", received);
        yield return ("given", given);
        yield return ("watts", (power ? -store.GetComp<CompPowerTrader>().PowerOutput : 0) - ports.Sum(p => p.GetComp<CompPowerTrader>().PowerOutput));
    }
}
