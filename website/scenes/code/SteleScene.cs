using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A memorial garden: three steles from a stone of your choice and the five works of the art machine, four of them under sheets.</summary>
internal sealed class SteleScene() : Scene(21, 12)
{
    // The colors that the game gives to its own blocks.
    private static readonly ThingDef[] Stones = new (string Name, int R, int G, int B)[] { ("Marble", 132, 135, 132), ("Granite", 105, 95, 97), ("Limestone", 158, 153, 135), ("Sandstone", 126, 104, 94), ("Slate", 70, 70, 70) }
        .Select(s => new ThingDef { defName = "Stele" + s.Name, label = s.Name, IsStuff = true, stuffProps = new() { color = new(s.R / 255f, s.G / 255f, s.B / 255f) } }).ToArray();
    private static readonly (string Def, int X, int Z)[] Steles = [("RFE_SteleAncientConveyor", 3, 7), ("RFE_StelePegasusWing", 10, 7), ("RFE_SteleSplitter", 16, 7)];
    private static readonly (string Def, int X, int Z)[] Works = [("RFEPrinter", 2, 3), ("RFEInfinityBelt", 6, 3), ("ThornsworthMemorial", 10, 3), ("RFEHandover", 14, 3), ("RFESharedPlan", 18, 3)];
    private const AltitudeLayer Veil = AltitudeLayer.BuildingOnTop;
    private readonly List<Monument> monuments = new();
    private LightMap light;
    private Visitor visitor;
    private int stone;
    /// <summary>How brightly each work answers a guest, from 0 to 1.</summary>
    private readonly float[] peek = new float[5];

    /// <summary>The mod bakes these works into the mesh of the map, with their shadows and the dust.</summary>
    private sealed class Monument : Building
    {
        public override void Print(SectionLayer layer) => Graphic.Print(layer, this, 0);
        protected override void DrawAt(Vector3 at, bool flip = false) { }
    }

    /// <summary>Walks from one work to the next. An artist can meditate in front of the steles.</summary>
    private sealed class Visitor : Walker
    {
        internal Monument Goal;
        internal Func<Monument> Next;
        internal int Rest;
        internal bool Focused => Rest > 0 && Goal.def.size.x > 1;
        internal void Visit(Monument work)
        {
            (Goal, Rest) = (work, 0);
            pather.StartPath(new(work.Position.x, 0, work.OccupiedRect().minZ - 1));
        }
        protected override void Tick()
        {
            if (Goal == null) Visit(Next());
            if (Walk()) { Rest = 0; return; }
            Rotation = Rot4.North;
            if (++Rest > (Focused ? 900 : 260)) Visit(Next());
        }
    }

