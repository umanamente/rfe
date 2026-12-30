using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RT_Fuse;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Two power grids with batteries. A short circuit empties the batteries, and the breaker takes the surge as far as it can.</summary>
internal sealed class BreakerScene() : Scene(22, 12)
{
    private sealed class Grid
    {
        internal readonly List<CompPowerBattery> Stores = new();
        internal Building Breaker;
        internal Vector3 Fault;
        internal IntVec3 Post;
        internal int Result, Sparks, Since;
        internal float Burnt;
        internal CompFlickable Switch => Breaker.GetComp<CompFlickable>();
        internal float Charge => Stores.Sum(b => b.StoredEnergy);
    }
    private readonly Grid[] grids = [new() { Fault = new(2.5f, 0, 4.1f), Post = new(7, 0, 4) }, new() { Fault = new(13.5f, 0, 4.1f), Post = new(18, 0, 4) }];
    private float level = .45f;
    private bool help = true, faults;
    private Electrician electrician;

    /// <summary>Turns a tripped breaker on again, as colonists do when a switch waits for them.</summary>
    private sealed class Electrician : Walker
    {
        internal Func<Grid> Task;
        private Grid task;
        private int work;
        private static readonly IntVec3 Home = new(10, 0, 1);
        protected override void Tick()
        {
            if (Walk()) return;
            var next = Task();
            if (next != task)
            {
                (task, work) = (next, 0);
                pather.StartPath(task?.Post ?? Home);
                return;
            }
            if (task == null) { Rotation = Rot4.South; return; }
            Rotation = Rot4.North;
            if (++work == 60) task.Switch.SwitchIsOn = true;
        }
    }

