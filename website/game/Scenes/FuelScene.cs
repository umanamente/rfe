using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Industry;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>One mixed belt with logs, chemfuel and shells. Fueling dispensers take what their generator or mortar needs.</summary>
internal sealed class FuelScene() : Scene(27, 13)
{
    private static readonly string[] Fuels = ["Wood", "Chemfuel", "Shell"];
    private readonly List<Building> generators = new();
    private readonly List<Mortar> mortars = new();
    private readonly List<Building> dispensers = new();
    private readonly bool[] supply = [true, true, true];
    private Building_BeltConveyor end;
    private bool power = true;
    private int next;
    private float used;

    /// <summary>A mortar that fires a while after it was loaded. The dispenser of the mod knows its kind from the game.</summary>
    private sealed class Mortar : Building_TurretGun
    {
        internal int Loaded = -1, Fired = -9999, Shots;
        internal CompChangeableProjectile Barrel => gun.TryGetComp<CompChangeableProjectile>();
        protected override void Tick()
        {
            base.Tick();
            if (!Barrel.Loaded) { Loaded = -1; return; }
            int now = Find.TickManager.TicksGame;
            if (Loaded < 0) Loaded = now;
            if (now - Loaded < 210) return;
            Barrel.Notify_ProjectileLaunched();
            (Loaded, Fired) = (-1, now);
            Shots++;
        }
    }

    internal override void Build()
    {
        RuntimeHelpers.RunClassConstructor(typeof(Building_FuelingMachine).Assembly.GetType("ProjectRimFactory.Industry.RegisterVanillaMortarsAsRefuelable").TypeHandle);
        Fill(new(0, 0, 27, 13), Soil);
        Fill(new(0, 1, 16, 11), Concrete);
        Fill(new(1, 7, 14, 4), Dark);
        Fill(new(1, 2, 14, 4), Dark);
        Fill(new(16, 5, 10, 3), Concrete);
        Fill(new(18, 8, 3, 3), Concrete);
        Fill(new(22, 2, 3, 3), Concrete);
        Walls(new(0, 12, 16, 1));
        end = Belt(0, 6, 25, 6);
        foreach (int x in new[] { 3, 7, 11 }) Generator(x, 8, "Wood");
        foreach (int x in new[] { 5, 10 }) Generator(x, 3, "Chemfuel");
        Gun(19, 8, 0);
        Gun(23, 3, 2);
        Decor("Logs", 1.4f, 9.4f, 1.3f, 1.3f);
        Decor("Logs", 1.5f, 8.2f, 1.2f, 1.2f);
        Decor("Cabinet", 14.3f, 10.2f, 1.6f, 1.6f);
        Decor("Barrels", 2, 3.4f, 1.7f, 1.7f);
        Decor("Barrels", 13.4f, 3.2f, 1.6f, 1.6f);
        Decor("Crates", 8.2f, 3.2f, 1.6f, 1.4f);
        foreach (var (x, z) in new[] { (17.4f, 9.6f), (21.4f, 10.2f), (25.2f, 9.2f), (19.4f, 2.8f), (17.6f, 3.6f), (24.4f, 11.4f) }) Decor("Grass" + ((int)x % 3 + 1), x, z, .9f, .9f);
        Decor("Rock2", 18, 1.6f, 1.8f, 1.8f);
        Decor("Rock1", 24.6f, 10.4f, 1.7f, 1.7f);
        Apply();
    }
    private static ThingFilter Only(string fuel)
    {
        var filter = new ThingFilter();
        foreach (var other in Fuels) filter.SetAllow(Goods.Get(other), other == fuel);
        return filter;
    }
    private Building Customer(string name, string picture, System.Type type, CompProperties part, int x, int z)
    {
        var def = new ThingDef { defName = name, label = name, thingClass = type, size = new(2, 2), passability = Traversability.PassThroughOnly, building = new(), graphicData = new() { texPath = "Site/Scenery/" + picture, drawSize = new(2.1f, 2.1f) } };
        if (part != null) def.comps.Add(part);
        return (Building)GenSpawn.Spawn(ThingMaker.MakeThing(def), new(x, 0, z), Map, Rot4.North);
    }
    private void Generator(int x, int z, string fuel)
    {
        var made = Customer("Generator" + fuel, fuel == "Wood" ? "Generator" : "GeneratorChem", typeof(Building), new CompProperties_Refuelable { fuelCapacity = 30, fuelFilter = Only(fuel) }, x, z);
        made.GetComp<CompRefuelable>().Refuel(8 + x * 3 % 14);
        generators.Add(made);
        Dispenser(x, z);
    }
    private void Dispenser(int x, int z) => dispensers.Add((Building)Place("PRF_FuelingMachine", x, z > 6 ? 7 : 5, z > 6 ? 0 : 2));
    private void Gun(int x, int z, int wait)
    {
        var mortar = (Mortar)Customer("Mortar", "Mortar", typeof(Mortar), null, x, z);
        mortar.def.building.IsMortar = true;
        var gun = new ThingDef { defName = "MortarGun", thingClass = typeof(ThingWithComps), comps = [new() { compClass = typeof(CompChangeableProjectile) }] };
        mortar.gun = ThingMaker.MakeThing(gun);
        mortar.Barrel.allowedShellsSettings.filter.CopyAllowancesFrom(Only("Shell"));
        mortars.Add(mortar);
        Dispenser(x, z);
    }
    private void Apply() { foreach (var d in dispensers) d.GetComp<CompPowerTrader>().PowerOn = power; }

