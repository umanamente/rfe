using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.CultivatorTools;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Two equal fields sown on the same day. Only the left one lies inside the circle of the sprinklers.</summary>
internal sealed class SprinklerScene() : Scene(26, 14)
{
    private static readonly CellRect Near = new(4, 2, 9, 10), Far = new(16, 2, 9, 10);
    private static readonly IntVec3[] Spots = [new(2, 0, 7), new(2, 0, 5), new(2, 0, 9), new(3, 0, 6)];
    private readonly List<Building_Sprinkler> sprinklers = new();
    private readonly List<Plant> near = new(), far = new();
    private readonly Queue<IntVec3> watered = new();
    private readonly List<(float X, float Z)> lamps = [(14.5f, 3.5f), (14.5f, 10.5f), (3.4f, 12.4f), (24.4f, 12.4f), (3.4f, 1.1f), (24.4f, 1.1f)];
    private int model = 1, amount = 1, crop, hours = 2, sown, rest;
    private float nearReady, farReady;
    private bool power = true;

    internal override void Build()
    {
        Plant.Lamps = false;
        Plant.Fed = p => { watered.Enqueue(p.Position); if (watered.Count > 40) watered.Dequeue(); };
        Fill(new(13, 0, 3, 14), Concrete);
        Fill(new(0, 0, 4, 14), Concrete);
        Fill(new(0, 12, 26, 2), Concrete);
        Fill(new(0, 0, 26, 2), Concrete);
        Fill(new(25, 0, 1, 14), Concrete);
        foreach (var rect in new[] { Near, Far }) { Field(rect); Zone(new Zone_Growing { Crop = Crops.All[0] }, rect); }
        foreach (var (x, z) in lamps) Decor("Lamp", x, z, .9f, .9f);
        Decor("Barrels", 1.2f, 11.6f, 1.6f, 1.6f);
        Decor("Crates", 14.5f, 7.2f, 1.7f, 1.5f);
        Decor("Cabinet", 1.2f, 2.2f, 1.6f, 1.6f);
        Install();
        Sow();
    }
    private void Install()
    {
        foreach (var s in sprinklers) s.Destroy();
        sprinklers.Clear();
        for (int i = 0; i < amount; i++) sprinklers.Add((Building_Sprinkler)Place(model == 1 ? "PRF_Sprinkler_I" : "PRF_Sprinkler_II", Spots[i].x, Spots[i].z));
        foreach (var s in sprinklers) s.GetComp<CompPowerTrader>().PowerOn = power;
        watered.Clear();
    }
    private void Sow()
    {
        foreach (var (rect, plants) in new[] { (Near, near), (Far, far) })
        {
            foreach (var p in plants) p.Destroy();
            plants.Clear();
            foreach (var c in rect.Cells) plants.Add(Crops.Sow(Crops.All[crop], c, Map, .001f + Rand.Value * .03f));
        }
        sown = Now;
        nearReady = farReady = rest = 0;
    }

    internal override void Tick()
    {
        const int part = 25;
        int ticks = Math.Max(1, hours * GenDate.TicksPerHour / 60);
        for (int done = 0; done < ticks; done += part)
        {
            int span = Math.Min(part, ticks - done);
            Find.TickManager.Lapse(span, Water);
            foreach (var p in near) p.Grow(span);
            foreach (var p in far) p.Grow(span);
        }
        if (nearReady == 0 && Ripe(near) == 1) nearReady = Age;
        if (farReady == 0 && Ripe(far) == 1) farReady = Age;
        if (nearReady > 0 && farReady > 0 && ++rest > 360) Sow();
    }
    private void Water()
    {
        foreach (var s in sprinklers) s.DoTick();
    }
    private float Age => (Now - sown) / (float)GenDate.TicksPerDay;
    private static float Ripe(List<Plant> plants) => plants.Count(p => p.Growth > .999f) / (float)plants.Count;
    private static float Mean(List<Plant> plants) => plants.Average(p => p.Growth);

    internal override void Draw()
    {
        base.Draw();
        int i = 0;
        if (power) foreach (var c in watered) Frame.Sprite("Site/Effects/Glow", c.x + .5f, c.z + .5f, AltitudeLayer.MoteLow.AltitudeFor(), 1.1f, 1.1f, 0, new(.45f, .78f, 1), .05f + .6f * i++ / watered.Count);
        Frame.Edges(GenRadial.RadialPattern.Take(GenRadial.NumCellsInRadius(12)).Select(c => c + Spots[0]).Where(c => c.InBounds(Map)).ToList(), new(1, 1, 1, .55f));
        float night = Plant.Lamps ? 0 : 1 - Plant.Sun;
        if (night > 0) Frame.Sprite("", 13, 7, AltitudeLayer.MetaOverlays.AltitudeFor(), 40, 30, 0, new(.05f, .08f, .2f), night * .5f);
        if (Plant.Lamps) foreach (var (x, z) in lamps) Frame.Sprite("Site/Effects/Glow", x, z, AltitudeLayer.MoteOverhead.AltitudeFor(), 5, 5, 0, new(1, .92f, .7f), .3f);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "model": model = (int)value; Install(); break;
            case "amount": amount = (int)value; Install(); break;
            case "crop": if (crop != (int)value) { crop = (int)value; Sow(); } break;
            case "pace": hours = (int)value; break;
            case "lamps": Plant.Lamps = value > 0; break;
            case "sow": Sow(); break;
            case "power": power = value > 0; Install(); break;
        }
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("age", Age);
        yield return ("hour", Now % GenDate.TicksPerDay / GenDate.TicksPerHour);
        yield return ("near", Mean(near));
        yield return ("far", Mean(far));
        yield return ("nearReady", nearReady);
        yield return ("farReady", farReady);
        yield return ("watts", power ? sprinklers.Sum(s => -s.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