    internal override void Build()
    {
        Fill(new(0, 0, 22, 12), Concrete);
        Fill(new(1, 6, 9, 5), Dark);
        Fill(new(12, 6, 9, 5), Dark);
        Fill(new(0, 0, 22, 2), White);
        Fill(new(0, 2, 22, 1), Stripes);
        Walls(new(0, 11, 22, 1));
        Walls(new(10, 6, 2, 5));
        foreach (var (x, z, w, turn) in new (float, float, float, float)[] { (5, 5.5f, 7.6f, 0), (2.5f, 4.4f, 2.6f, 90), (2.5f, 7, 3.2f, 90), (6.5f, 6.6f, 2.4f, 90),
            (16.4f, 5.5f, 8.4f, 0), (13.5f, 4.4f, 2.6f, 90), (13, 7, 3.2f, 90), (16, 6.6f, 2.4f, 90), (19.5f, 6.6f, 2.4f, 90) }) Decor("Cable", x, z, w, .3f, turn, AltitudeLayer.Floor);
        foreach (var (x, z) in new[] { (2.5f, 5.5f), (6.5f, 5.5f), (13.5f, 5.5f), (13, 5.5f), (16, 5.5f), (19.5f, 5.5f) }) Decor("CableJoint", x, z, .55f, .55f, 0, AltitudeLayer.Floor);
        Decor("Generator", 2.5f, 8.7f, 2.4f, 2.4f);
        Decor("Generator", 13, 8.7f, 1.9f, 1.9f);
        Decor("BenchMachine", 2.6f, 3.3f, 2.8f, 1.2f);
        Decor("BenchMachine", 13.6f, 3.3f, 2.8f, 1.2f);
        Decor("Cabinet", 9, 9.7f, 1.2f, 1.2f);
        Store(0, "PRF_64k_Battery", 6, 7);
        Store(1, "PRF_64k_Battery", 15, 7);
        Store(1, "PRF_256k_Battery", 18, 7);
        grids[0].Breaker = (Building)Place("Building_RTCircuitBreaker_30k", 7, 5, 1);
        grids[1].Breaker = (Building)Place("Building_RTCircuitBreaker_300k", 18, 5, 1);
        electrician = Walker.Make<Electrician>("ScientistB", new(10, 0, 1), Map);
        electrician.Task = () => help ? grids.FirstOrDefault(g => g.Switch.WantsFlick() && Now - g.Since > 150) : null;
    }
    private void Store(int grid, string def, int x, int z)
    {
        var store = ((Building)Place(def, x, z)).GetComp<CompPowerBattery>();
        store.SetStoredEnergyPct(level);
        grids[grid].Stores.Add(store);
    }
    /// <summary>The game empties all batteries of the grid. The charge that no breaker takes explodes.</summary>
    private void Short(Grid grid)
    {
        float charge = grid.Charge;
        if (charge < 200) return;
        foreach (var b in grid.Stores) b.SetStoredEnergyPct(0);
        bool ready = grid.Switch.SwitchIsOn;
        float rest = grid.Breaker.GetComp<CompRTFuse>().Mitigate(charge);
        (grid.Since, grid.Sparks) = (Now, 40);
        grid.Result = rest > 0 ? 3 : ready ? 1 : 2;
        if (rest <= 0) return;
        float radius = Mathf.Clamp(MathF.Sqrt(rest) * .05f, 1.5f, 14.9f);
        grid.Burnt = 1;
        Effects.Explosion(Map, new((int)grid.Fault.x, 0, (int)grid.Fault.z), Math.Min(radius, 5), false);
    }
    internal override void Tick()
    {
        foreach (var g in grids)
        {
            if (g.Sparks > 0 && g.Sparks-- % 8 == 0) Effects.Spark(g.Fault, Rand.Range(0, 360), 2.4f);
            g.Burnt = Math.Max(0, g.Burnt - 1 / 1200f);
            // The generators fill the batteries again. The site makes this much faster than the game.
            if (Now - g.Since > 90) foreach (var b in g.Stores) if (b.StoredEnergyPct < level) b.SetStoredEnergyPct(Math.Min(level, b.StoredEnergyPct + level / 420));
        }
        if (faults && Now % 900 == 0) Short(grids[Now / 900 % 2]);
    }
    internal override void Draw()
    {
        base.Draw();
        foreach (var g in grids)
        {
            if (g.Burnt > 0) Frame.Sprite("Site/Scenery/Ash", g.Fault.x, g.Fault.z, AltitudeLayer.Filth.AltitudeFor(3), 3.4f, 3, 0, new(.3f, .27f, .25f), Math.Min(1, g.Burnt * 2) * .8f);
            float flash = Math.Max(0, 1 - (Now - g.Since) / 45f);
            if (g.Result == 0 || flash <= 0) continue;
            Frame.Sprite("Site/Effects/Glow", g.Fault.x, g.Fault.z, AltitudeLayer.MoteOverhead.AltitudeFor(), 3.2f, 3.2f, 0, new(.75f, .9f, 1), flash);
            if (g.Result != 2) Glow(g.Breaker, new(1, .8f, .4f), flash, 3);
        }
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "level": level = value; foreach (var g in grids) { g.Since = Now - 100; foreach (var b in g.Stores) b.SetStoredEnergyPct(value); } break;
            case "help": help = value > 0; break;
            case "faults": faults = value > 0; break;
            case "add": if (value < 2) Short(grids[(int)value]); else foreach (var g in grids) Short(g); break;
        }
    }
    internal override void Pointer(string kind, float x, float z)
    {
        if (kind != "down") return;
        var at = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (grids.FirstOrDefault(g => g.Breaker.OccupiedRect().ExpandedBy(1).Contains(at)) is { } grid)
        {
            // A switch by hand: the colony wants what you chose.
            grid.Switch.Wanted = !grid.Switch.SwitchIsOn;
            grid.Switch.SwitchIsOn = grid.Switch.Wanted;
        }
        else Short(grids[x < 11 ? 0 : 1]);
    }
    internal override IEnumerable<(string, float)> State()
    {
        for (int i = 0; i < 2; i++)
        {
            yield return ("charge" + i, grids[i].Charge / 1000);
            yield return ("on" + i, grids[i].Switch.SwitchIsOn ? 1 : 0);
            yield return ("result" + i, Now - grids[i].Since < 420 ? grids[i].Result : 0);
        }
    }
}
