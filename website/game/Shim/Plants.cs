// Crops. Growth follows the rules of the game: light, rest at night and a harvest that depends on ripeness.
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorld
{
    public class PlantProperties
    {
        public float growDays, harvestYield, harvestMinGrowth = .65f, growMinGlow = .51f, growOptimalGlow = 1;
        public ThingDef harvestedThingDef;
        public bool vacuumResistant;
        internal float Size = 1.2f;
    }
    public enum PlantDestructionMode { Smash, Flame, Chop, Cut }
    public class Plant : ThingWithComps
    {
        private float growth = .0001f;
        public float Growth { get => growth; set { growth = Math.Clamp(value, 0, 1); Fed?.Invoke(this); } }
        /// <summary>Tells the scene which plants a device feeds.</summary>
        internal static Action<Plant> Fed;
        internal void Start(float value) => growth = value;
        public bool HarvestableNow => growth > def.plant.harvestMinGrowth;
        public bool Resting => DayPercent < .25f || DayPercent > .8f;
        /// <summary>Fertile soil and mild weather. Only light changes in the scenes.</summary>
        public float GrowthRate => Mathf.Clamp01((Glow - def.plant.growMinGlow) / (def.plant.growOptimalGlow - def.plant.growMinGlow));
        internal static bool Lamps;
        /// <summary>A scene can hold the clock at one hour.</summary>
        internal static float? Hour;
        internal static float DayPercent => Hour / 24 ?? Find.TickManager.TicksGame % GenDate.TicksPerDay / (float)GenDate.TicksPerDay;
        internal static float Sun => Mathf.Clamp01(MathF.Sin((DayPercent - .21f) / .62f * MathF.PI) * 2.4f);
        /// <summary>The brightness of a cell in a scene with a map of light.</summary>
        internal static Func<IntVec3, float> Light;
        private float Glow => Lamps ? 1 : Light?.Invoke(Position) ?? Sun;
        internal void Grow(float ticks, bool lit = false) { if (!Resting) growth = Math.Min(1, growth + ticks * (lit ? 1 : GrowthRate) / (GenDate.TicksPerDay * def.plant.growDays)); }
        public int YieldNow()
        {
            if (!HarvestableNow) return 0;
            return GenMath.RoundRandom(def.plant.harvestYield * Mathf.Lerp(.5f, 1, (growth - def.plant.harvestMinGrowth) / (1 - def.plant.harvestMinGrowth)));
        }
        public void PlantCollected(Pawn by, PlantDestructionMode mode) => Destroy();
        protected override void DrawAt(Vector3 at, bool flip = false)
        {
            // A little disorder, the same for a cell every time.
            int seed = (Position.x * 73 + Position.z * 179) % 97;
            float size = Mathf.Lerp(.35f, def.plant.Size, growth), shift = (seed % 13 - 6) * .014f;
            Web.Frame.Sprite(growth < .28f ? "Site/Plants/Sprout" : def.graphicData.texPath, at.x + shift, at.z + size * .18f + (seed % 7 - 3) * .015f, AltitudeLayer.Item.AltitudeFor() - .02f - Position.z * .002f,
                seed % 2 == 0 ? size : -size, size, 0, growth < 1 ? Color.Lerp(new(.82f, .95f, .72f), Color.white, growth) : Color.white, 1);
        }
    }
    public interface IPlantToGrowSettable { ThingDef GetPlantDefToGrow(); bool CanAcceptSowNow(); }
    public class Designator_ZoneAdd_Growing { public void DesignateMultiCell(IEnumerable<IntVec3> cells) { } public (bool Accepted, string Reason) CanDesignateCell(IntVec3 c) => (true, null); }
    public static class PlantUtility
    {
        public static Thing AdjacentSowBlocker(ThingDef plant, IntVec3 c, Map map) => null;
        public static bool GrowthSeasonNow(IntVec3 c, Map map, ThingDef plant) => true;
        public static bool CanEverPlantAt(this ThingDef plant, IntVec3 c, Map map, bool checkMapTemperature = true) => c.GetEdifice(map) == null;
        public static float GetVacuum(this IntVec3 c, Map map) => 0;
        public static Plant GetPlant(this IntVec3 c, Map map) { foreach (var t in c.GetThingList(map)) if (t is Plant p) return p; return null; }
    }
}

namespace Verse
{
    public class Zone_Growing : Zone, IPlantToGrowSettable
    {
        public bool allowSow = true, allowCut = true;
        internal ThingDef Crop;
        public ThingDef GetPlantDefToGrow() => Crop;
        public bool CanAcceptSowNow() => true;
    }
}

namespace Web
{
    /// <summary>The three crops of the scenes, with the numbers of the game.</summary>
    internal static class Crops
    {
        internal static readonly ThingDef[] All = [Make("Rice", 3, 6, 1.05f), Make("Potato", 5.8f, 11, 1.1f), Make("Corn", 11.3f, 22, 1.4f)];
        private static ThingDef Make(string name, float days, float yield, float size) => new()
        {
            defName = "Plant_" + name, label = name, category = ThingCategory.Plant, thingClass = typeof(Plant), altitudeLayer = AltitudeLayer.Item, tickerType = TickerType.Long,
            graphicData = new() { texPath = "Site/Plants/" + name },
            plant = new() { growDays = days, harvestYield = yield, Size = size, harvestedThingDef = Goods.Get(name) },
        };
        internal static Plant Sow(ThingDef crop, IntVec3 c, Map map, float growth)
        {
            var plant = (Plant)ThingMaker.MakeThing(crop);
            plant.Start(growth);
            GenSpawn.Spawn(plant, c, map);
            return plant;
        }
    }
}
