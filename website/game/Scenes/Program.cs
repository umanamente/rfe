using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

public static partial class Player
{
    private static Scene scene;
    public static void Main() => Defs.Load();

    [JSExport] internal static void Start(string name)
    {
        Find.TickManager = new TickManager();
        Current.Game = new Game();
        Effects.Clear();
        Plant.Hour = null;
        Plant.Lamps = false;
        Plant.Fed = null;
        Plant.Light = null;
        ProjectRimFactory.Drones.Pawn_Drone.Taken.Clear();
        scene = name switch
        {
            "slaughterhouse" => new SlaughterScene(),
            "conveyors" => new BeltScene(),
            "harvest" => new HarvestScene(),
            "pullers" => new PullerScene(),
            "ports" => new PortScene(),
            "drills" => new DrillScene(),
            "furnaces" => new FurnaceScene(),
            "kitchen" => new KitchenScene(),
            "brewery" => new BreweryScene(),
            "assemblers" => new AssemblerScene(),
            "batteries" => new BatteryScene(),
            "workbenches" => new WorkbenchScene(),
            "sprinklers" => new SprinklerScene(),
            "cultivators" => new CultivatorScene(),
            "fish" => new FishScene(),
            "hopper" => new HopperScene(),
            "crates" => new CrateScene(),
            "art" => new ArtScene(),
            "fuel" => new FuelScene(),
            "research" => new ResearchScene(),
            "lighting" => new LightScene(),
            "floors" => new FloorScene(),
            "signs" => new SignScene(),
            "steles" => new SteleScene(),
            "breakers" => new BreakerScene(),
            "wagons" => new WagonScene(),
            "drones" => new DroneScene(),
            "recycler" => new RecyclerScene(),
            "refinery" => new RefineryScene(),
            "parts" => new PartsScene(),
            "factory" => new FactoryScene(),
            _ => throw new ArgumentException(name),
        };
        scene.Build();
        scene.Map.Floor.Build();
        Find.TickManager.Ticked = scene.Tick;
    }
    /// <summary>Runs the simulation for the given time and draws one frame.</summary>
    [JSExport] internal static void Frame(double seconds)
    {
        var ticks = Find.TickManager;
        ticks.Update((float)seconds, scene.Map);
        scene.Map.Draw();
        scene.Draw();
        Effects.Draw((float)seconds * ticks.TickRateMultiplier);
        Web.Frame.End();
    }
    /// <summary>Advances without drawing, for a scene that opens in the middle of its work.</summary>
    [JSExport] internal static void Skip(int ticks) => Find.TickManager.Step(ticks, scene.Map);
    [JSExport] internal static void Speed(double value) => Find.TickManager.TickRateMultiplier = (float)value;
    [JSExport] internal static void Set(string name, double value) => scene.Set(name, (float)value);
    [JSExport] internal static void Pointer(string kind, double x, double z) => scene.Pointer(kind, (float)x, (float)z);
    private static Thing Model(string def) => scene.Map.listerThings.AllThings.Where(t => t.def.defName == def)
        .OrderByDescending(t => t is ProjectRimFactory.SAL3.Things.Assemblers.Building_ProgrammableAssembler { DisplayOrder: not null }).First();
    /// <summary>Middle and side of the square that holds a device.</summary>
    [JSExport] internal static string Place(string def)
    {
        var thing = Model(def);
        var size = thing.Graphic.drawSize;
        return FormattableString.Invariant($"{thing.DrawPos.x} {thing.DrawPos.z} {Math.Max(size.x, size.y) * 1.04f}");
    }
    [JSExport] internal static void Portrait(string def)
    {
        var thing = Model(def);
        thing.DynamicDrawPhaseAt(DrawPhase.Draw, thing.DrawPos);
        Web.Frame.End();
    }
    /// <summary>Where a camera that follows the scene should look.</summary>
    [JSExport] internal static string Focus() => FormattableString.Invariant($"{scene.Focus.x} {scene.Focus.z}");
    /// <summary>Values for the panel, as name=value lines.</summary>
    [JSExport] internal static string State() => string.Join('\n', scene.State().Select(s => s.Name + "=" + s.Value.ToString(CultureInfo.InvariantCulture)));
}