    internal override void Build()
    {
        Plant.Hour = 9;
        Fill(new(0, 1, 21, 1), Dark);
        Fill(new(9, 0, 3, 6), Dark);
        Fill(new(2, 5, 17, 1), Dark);
        Fill(new(2, 6, 4, 4), Concrete);
        Fill(new(8, 5, 5, 5), Concrete);
        Fill(new(15, 6, 4, 4), Concrete);
        foreach (var (_, x, z) in Works) Fill(new(x - 1, z - 1, 3, 2), Concrete);
        light = new(Map, 21, 12, _ => false);
        Plant.Light = light.At;
        foreach (var (name, x, z) in Works)
        {
            // The light of Pegasus reaches the whole garden after dark.
            var def = DefDatabase<ThingDef>.GetNamed(name);
            def.altitudeLayer = Veil;
            if (name == "ThornsworthMemorial") def.comps = [new CompProperties_Glower { glowRadius = 6, glowColor = new(238, 190, 110, 0) }];
            Raise(name, x, z, null);
        }
        Cut();
        foreach (var (x, z) in new[] { (4, 3), (16, 3), (7, 7), (14, 7) }) Place("PRF_Floorspotlight", x, z);
        foreach (var (x, z, size) in new[] { (1, 10.4f, 3), (20, 10.5f, 3.1f), (7, 10.6f, 2.5f), (14.1f, 10.7f, 2.4f), (.6f, 5.9f, 2), (20.5f, 6.2f, 2) }) Decor("Tree", x, z, size, size, 0, AltitudeLayer.MoteLow);
        foreach (var (x, z) in new[] { (8.4f, 3.6f), (12.6f, 3.6f), (.6f, 3.4f), (20.4f, 3.4f), (4, 11), (17.2f, 11.1f) }) Decor("Bush", x, z, 1.2f, 1);
        foreach (var (name, x, z) in new[] { ("Grass1", 5.5f, .5f), ("Grass2", 15.5f, .4f), ("Grass3", 1.2f, 7.6f), ("Grass1", 19.6f, 8.4f), ("Grass2", 5.4f, 4.5f), ("Grass3", 13.3f, 9.2f), ("Grass1", 15.4f, 4.6f) }) Decor(name, x, z, 1.2f, 1);
        visitor = Walker.Make<Visitor>("ScientistA", new(10, 0, 0), Map);
        int next = 5;
        visitor.Next = () => monuments.Where(m => m.Spawned).OrderBy(m => m.Position.x + m.Position.z * 100).ElementAt(next++ * 3 % 8);
        Sun();
    }
    private void Raise(string name, int x, int z, ThingDef material)
    {
        var def = DefDatabase<ThingDef>.GetNamed(name);
        def.thingClass = typeof(Monument);
        monuments.Add((Monument)GenSpawn.Spawn(ThingMaker.MakeThing(def, material), new(x, 0, z), Map));
    }
    /// <summary>Puts up the three steles in the chosen stone.</summary>
    private void Cut()
    {
        string goal = visitor?.Goal?.def.defName;
        foreach (var old in monuments.Where(m => m.Stuff != null).ToList()) { monuments.Remove(old); old.Destroy(); }
        foreach (var (def, x, z) in Steles) Raise(def, x, z, Stones[stone]);
        if (visitor != null) visitor.Goal = monuments.Find(m => m.def.defName == goal);
    }