    internal override void Tick()
    {
        end.GetThingBy()?.Destroy();
        foreach (var g in generators)
        {
            var tank = g.GetComp<CompRefuelable>();
            float before = tank.Fuel;
            tank.ConsumeFuel(.01f);
            used += before - tank.Fuel;
        }
        if (Now % 45 != 0) return;
        for (int i = 0; i < 3 && !supply[next % 3]; i++) next++;
        if (supply[next % 3] && Send(0, 6, Fuels[next % 3], next % 3 == 2 ? 1 : 10)) next++;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 6.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        float top = AltitudeLayer.MoteOverhead.AltitudeFor();
        foreach (var g in generators)
        {
            var (tank, at) = (g.GetComp<CompRefuelable>(), g.DrawPos);
            bool wood = g.def.defName == "GeneratorWood";
            Bar(at.x, g.Position.z > 6 ? at.z + 1.25f : at.z - 1.25f, tank.FuelPercentOfMax);
            if (!tank.HasFuel) continue;
            Glow(g, wood ? new(1, .55f, .2f) : new(.45f, .95f, .85f), .4f + .06f * Mathf.Sin(Now * .13f + at.x), 2);
            for (int i = 0; i < 4; i++)
            {
                float age = (Now * .011f + i * .25f + at.x * .13f) % 1;
                Frame.Sprite("Site/Effects/Puff", at.x - .42f + age * .5f, at.z + .7f + age * 1.5f, top, .35f + age * .8f, .35f + age * .8f, age * 90 + i * 70, wood ? new(.6f, .58f, .56f) : new(.75f, .8f, .82f), .5f * (1 - age));
            }
        }
        foreach (var m in mortars)
        {
            var at = m.DrawPos;
            int age = Now - m.Fired;
            Bar(at.x, m.Position.z > 6 ? at.z + 1.25f : at.z - 1.25f, m.Barrel.Loaded ? Mathf.Clamp01((Now - m.Loaded) / 210f) : 0);
            if (age is < 0 or > 130) continue;
            if (age < 14) Frame.Sprite("Site/Effects/Glow", at.x, at.z + .9f, top, 3.4f - age * .1f, 3.4f - age * .1f, 0, new(1, .75f, .35f), 1 - age / 14f);
            if (age < 60) Frame.Sprite("Site/Items/Shell", at.x + age * .03f, at.z + 1 + age * .17f, top, .8f, .8f, 0, Color.white, 1);
            for (int i = 0; i < 5; i++) Frame.Sprite("Site/Effects/Puff", at.x + (i - 2) * (.15f + age * .004f), at.z + 1 + (i % 2 + 1) * age * .006f, top, .7f + age * .008f, .7f + age * .008f, i * 70 + age, new(.8f, .78f, .74f), .6f * (1 - age / 130f));
        }
    }
    private static void Bar(float x, float z, float part)
    {
        float y = AltitudeLayer.MetaOverlays.AltitudeFor();
        Frame.Sprite("", x, z, y, 1.7f, .2f, 0, new(.08f, .1f, .11f), .9f);
        if (part > .01f) Frame.Sprite("", x - .82f * (1 - part), z, y + .01f, 1.64f * part, .13f, 0, new(.95f, .68f, .28f), 1);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; Apply(); break;
            case "wood": supply[0] = value > 0; break;
            case "chem": supply[1] = value > 0; break;
            case "shell": supply[2] = value > 0; break;
            case "level": foreach (var g in generators) g.GetComp<CompRefuelable>().TargetFuelLevel = value; break;
        }
    }
    internal override void Pointer(string kind, float x, float z)
    {
        if (kind == "down" && generators.Find(g => g.OccupiedRect().Contains(new((int)x, 0, (int)z)))?.GetComp<CompRefuelable>() is { } tank) tank.ConsumeFuel(99);
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("running", generators.Count(g => g.GetComp<CompRefuelable>().HasFuel));
        yield return ("used", used);
        yield return ("shots", mortars.Sum(m => m.Shots));
        yield return ("watts", power ? -dispensers.Sum(d => d.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
