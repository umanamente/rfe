using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

/// <summary>What the mod's drawing and driving code needs to know about a wagon. Stock, links and orders belong to the game.</summary>
public sealed class Wagon(int model) : Building
{
    internal readonly int Model = model;
    internal readonly List<Module> Installed = [];
    internal readonly List<Thing> Cargo = [];
    internal Pose Place;
    internal int LastPark, DroneCapacity, DronesDocked;
    internal float Fuel = 20;
    internal new bool Spawned = true;
    internal bool Network => Model != 1;
    internal int Level(Module m) => Installed.Count(x => x == m);
    internal Chassis Profile => new(Model, Level(Module.Steering), Level(Module.Tyres));
    internal int Capacity => Network ? 2 + Level(Module.Hold) : Level(Module.Hold) switch { 0 => 4, 1 => 6, 2 => 7, _ => 8 };
    internal int Setup => 180 - 30 * Level(Module.Jacks);
    internal int Range => Level(Module.Tank) switch { 0 => 30, 1 => 36, 2 => 41, _ => 45 };
    internal float Speed => Level(Module.Engine) switch { 0 => 1.5f, 1 => 1.8f, 2 => 2.1f, _ => 2.3f };
    internal IReadOnlyList<Thing> DisplayCargo(IEnumerable<Thing> contents) => contents.ToList();
    // The site shows no conduits, so nothing charges the wagon.
    internal readonly WagonGlow Glow = new();
    internal IntVec3 WireNearby => IntVec3.Invalid;
    // The place is a pose of the planned route, and this wagon has no definition to find a centre with.
    public override Vector3 DrawPos => default;
}

/// <summary>Stands in for the light between a conduit and the wagon.</summary>
internal sealed class WagonGlow
{
    internal void Draw(Wagon owner, Map map, IntVec3 position, Vector3 wagon, IntVec3 source) { }
}

internal static class WagonRoad
{
    internal static Pose Location(Wagon w) => w.Place;
}

/// <summary>One trip on a route that the mod has planned, at the speeds that its schedule allows.</summary>
internal sealed class WagonTransit
{
    private readonly DriveSchedule schedule;
    private double clock;
    private int wait;
    private double pace = 1;
    private bool braking;
    internal readonly Wagon Vehicle;
    internal readonly DriveLeg[] Trip;
    internal IntVec3 CuttingCell = IntVec3.Invalid;
    internal int CuttingTicks;

    internal WagonTransit(Wagon vehicle, List<DriveLeg> route)
    {
        (Vehicle, Trip, wait) = (vehicle, route.ToArray(), vehicle.Setup / 3);
        schedule = new(Trip, vehicle.Profile, vehicle.Speed);
    }
    internal bool Spawned => true;
    internal bool Continuous => true;
    internal bool Charging => false;
    internal IntVec3 Wire => IntVec3.Invalid;
    internal Map Map => Vehicle.Map;
    internal IntVec3 Position => Vehicle.Position;
    internal bool Cutting => CuttingCell.IsValid;
    internal bool Done => clock >= schedule.Duration;
    internal double Left => schedule.Duration - clock;
    internal Pose End => Trip[^1].Step.To(Trip[^1].From);
    internal int RenderLeg => schedule.LegAt(clock);
    internal float Pads => Mathf.Clamp01(wait * 3f / Vehicle.Setup);
    internal IEnumerable<Thing> Items => Vehicle.Cargo;
    internal double Speed => wait > 0 || Cutting ? 0 : schedule.SpeedAt(RenderLeg, clock) * pace;
    // A trip of the game's older saves moves in whole steps. The site has none.
    internal Pose Here => Trip[RenderLeg].From;
    internal Motion Step => null;
    internal double Progress => 0;
    internal Body DriveBody(int section, out double yaw) => schedule.Sample(RenderLeg, clock, section, out yaw);
    internal Vector3 DrawPos
    {
        get
        {
            var a = DriveBody(0, out _).Centre;
            if (Vehicle.Profile.Flex) a = (a + DriveBody(Vehicle.Profile.Length - 1, out _).Centre) * .5;
            return new((float)a.X + .5f, AltitudeLayer.Building.AltitudeFor(), (float)a.Z + .5f);
        }
    }
    /// <summary>The cells under the wagon a moment from now.</summary>
    internal HashSet<StepCell> Ahead(double seconds)
    {
        double at = Math.Min(schedule.Duration, clock + seconds);
        int leg = schedule.LegAt(at);
        var cells = new HashSet<StepCell>();
        WagonFreeDrive.Cover(cells, WagonFreeDrive.At(Trip[leg], Vehicle.Profile, schedule.Distance(leg, at)), Vehicle.Profile, Trip[leg]);
        return cells;
    }
    internal void Advance()
    {
        if (wait > 0) { wait--; return; }
        // Braking and starting again take the same time as everywhere on the way.
        double change = 1.8 / 60 / Math.Max(.3, schedule.SpeedAt(RenderLeg, clock));
        pace = Math.Clamp(pace + (braking || Cutting ? -change : change), 0, 1);
        braking = false;
        clock = Math.Min(schedule.Duration, clock + pace / 60);
    }
    /// <summary>Slows down for this moment.</summary>
    internal void Brake() => braking = true;
}