    private static readonly int Direction = Shader.PropertyToID("SunDir");
    private Vector2 cast;
    /// <summary>Shadows follow the sun by day and the moon by night, with the same rule as in the game.</summary>
    private void Sun()
    {
        float day = Plant.DayPercent, glow = Plant.Sun;
        bool sun = glow > .6f;
        float way = sun ? day : day > .5f ? (day - .5f) : .5f + day;
        float x = Mathf.Lerp(-15, 15, way);
        cast = new(x, (sun ? -1.5f : -.9f) - 2.5f * (x * x / 100));
        Shader.SetGlobalVector(Direction, new(cast.x, 0, cast.y, Mathf.Clamp01(Math.Abs(glow - .6f) / .15f)));
    }
    internal override void Draw()
    {
        base.Draw();
        Sun();
        if (visitor.Focused)
        {
            float pulse = .5f + .5f * MathF.Sin(Now * .05f);
            var at = visitor.DrawPos;
            Frame.Sprite("Site/Effects/Glow", at.x, at.z - .1f, AltitudeLayer.Filth.AltitudeFor(2), 2.2f + pulse * .4f, 1.9f + pulse * .3f, 0, new(.65f, .8f, 1), .5f);
        }
        for (int i = 0; i < Works.Length; i++) Hide(i);
        light.Draw();
    }
    /// <summary>
    /// Four works are a surprise of the game, and the site has no picture of them. They stand under sheets that follow
    /// their outline. Pegasus was already in the original mod, so its sheet lies on the ground.
    /// </summary>
    private void Hide(int i)
    {
        var (name, cellX, cellZ) = Works[i];
        bool near = visitor.Rest > 20 && visitor.Goal.def.defName == name;
        peek[i] = Mathf.MoveTowards(peek[i], near ? 1 : 0, .02f);
        float x = cellX + .5f, z = cellZ + .67f, open = peek[i] * peek[i] * (3 - 2 * peek[i]);
        float flame = .5f + .3f * MathF.Sin(Now * .043f + i) + .2f * MathF.Sin(Now * .117f + i * 2);
        if (name == "ThornsworthMemorial")
        {
            float back = AltitudeLayer.Building.AltitudeFor(), dark = 1 - Plant.Sun;
            // The light of a legendary work: a wide halo, a bright core and rays that turn slowly.
            Frame.Sprite("Site/Effects/Glow", x, z + .1f, back + .01f, 4.6f + .2f * flame, 4.2f + .2f * flame, 0, new(1, .8f, .36f), .62f + .2f * flame);
            Frame.Sprite("Site/Effects/Rays", x, z + .15f, back + .02f, 3.7f, 3.7f, Now * .05f, new(1, .9f, .6f), .5f + .25f * open);
            Frame.Sprite("Site/Effects/Rays", x, z + .15f, back + .03f, 3.1f, 3.1f, 20 - Now * .035f, new(1, .95f, .75f), .4f);
            Frame.Sprite("Site/Effects/Glow", x, z + .2f, back + .04f, 2.2f, 2.3f, 0, new(1, .96f, .8f), .55f + .25f * flame);
            Frame.Sprite("Site/Scenery/SheetFallen", x, z - .02f, back + .05f, 2.05f, 2.05f, 0, Color.white, 1);
            // After dark it lights everything around it.
            Frame.Sprite("Site/Effects/Glow", x, z, AltitudeLayer.MetaOverlays.AltitudeFor() + .1f, 4.6f, 4.2f, 0, new(1, .78f, .4f), dark * (.34f + .1f * flame));
            return;
        }
        string sheet = "Site/Scenery/Sheet" + name["RFE".Length..];
        // A light wind moves the cloth, and a guest who comes close sees gold light under it.
        // The mod draws the top of a work a second time just below the items, so the sheet lies there too, under the dust.
        float y = AltitudeLayer.Item.AltitudeFor(-1) + .004f, wind = .008f * MathF.Sin(Now * .03f + i * 1.7f), w = 1.875f * (1 + wind), h = 1.875f * (1 - wind * .5f);
        Frame.Sprite("Site/Effects/Glow", x, z - .4f, AltitudeLayer.Building.AltitudeFor() + .01f, 2.6f, 1.7f, 0, new(1, .82f, .36f), open * (.6f + .3f * flame));
        // A solid copy below keeps the shadows and the work itself under the sheet.
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new(x, y, z), Quaternion.identity, new(w, 1, h)), MaterialPool.MatFrom(sheet, ShaderDatabase.Cutout), 0);
        Frame.Sprite(sheet, x, z, y + .002f, w, h, 0, Color.white, 1);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "hour": Plant.Hour = value; light.Changed = true; break;
            case "stone": stone = (int)value; Cut(); break;
        }
    }
    internal override void Pointer(string kind, float x, float z)
    {
        if (kind != "down") return;
        var at = new IntVec3((int)MathF.Floor(x), 0, (int)MathF.Floor(z));
        // Tall works reach above the cells that they stand on.
        if (monuments.Where(m => { var r = m.OccupiedRect(); return at.x >= r.minX && at.x <= r.maxX && at.z >= r.minZ && at.z <= r.maxZ + 1; }).OrderBy(m => m.Position.z).FirstOrDefault() is { } work) visitor.Visit(work);
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("at", visitor.Rest > 0 ? monuments.OrderBy(m => m.Position.z * 100 + m.Position.x).ToList().IndexOf(visitor.Goal) + 1 : 0);
        yield return ("focus", visitor.Focused ? visitor.Goal.def.size.x == 3 ? .18f : .15f : 0);
        yield return ("shadow", MathF.Sqrt(cast.x * cast.x + cast.y * cast.y) * .7f * .8f);
    }
}
