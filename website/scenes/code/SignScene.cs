using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A base in which every room has its sign. The visitor adds, turns and removes signs.</summary>
internal sealed class SignScene() : Scene(26, 14)
{
    // In the order of the buttons on the page.
    private static readonly string[] Signs = ["PRF_FloorLampArrow", "PRF_GreenFloorLampArrow", "PRF_RedFloorLampArrow", "PRF_FloorLampX", "PRF_FloorInput", "PRF_FloorOutput", "PRF_IconExit",
        "PRF_IconPower", "PRF_IconGears", "PRF_IconFire", "PRF_IconCold", "PRF_IconResearch", "PRF_IconHospital", "PRF_IconClothes", "PRF_IconPrison", "PRF_IconGun",
        "PRF_IconDanger", "PRF_IconToxic", "PRF_IconGasmask", "PRF_IconSkull", "PRF_IconBarbedWire"];
    private LightMap light;
    private Building_BeltConveyor end;
    private int tool;

    private sealed class Colonist : Walker
    {
        internal IntVec3[] Stops;
        private int stop, wait = 30;
        protected override void Tick()
        {
            if (Walk() || --wait > 0) return;
            wait = Rand.Range(80, 300);
            stop = (stop + 1) % Stops.Length;
            pather.StartPath(Stops[stop]);
        }
    }

    internal override void Build()
    {
        Plant.Hour = 12;
        light = new(Map, 26, 14, _ => false);
        Fill(new(0, 0, 26, 14), Concrete);
        Fill(new(0, 6, 26, 2), White);
        // Rooms above and below the corridor.
        Walls(new(0, 13, 26, 1));
        foreach (int z in new[] { 5, 8 }) Walls(new(0, z, 26, 1));
        foreach (int x in new[] { 0, 5, 10, 15, 20, 25 }) Walls(new(x, 9, 1, 4));
        foreach (int x in new[] { 0, 5, 10, 15, 25 }) Walls(new(x, 0, 1, 5));
        foreach (int x in new[] { 2, 7, 12, 17, 22 }) new IntVec3(x, 0, 8).GetFirst<Wall>(Map).Destroy();
        foreach (int x in new[] { 2, 7, 12, 17 }) new IntVec3(x, 0, 5).GetFirst<Wall>(Map).Destroy();
        Fill(new(1, 9, 4, 4), Dark);
        Fill(new(6, 9, 9, 4), White);
        Fill(new(21, 9, 4, 4), Dark);
        Fill(new(1, 0, 4, 5), Dark);
        Fill(new(6, 0, 4, 5), White);
        Fill(new(16, 0, 9, 5), Dark);
        Fill(new(11, 0, 4, 4), Soil);

        foreach (var (def, x) in new[] { ("PRF_4k_Battery", 1), ("PRF_64k_Battery", 3) })
            ((Building)Place(def, x, 11)).GetComp<CompPowerBattery>().SetStoredEnergyPct(.8f);
        Place("PRF_ResearchTerminal", 6, 11);
        Decor("Analyzer", 9.1f, 12, 1.6f, 1.6f);
        Decor("Bed", 11.8f, 11.7f, 1.15f, 2.15f);
        Decor("Bed", 14.1f, 11.7f, 1.15f, 2.15f);
        Decor("BenchTailor", 17.6f, 12.1f, 3, 1.5f);
        Decor("Bed", 21.7f, 11.7f, 1.15f, 2.15f);
        Decor("Bed", 24.2f, 11.7f, 1.15f, 2.15f);
        Decor("Stove", 3, 1.4f, 2.6f, 1.4f);
        Decor("Logs", 1.8f, 3.3f, 1.3f, 1.1f);
        Decor("Crates", 7.1f, 1.8f, 1.8f, 1.6f);
        Decor("Crates", 8.8f, 1.7f, 1.8f, 1.6f);
        Decor("Sandbags", 12, .5f, 2, .7f);
        Decor("Sandbags", 14.2f, .5f, 2, .7f);
        Decor("Barrels", 23.9f, 3.9f, 1.5f, 1.5f);

        Machine("PRF_TypeOneAssembler_I", 19, 2, new(21, 0, 2), Recipe("Component", 240, "Component", 5));
        end = Belt(21, 2, 24, 2);

        Put("PRF_IconPower", 3, 9);
        Put("PRF_IconResearch", 7, 9);
        Put("PRF_IconHospital", 12, 9);
        Put("PRF_IconClothes", 17, 9);
        Put("PRF_IconPrison", 22, 9);
        Put("PRF_IconFire", 2, 4);
        Put("PRF_IconCold", 7, 4);
        Put("PRF_IconExit", 12, 4, 1);
        Put("PRF_IconGun", 11, 2);
        Put("PRF_IconBarbedWire", 14, 2);
        Put("PRF_IconGears", 17, 4);
        Put("PRF_FloorInput", 17, 2, 1);
        Put("PRF_FloorOutput", 21, 1, 1);
        Put("PRF_FloorLampX", 20, 4);
        Put("PRF_IconToxic", 23, 4);
        foreach (int x in new[] { 1, 4, 9 }) Put("PRF_GreenFloorLampArrow", x, 6);
        foreach (int x in new[] { 24, 20, 15 }) Put("PRF_GreenFloorLampArrow", x, 6, 2);
        Put("PRF_GreenFloorLampArrow", 12, 6, 1);
        Walker.Make<Colonist>("ScientistA", new(3, 0, 7), Map).Stops = [new(12, 0, 7), new(12, 0, 10), new(18, 0, 7), new(17, 0, 10), new(7, 0, 7), new(8, 0, 10)];
        Walker.Make<Colonist>("ScientistB", new(20, 0, 7), Map).Stops = [new(16, 0, 7), new(17, 0, 3), new(12, 0, 7), new(12, 0, 2), new(2, 0, 7), new(3, 0, 3), new(22, 0, 7)];
    }
    private void Put(string def, int x, int z, int turn = 0)
    {
        Place(def, x, z, turn);
        light.Changed = true;
    }
    internal override void Tick()
    {
        if (Now % 5 == 0) end.GetThingBy()?.Destroy();
    }
    internal override void Draw()
    {
        base.Draw();
        light.Draw();
    }
    internal override void Pointer(string kind, float x, float z)
    {
        var at = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        if (kind != "down" || !at.InBounds(Map)) return;
        var old = LightMap.Lamps(Map).Select(l => l.Lamp).FirstOrDefault(l => l.Position == at);
        light.Changed = true;
        if (tool == Signs.Length) { old?.Destroy(); return; }
        if (old?.def.defName == Signs[tool]) { old.Rotation = new((old.Rotation.AsInt + 1) % 4); return; }
        // A sign also stands on top of a machine, but not on a bare wall of this base.
        if (at.GetFirst<Wall>(Map) != null) return;
        old?.Destroy();
        Put(Signs[tool], at.x, at.z);
    }
    internal override void Set(string name, float value)
    {
        if (name == "sign") tool = (int)value;
        if (name == "hour") { Plant.Hour = value; light.Changed = true; }
    }
    internal override IEnumerable<(string, float)> State()
    {
        int signs = LightMap.Lamps(Map).Count();
        yield return ("signs", signs);
        yield return ("steel", signs * 2);
        yield return ("silver", signs);
    }
}
