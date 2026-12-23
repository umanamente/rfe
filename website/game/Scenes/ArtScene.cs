using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A mason cuts rubble into blocks, two art machines print sculptures from them, and the newest works stand in a small gallery.</summary>
internal sealed class ArtScene() : Scene(26, 13)
{
    private static readonly string[] Stones = ["Granite", "Sandstone", "Marble", "Slate"], Sizes = ["Small", "Large", "Grand"];
    private static readonly (int Blocks, float Work)[] Orders = [(50, 700), (100, 1100), (200, 1700)];
    private static readonly IntVec3[] Places = [new(12, 0, 2), new(15, 0, 2), new(18, 0, 2), new(21, 0, 2), new(24, 0, 2)];
    private readonly Building_ProgrammableAssembler[] printers = new Building_ProgrammableAssembler[2];
    private readonly int[] sizes = [1, 2];
    private readonly Thing[] shown = new Thing[Places.Length];
    private Building_ProgrammableAssembler mason;
    private Building_BeltConveyor rubble, blocks, works;
    private bool power = true, feed = true;
    private int stone, next, place, finished;

    internal override void Build()
    {
        Fill(new(0, 0, 26, 13), Concrete);
        Fill(new(0, 3, 9, 6), Dark);
        Fill(new(10, 6, 16, 6), Dark);
        Fill(new(10, 0, 16, 5), White);
        Fill(new(10, 5, 16, 1), Stripes);
        Walls(new(0, 12, 26, 1));
        rubble = Belt(0, 4, 9, 4);
        blocks = Belt(4, 7, 25, 7);
        works = Belt(12, 10, 25, 10);
        mason = Machine("PRF_StoneWorks", 4, 5, new(4, 0, 7), Stones.Select(s => Recipe("Make_StoneBlocks" + s, 150, "Blocks" + s, 60, ("Chunk" + s, 2))).ToArray());
        for (int i = 0; i < 2; i++)
        {
            int x = 13 + i * 6;
            printers[i] = Machine("PRF_MrTsArtMachine", x, 8, new(x, 0, 10), Sizes.SelectMany((size, n) => Stones.Select(s => Recipe("Make_Sculpture" + size, Orders[n].Work, "Sculpture" + size, 1, ("Blocks" + s, Orders[n].Blocks)))).ToArray());
        }
        Decor("Rack", 2.4f, 10.6f, 3.6f, 1.8f);
        Decor("Cabinet", 5.6f, 10.7f, 1.7f, 1.7f);
        Decor("Crates", 8.4f, 10.4f, 1.9f, 1.7f);
        Decor("Barrels", 10.7f, 9.6f, 1.6f, 1.6f);
        Decor("Cabinet", 17, 9, 1.4f, 1.4f);
        Decor("Barrels", 23, 9, 1.5f, 1.5f);
        foreach (var (name, x, z) in new[] { ("Rock2", 1.7f, 1.7f), ("Rock1", 4, 1.4f), ("Rock3", 6.2f, 1.9f) }) Decor(name, x, z, 2, 2);
        for (int i = 0; i < Places.Length; i++) Show("Sculpture" + Sizes[(i + 1) % 3], Stones[(i * 3 + 2) % 4], i);
        Apply();
    }
    private void Show(string name, string material, int shape) => Show(ThingMaker.MakeThing(Goods.Get(name), Goods.Get("Blocks" + material)), shape);
    private void Show(Thing work, int? shape = null)
    {
        work.overrideGraphicIndex = shape % 3 ?? work.overrideGraphicIndex;
        shown[place]?.Destroy();
        shown[place] = GenSpawn.Spawn(work, Places[place], Map);
        place = (place + 1) % Places.Length;
    }
    private void Apply()
    {
        foreach (var m in printers.Append(mason)) m.GetComp<CompPowerTrader>().PowerOn = power;
        for (int i = 0; i < 2; i++)
            for (int n = 0; n < printers[i].BillStack.Bills.Count; n++) printers[i].BillStack.Bills[n].suspended = n / Stones.Length != sizes[i];
    }
    internal override void Tick()
    {
        rubble.GetThingBy()?.Destroy();
        blocks.GetThingBy()?.Destroy();
        if (works.GetThingBy() is { } work)
        {
            finished++;
            var copy = ThingMaker.MakeThing(work.def, work.Stuff);
            copy.overrideGraphicIndex = work.overrideGraphicIndex;
            work.Destroy();
            Show(copy);
        }
        // Every stone comes in a row long enough for one sculpture.
        if (feed && Now % 45 == 0 && Send(0, 4, "Chunk" + Stones[stone == 0 ? next / 8 % 4 : stone - 1], 1)) next++;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 4.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var m in printers) if (m.DisplayPowered && m.DisplayOrder != null) Glow(m, new(.55f, .85f, 1), .3f);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; break;
            case "feed": feed = value > 0; return;
            case "stone": stone = (int)value; return;
            case "size": (sizes[0], sizes[1]) = value == 0 ? (1, 2) : ((int)value - 1, (int)value - 1); break;
        }
        Apply();
    }
    internal override void Pointer(string kind, float x, float z)
    {
        int hit = System.Array.FindIndex(printers, m => m.OccupiedRect().Contains(new((int)x, 0, (int)z)));
        if (kind != "down" || hit < 0) return;
        sizes[hit] = (sizes[hit] + 1) % 3;
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("finished", finished);
        yield return ("blocks", mason.Made.Values.Sum());
        yield return ("progress", printers.Max(m => m.DisplayOrder is { } o ? 1 - o.WorkLeft / o.Bill.recipe.workAmount : 0));
        yield return ("watts", power ? -printers.Append(mason).Sum(m => m.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