/// <summary>Places the machines of the mod into an environment. Contains no rules of the machines.</summary>
internal abstract class Scene
{
    internal readonly Map Map;
    protected static int Now => Find.TickManager.TicksGame;
    private readonly List<(string Path, float X, float Z, float Y, float W, float H, float Turn)> decor = new();

    protected Scene(int width, int height)
    {
        Find.CurrentMap = Map = new Map(width, height);
        Map.Add(new MapTickManager(Map));
        Map.Add(new PRFMapComponent(Map));
        var section = new Section(Map);
        Map.mapDrawer.Layers.Add(new SectionLayer_Transit(section));
        Map.mapDrawer.Layers.Add(new SectionLayer_UGConveyor(section));
        Map.mapDrawer.Layers.Add(new ProjectRimFactory.Industry.Drills.SectionLayer_Drills(section));
        Fill(new(0, 0, width, height), Soil);
    }
    internal abstract void Build();
    internal virtual void Tick() { }
    internal virtual void Draw()
    {
        foreach (var d in decor) Frame.Sprite(d.Path, d.X, d.Z, d.Y, d.W, d.H, d.Turn, Color.white, 1);
    }
    internal virtual Vector3 Focus => default;
    internal virtual void Set(string name, float value) { }
    internal virtual void Pointer(string kind, float x, float z) { }
    internal abstract IEnumerable<(string Name, float Value)> State();

    private static readonly Shader Floor = DefDatabase<ShaderTypeDef>.GetNamed("RFE_FactoryFloor").Shader;
    protected static readonly TerrainDef Soil = new() { defName = "Soil", natural = true, categoryType = TerrainDef.TerrainCategoryType.Soil },
        // Plain concrete belongs to the game itself.
        Concrete = new() { defName = "Concrete", customShader = Floor, color = new(129 / 255f, 137 / 255f, 139 / 255f), designatorDropdown = "Concrete", customShaderParameters = new() { _Wear = .6f } };
    protected static TerrainDef Dark => Paint("PRF_ConcreteDarkGrey");
    protected static TerrainDef Yellow => Paint("PRF_ConcreteYellow");
    protected static TerrainDef White => Paint("PRF_ConcreteWhite");
    protected static TerrainDef Black => Paint("PRF_ConcreteBlack");
    protected static TerrainDef Stripes => Paint("PRF_StripedTileRight");
    protected static TerrainDef StripesLeft => Paint("PRF_StripedTileLeft");
    private static TerrainDef Paint(string name) => DefDatabase<TerrainDef>.GetNamed(name);

