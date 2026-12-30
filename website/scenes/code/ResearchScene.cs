using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Web;

/// <summary>A laboratory. Two scientists take turns at a hi-tech bench and a terminal, and a S.A.L. machine works at another terminal.</summary>
internal sealed class ResearchScene() : Scene(25, 13)
{
    // Work of the projects of the mod that need the terminal, in the order of the page.
    private static readonly int[] Projects = [1000, 2000, 2250, 3500, 4000, 5000, 6000];
    private const int BenchX = 10, BenchZ = 9;
    private readonly List<Building> linked = new();
    private readonly List<Scientist> staff = new();
    private Building_ResearchBench bench, desk, robotDesk;
    private Building_AutoMachineTool robot;
    private Building[] Terminals => [.. linked, desk, robotDesk];
    private bool power = true, work = true, robotOn = true;
    private int terminals = 2, project;
    private float done, speed;

    /// <summary>Walks to a free bench, reads for a while and then has a break.</summary>
    private sealed class Scientist : Walker
    {
        internal System.Func<Building_ResearchBench> Next;
        internal static bool Working = true;
        private Building_ResearchBench bench;
        private int wait = 20;
        private IntVec3 goal;
        internal Building_ResearchBench At => jobs.curDriver is JobDriver_Research { ended: false } ? bench : null;
        internal Building_ResearchBench Goal => bench;
        internal void Leave()
        {
            if (jobs.curDriver is { } driver) driver.ended = true;
            (jobs.curJob, jobs.curDriver) = (null, null);
            if (bench != null) CompResearchDisplay.WorkChanged(bench);
            bench = null;
        }
        protected override void Tick()
        {
            if (Walk()) return;
            if (bench != null && Position == goal && At == null)
            {
                Rotation = Rot4.North;
                jobs.curJob = new() { targetA = bench };
                jobs.curDriver = new JobDriver_Research(jobs.curJob);
                CompResearchDisplay.WorkChanged(bench);
                wait = Rand.Range(900, 1500);
            }
            if (!Working && At != null) wait = 0;
            if (--wait > 0) return;
            bool wasBusy = bench != null;
            var last = bench;
            Leave();
            bench = Working && !wasBusy ? Next() : null;
            goal = bench?.InteractionCell ?? new(Rand.Range(7, 16), 0, Rand.Range(4, 7));
            wait = Rand.Range(90, 200);
            pather.StartPath(goal);
        }
    }

    internal override void Build()
    {
        Fill(new(0, 0, 25, 13), Concrete);
        Fill(new(2, 6, 21, 5), White);
        Fill(new(2, 1, 21, 4), Dark);
        Walls(new(0, 12, 25, 1));
        bench = Bench();
        Link();
        desk = (Building_ResearchBench)Place("PRF_ResearchTerminal", 4, 3);
        robotDesk = (Building_ResearchBench)Place("PRF_ResearchTerminal", 18, 3);
        robot = (Building_AutoMachineTool)Place("PRF_AutoCrafter", robotDesk.InteractionCell.x, robotDesk.InteractionCell.z);
        Decor("Analyzer", 18.4f, 9.6f, 2.1f, 2.1f);
        Decor("Board", 10.5f, 12, 3.6f, 1.2f);
        Decor("Plant", 1.2f, 10.8f, 1.5f, 1.5f);
        Decor("Plant", 23.4f, 10.8f, 1.5f, 1.5f);
        Decor("Rack", 21.6f, 9.6f, 2, 1.9f);
        Decor("Cabinet", 2.6f, 9.6f, 1.6f, 1.6f);
        Decor("Table", 11, 3, 3, 2);
        Decor("Rack", 22, 3, 2, 1.8f);
        Decor("Cabinet", 8, 1.8f, 1.5f, 1.5f);
        Decor("Barrels", 14.4f, 1.8f, 1.3f, 1.3f);
        foreach (var name in new[] { "ScientistA", "ScientistB" })
        {
            var person = Walker.Make<Scientist>(name, new(9 + staff.Count * 4, 0, 5), Map);
            person.Next = () => new[] { bench, desk }.FirstOrDefault(b => staff.All(s => s.Goal != b));
            staff.Add(person);
        }
        Apply();
    }
    private Building_ResearchBench Bench()
    {
        var def = new ThingDef
        {
            defName = "HiTechResearchBench", label = "hi-tech research bench", thingClass = typeof(Building_ResearchBench), size = new(5, 2), passability = Traversability.Impassable,
            graphicData = new() { texPath = "Site/Scenery/BenchResearch", drawSize = new(5.3f, 2.12f) }, comps = [new CompProperties_AffectedByFacilities()],
        };
        return (Building_ResearchBench)GenSpawn.Spawn(ThingMaker.MakeThing(def), new(BenchX, 0, BenchZ), Map, Rot4.North);
    }
    private void Link()
    {
        foreach (var old in linked) { old.GetComp<CompFacility>().Unlink(bench); old.Destroy(); }
        linked.Clear();
        for (int i = 0; i < terminals; i++)
        {
            var terminal = (Building)Place("PRF_ResearchTerminal", i == 0 ? 14 : 5, BenchZ);
            terminal.GetComp<CompFacility>().Link(bench);
            linked.Add(terminal);
        }
    }
    private void Apply()
    {
        foreach (var b in Terminals) b.GetComp<CompPowerTrader>().PowerOn = power;
        robot.GetComp<CompPowerTrader>().PowerOn = power && robotOn;
        Scientist.Working = work && power;
    }
    internal override void Tick()
    {
        // The display of the machine changes together with its work.
        if (Now % 30 == 0) CompResearchDisplay.WorkChanged(robotDesk);
        speed = 0;
        foreach (var s in staff)
            if (s.At == bench) speed += 1.1f + .2f * (power ? linked.Count : 0);
            else if (s.At == desk) speed += .65f;
        if (power && robotOn && robot.IsResearching(robotDesk)) speed += .65f;
        // An hour of reading takes a second here.
        if ((done += speed * 1.5f) < Projects[project]) return;
        done = 0;
        project = (project + 1) % Projects.Length;
    }
    internal override void Draw()
    {
        base.Draw();
        if (power) foreach (var b in Terminals) Glow(b, new(.45f, .78f, .81f), .35f, 3);
        // The link that the game shows for a selected bench.
        foreach (var b in linked) Line(bench.DrawPos, b.DrawPos, power);
    }
    private static void Line(Vector3 a, Vector3 b, bool on) =>
        Frame.Sprite("", (a.x + b.x) / 2, a.z - 1.18f, AltitudeLayer.Filth.AltitudeFor(3), System.Math.Abs(a.x - b.x), .07f, 0, on ? new(.35f, .85f, .75f) : new(.8f, .3f, .25f), .8f);
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; break;
            case "staff": work = value > 0; break;
            case "robot": robotOn = value > 0; break;
            case "links": if (terminals == (int)value) return; terminals = (int)value; Link(); break;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("project", project);
        yield return ("done", done / Projects[project]);
        yield return ("bonus", power ? linked.Count * 20 : 0);
        yield return ("speed", speed);
        yield return ("watts", power ? -Terminals.Sum(b => b.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
