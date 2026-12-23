using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>One metal refinery between a belt with steel and a belt with chemfuel.</summary>
internal sealed class RefineryScene() : Scene(21, 14)
{
    // Work is twenty times shorter than in the game, where a batch takes half a day.
    private const float Work = 30000 / 20f;
    private Building_ProgrammableAssembler refinery;
    private Building_BeltConveyor plates, steelEnd, fuelEnd;
    private bool power = true, steel = true, fuel = true;
    private float speed;

    internal override void Build()
    {
        Fill(new(0, 0, 21, 14), Concrete);
        Fill(new(6, 4, 9, 6), Dark);
        Fill(new(0, 2, 21, 1), Stripes);
        Fill(new(16, 9, 5, 3), White);
        Walls(new(0, 13, 21, 1));
        steelEnd = Belt(0, 8, 9, 8);
        fuelEnd = Belt(0, 4, 10, 4);
        refinery = Machine("PRF_MetalRefinery", 10, 6, new(12, 0, 6), Recipe("PRF_RefinePlasteel", Work, "Plasteel", 20, ("Steel", 20), ("Chemfuel", 100)));
        plates = Belt(12, 6, 20, 6);
        Decor("Barrels", 2, 6.4f, 1.9f, 1.9f);
        Decor("Barrels", 4, 6.2f, 1.7f, 1.7f);
        Decor("GeneratorChem", 3, 11, 2.2f, 2.2f);
        Decor("GeneratorChem", 6, 11, 2.2f, 2.2f);
        Decor("Rack", 10, 11.6f, 3.6f, 1.8f);
        Decor("Cabinet", 13.6f, 11.6f, 1.7f, 1.7f);
        Decor("Crates", 17.4f, 10.6f, 2, 1.8f);
        Decor("Crates", 19.6f, 10.4f, 1.8f, 1.6f);
        Decor("Cabinet", 14, 4.1f, 1.5f, 1.5f);
        Decor("Barrels", 7.2f, 6.1f, 1.3f, 1.3f);
        Decor("Crates", 17, 3.9f, 1.8f, 1.6f);
        Decor("Barrels", 4, 1.1f, 1.5f, 1.5f);
        Decor("Crates", 15.4f, 1.1f, 1.6f, 1.4f);
        Apply();
    }
    private void Apply()
    {
        refinery.GetComp<CompPowerTrader>().PowerOn = power;
        var setting = refinery.GetComp<CompPowerWorkSetting>();
        setting.SupplyPowerForSpeed = speed * setting.MaxPowerForSpeed;
    }
    internal override void Tick()
    {
        plates.GetThingBy()?.Destroy();
        if (Now % 90 == 0)
        {
            // What the refinery has no room for stays on the belts, so they fill up like in a colony.
            if (steel) Send(0, 8, "Steel", 20);
            if (fuel) Send(0, 4, "Chemfuel", 50);
        }
    }
    internal override void Draw()
    {
        base.Draw();
        foreach (float z in new[] { 8.5f, 4.5f }) Frame.Sprite("Site/Scenery/Chute", .1f, z, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        if (refinery.DisplayPowered && refinery.DisplayOrder != null) Glow(refinery, new(1, .55f, .25f), .45f, 5);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "speed": speed = value; break;
            case "steel": steel = value > 0; break;
            case "fuel": fuel = value > 0; break;
            case "power": power = value > 0; break;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("made", refinery.Made.GetValueOrDefault(Goods.Get("Plasteel")));
        yield return ("speed", refinery.EffectiveSpeed);
        yield return ("left", refinery.DisplayOrder is { } order ? 1 - order.WorkLeft / Work : 0);
        yield return ("works", refinery.DisplayPowered && refinery.DisplayOrder != null ? 1 : 0);
        yield return ("watts", power ? -refinery.GetComp<CompPowerTrader>().PowerOutput : 0);
    }
}
