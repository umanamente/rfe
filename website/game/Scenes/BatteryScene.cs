using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A power room. The batteries take the surplus of the generators and keep a small workshop running without them.</summary>
internal sealed class BatteryScene() : Scene(28, 14)
{
    // Half a minute at the page is about a day of the colony.
    private const float Haste = 40;
    private readonly List<(Building Case, CompPowerBattery Store, float Start)> batteries = new();
    private readonly List<Building_ProgrammableAssembler> workshop = new();
    private Building_BeltConveyor end, rest;
    // Above zero the generators win, below zero the consumers.
    private float flow = 40000;
    private bool faults, on = true;
    private int broken;

    internal override void Build()
    {
        Fill(new(0, 0, 28, 14), Concrete);
        Fill(new(0, 9, 28, 4), Soil);
        Fill(new(1, 3, 14, 5), Dark);
        Fill(new(0, 8, 28, 1), Stripes);
        for (int i = 0; i < 5; i++) Decor("Solar", 3 + i * 3.3f, 10.8f, 2.9f, 2.9f);
        Decor("Generator", 19, 10.6f, 2.1f, 2.1f);
        Decor("Generator", 21.4f, 10.6f, 2.1f, 2.1f);
        Store("PRF_4k_Battery", 3, 5, 1);
        Store("PRF_16k_Battery", 5, 5, .62f);
        Store("PRF_64k_Battery", 8, 5, .35f);
        Store("PRF_256k_Battery", 12, 5, .12f);
        rest = Belt(15, 3, 27, 3);
        end = Belt(15, 7, 27, 7);
        var plate = Recipe("Make_ComponentIndustrial", 700, "Component", 1, ("Steel", 12));
        foreach (int x in new[] { 17, 21 }) workshop.Add(Machine(x == 17 ? "PRF_TypeOneAssembler_I" : "PRF_TypeTwoAssembler_III", x, 5, new(x, 0, 7), plate));
        Decor("Cabinet", 2.2f, 7.2f, 1.2f, 1.2f);
        Decor("Cabinet", 5, 7.2f, 1.2f, 1.2f);
        Decor("Barrels", 2.6f, 2.1f, 1.4f, 1.4f);
        Decor("Rack", 5.6f, 2, 3.1f, 1.5f);
        Decor("BenchMachine", 9.8f, 1.9f, 3.3f, 1.1f);
        Decor("Crates", 13, 2, 1.7f, 1.5f);
    }
    private void Store(string def, int x, int z, float charge)
    {
        var made = (Building)Place(def, x, z);
        var store = made.GetComp<CompPowerBattery>();
        store.SetStoredEnergyPct(charge);
        batteries.Add((made, store, charge));
    }
    internal override void Tick()
    {
        end.GetThingBy()?.Destroy();
        rest.GetThingBy()?.Destroy();
        if (Now % 90 == 0) Send(15, 3, "Steel", 24);
        // The site has no power grid of the game. Like there, the surplus and the shortage are shared equally between the batteries.
        float left = flow * Haste / GenDate.TicksPerDay;
        if (left > 0) Share(left, b => b.AmountCanAccept, (b, n) => b.AddEnergy(n));
        else if (left < 0) left = -Share(-left, b => b.parent.IsBrokenDown() ? 0 : b.StoredEnergy, (b, n) => b.DrawPower(n));
        on = left >= -.001f && (flow > 0 || batteries.Any(b => b.Store.StoredEnergy > 1 && !b.Case.IsBrokenDown()));
        foreach (var m in workshop) m.GetComp<CompPowerTrader>().PowerOn = on;
        if (faults == broken > 0) return;
        broken = faults ? 1 : 0;
        // The largest one has no parts that wear out.
        foreach (var part in batteries.Select(b => b.Case.GetComp<CompBreakdownable>()).Where(p => p != null)) if (faults) part.DoBreakdown(); else part.Repair();
    }
    private float Share(float left, Func<CompPowerBattery, float> room, Action<CompPowerBattery, float> move)
    {
        for (var open = batteries.Select(b => b.Store).Where(b => room(b) > .001f).ToList(); left > .001f && open.Count > 0; open.RemoveAll(b => room(b) <= .001f))
        {
            float part = left / open.Count;
            foreach (var b in open)
            {
                float n = Math.Min(part, room(b));
                move(b, n);
                left -= n;
            }
        }
        return left;
    }
    internal override void Draw()
    {
        base.Draw();
        foreach (var m in workshop) if (m.DisplayPowered) Glow(m, new(.45f, .85f, 1), .3f);
        foreach (var (made, store, _) in batteries) if (store.StoredEnergyPct > .02f && !made.IsBrokenDown()) Glow(made, new(.45f, .8f, .75f), .12f + .2f * store.StoredEnergyPct, 2);
        if (flow > 0) foreach (float x in new[] { 19, 21.4f }) Frame.Sprite("Site/Effects/Glow", x, 10, AltitudeLayer.BuildingOnTop.AltitudeFor(), 3, 2.4f, 0, new(1, .6f, .25f), .35f + .1f * MathF.Sin(Now * .13f + x));
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "flow": flow = value * 1000; break;
            case "faults": faults = value > 0; break;
            case "charge": foreach (var b in batteries) b.Store.SetStoredEnergyPct(value < 0 ? b.Start : value); break;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("stored", batteries.Sum(b => b.Store.StoredEnergy) / 1000);
        yield return ("room", batteries.Sum(b => b.Store.Props.storedEnergyMax - b.Store.StoredEnergy) / 1000);
        yield return ("flow", flow);
        yield return ("running", workshop.Count(m => m.DisplayPowered));
    }
}