    protected void Zone(Zone zone, CellRect rect)
    {
        zone.Map = Map;
        zone.cells = rect.Cells.ToList();
        Map.Zones.Add(zone);
    }
    protected void Fill(CellRect rect, TerrainDef floor) { foreach (var c in rect.Cells) Map.terrainGrid.Set(c, floor); }
    /// <summary>Tilled soil under crops.</summary>
    protected void Field(CellRect rect)
    {
        Fill(rect, Soil);
        for (int x = rect.minX; x <= rect.maxX; x += 2) for (int z = rect.minZ; z <= rect.maxZ; z += 2)
        {
            float w = Math.Min(2, rect.maxX + 1 - x), h = Math.Min(2, rect.maxZ + 1 - z);
            decor.Add(("Site/Scenery/Tilth", x + w / 2, z + h / 2, AltitudeLayer.Terrain.AltitudeFor() + .1f, w, h, 0));
        }
    }
    protected Thing Place(string def, int x, int z, int rot = 0)
    {
        var thing = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(def));
        return GenSpawn.Spawn(thing, new(x, 0, z), Map, new Rot4(rot));
    }
    /// <summary>A belt from one cell to another in a straight line. Returns the part before the last one, where a scene takes goods away.</summary>
    protected Building_BeltConveyor Belt(int x, int z, int toX, int toZ, string def = "PRF_Conveyor_Simple_II")
    {
        int stepX = Math.Sign(toX - x), stepZ = Math.Sign(toZ - z), rot = stepX > 0 ? 1 : stepX < 0 ? 3 : stepZ > 0 ? 0 : 2;
        Building_BeltConveyor previous = null;
        for (; ; x += stepX, z += stepZ)
        {
            var belt = (Building_BeltConveyor)Place(def, x, z, rot);
            if (x == toX && z == toZ) return previous ?? belt;
            previous = belt;
        }
    }
    protected bool Send(int x, int z, string good, int count)
    {
        var start = new IntVec3(x, 0, z).GetFirst<Building_BeltConveyor>(Map);
        var item = Goods.Make(good, count);
        item.Position = start.Position;
        return start.CanAcceptNow(item) && start.AcceptsThing(item);
    }
    protected static RecipeDef Recipe(string name, float work, string gives, int count, params (string Name, int Count)[] needs) => new()
    {
        defName = name, label = name, workAmount = work, Needs = needs.Select(n => (Goods.Get(n.Name), n.Count)).ToArray(), Gives = (Goods.Get(gives), count),
    };
    protected ProjectRimFactory.SAL3.Things.Assemblers.Building_ProgrammableAssembler Machine(string def, int x, int z, IntVec3 to, params RecipeDef[] recipes)
    {
        var machine = (ProjectRimFactory.SAL3.Things.Assemblers.Building_ProgrammableAssembler)Place(def, x, z);
        Output(machine, to);
        foreach (var recipe in recipes) machine.BillStack.Bills.Add(new() { recipe = recipe });
        return machine;
    }
    protected static void Output(ThingWithComps machine, IntVec3 to)
    {
        var output = machine.GetComp<CompOutputAdjustable>();
        int index = output.OutputCells.ToList().IndexOf(to);
        if (index < 0) throw new ArgumentException($"{machine.def.defName} cannot deliver to {to}: {string.Join(' ', output.OutputCells)}");
        output.SetOutput(index);
    }
    protected void Glow(Building machine, Color color, float strength, float extra = 2.5f)
    {
        var at = machine.DrawPos;
        var size = machine.RotatedSize;
        Frame.Sprite("Site/Effects/Glow", at.x, at.z, AltitudeLayer.Filth.AltitudeFor(2), size.x + extra, size.z + extra, 0, color, strength);
    }
    protected void Decor(string name, float x, float z, float w = 1, float h = 1, float turn = 0, AltitudeLayer layer = AltitudeLayer.Building) =>
        decor.Add(("Site/Scenery/" + name, x, z, layer.AltitudeFor() + (1 - z / 100) * .2f, w, h, turn));

    private static readonly ThingDef WallDef = new()
    {
        defName = "Wall", label = "wall", thingClass = typeof(Wall), altitudeLayer = AltitudeLayer.Building, passability = Traversability.Impassable,
        graphicData = new() { linkFlags = LinkFlags.Wall }, building = new(), blockLight = true,
    };
    internal sealed class Wall : Building
    {
        // Sixteen joints in a 4 by 4 sheet, in the order of the game's linked graphics.
        private static readonly Mesh[] Joints = Enumerable.Range(0, 16).Select(i =>
        {
            float u = i % 4 / 4f, v = i / 4 / 4f, e = .002f;
            return new Mesh { vertices = MeshPool.plane10.vertices, triangles = MeshPool.plane10.triangles, uv = [new(u + e, v + e), new(u + e, v + .25f - e), new(u + .25f - e, v + .25f - e), new(u + .25f - e, v + e)] };
        }).ToArray();
        private static readonly Material Look = MaterialPool.MatFrom("Site/Scenery/Wall", ShaderDatabase.Cutout);
        protected override void DrawAt(Vector3 at, bool flip = false)
        {
            int joint = 0;
            for (int i = 0; i < 4; i++)
            {
                var c = Position + new Rot4(i).FacingCell;
                if (!c.InBounds(Map) || c.GetFirst<Wall>(Map) != null) joint |= 1 << i;
            }
            Graphics.DrawMesh(Joints[joint], Matrix4x4.TRS(at, default, Vector3.one), Look, 0);
        }
    }
    protected void Walls(CellRect rect) { foreach (var c in rect.Cells) if (c.GetFirst<Wall>(Map) == null) GenSpawn.Spawn(new Wall { def = WallDef }, c, Map); }
}
