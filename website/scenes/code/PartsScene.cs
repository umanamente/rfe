using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Three basic assemblers in a chain. The first makes components, and the others use them at once.</summary>
internal sealed class PartsScene() : Scene(26, 14)
{
    // Work is eight times shorter than in the game.
    private const float Pace = 8;
    private readonly List<Building_ProgrammableAssembler> machines = new();
    private Building_BeltConveyor end, rest;
    private bool power = true, feed = true;
    private float speed;
    private int next, order;

    internal override void Build()
    {
        Fill(new(0, 0, 26, 14), Concrete);
        Fill(new(2, 3, 22, 6), Dark);
        Fill(new(0, 1, 26, 1), Stripes);
        Fill(new(18, 10, 8, 3), White);
        Walls(new(0, 13, 26, 1));
        rest = Belt(0, 3, 25, 3);
        end = Belt(4, 7, 25, 7);
        var component = Recipe("Make_ComponentIndustrial", 5000 / Pace, "ComponentIndustrial", 1, ("Steel", 12));
        machines.Add(Machine("PRF_PartAssembler", 5, 5, new(5, 0, 7), component));
        machines.Add(Machine("PRF_PartAssembler", 12, 5, new(12, 0, 7), Recipe("MakePRF_RoboticArm", 1000 / Pace, "PRF_RoboticArm", 1, ("ComponentIndustrial", 2), ("Steel", 20))));
        machines.Add(Machine("PRF_PartAssembler", 19, 5, new(19, 0, 7),
            Recipe("MakePRF_ElectronicChip_I", 2000 / Pace, "PRF_ElectronicChip_I", 1, ("ComponentIndustrial", 4), ("Steel", 10)),
            Recipe("MakePRF_DroneModule", 2000 / Pace, "PRF_DroneModule", 1, ("ComponentIndustrial", 4), ("Steel", 30), ("Plasteel", 10)),
            Recipe("MakeMediumFrame", 3000 / Pace, "PRF_MachineFrame_II", 1, ("ComponentIndustrial", 10), ("Steel", 50), ("Plasteel", 5))));
        Decor("Rack", 3, 11.6f, 3.6f, 1.8f);
        Decor("BenchMachine", 7.6f, 11.6f, 3.4f, 1.2f);
        Decor("Rack", 12, 11.6f, 3.6f, 1.8f);
        Decor("Cabinet", 15.6f, 11.6f, 1.7f, 1.7f);
        Decor("Crates", 20, 11.5f, 2, 1.8f);
        Decor("Crates", 23.4f, 11.4f, 1.8f, 1.6f);
        foreach (float at in new[] { 9, 16f }) Decor("Cabinet", at, 5.5f, 1.4f, 1.4f);
        Decor("Barrels", 23, 5.4f, 1.6f, 1.6f);
        Decor("Barrels", 1.9f, 5.5f, 1.5f, 1.5f);
        Order(0);
        Apply();
    }
    private void Order(int number)
    {
        order = number;
        for (int i = 0; i < 3; i++) machines[2].BillStack.Bills[i].suspended = i != number;
    }
    private void Apply()
    {
        foreach (var m in machines)
        {
            m.GetComp<CompPowerTrader>().PowerOn = power;
            var setting = m.GetComp<CompPowerWorkSetting>();
            setting.SupplyPowerForSpeed = speed * setting.MaxPowerForSpeed;
        }
    }
    internal override void Tick()
    {
        end.GetThingBy()?.Destroy();
        rest.GetThingBy()?.Destroy();
        // A few components from storage keep the last machine busy.
        string good = (next % 4) switch { 1 => "ComponentIndustrial", 3 => "Plasteel", _ => "Steel" };
        if (feed && Now % 45 == 0 && Send(0, 3, good, good == "ComponentIndustrial" ? 4 : 25)) next++;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 3.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var m in machines) if (m.DisplayPowered && m.DisplayOrder != null) Glow(m, new(.45f, .78f, .81f), .35f);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "order": Order((int)value); return;
            case "feed": feed = value > 0; return;
            case "speed": speed = value; break;
            case "power": power = value > 0; break;
        }
        Apply();
    }
    private int Made(int machine, string good) => machines[machine].Made.GetValueOrDefault(Goods.Get(good));
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("components", Made(0, "ComponentIndustrial"));
        yield return ("arms", Made(1, "PRF_RoboticArm"));
        yield return ("orders", machines[2].Finished);
        yield return ("watts", power ? -machines.Sum(m => m.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
