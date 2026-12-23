using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>Goods and animals drawn for the site. A definition of the mod that names a product gets the same object.</summary>
internal static class Goods
{
    internal static ThingDef Get(string name)
    {
        if (DefDatabase<ThingDef>.Named(name) is { } known) return known;
        var def = new ThingDef
        {
            defName = name, label = name == "ComponentIndustrial" ? "component" : name, category = ThingCategory.Item, thingClass = typeof(Thing), altitudeLayer = AltitudeLayer.Item,
            stackLimit = name is "Stone" or "Slag" or "Apparel" or "Carcass" || name.StartsWith("Chunk") || name.StartsWith("Sculpture") ? 1 : 75, IsNutritionGivingIngestible = name is "Hay" or "Corn" or "Milk" or "Rice" or "Meat" or "Berries" or "Beer" or "Pemmican" || name.StartsWith("Meal"),
            graphicData = new() { texPath = name == "PRF_FishFood" ? "Resources/PRF_FishFood" : "Site/Items/" + Picture(name), color = Tint(name) },
        };
        if (name.StartsWith("Sculpture"))
        {
            // The printer of the mod makes tall works larger.
            (def.MadeFromStuff, def.graphicData.graphicClass) = (true, typeof(Graphic_Random));
            if (name != "SculptureSmall") (def.size, def.graphicData.drawSize) = name == "SculptureLarge" ? (IntVec2.One, new Vector2(2, 2)) : (new(2, 2), new(3, 3));
        }
        if (name == "Wood") (def.IsStuff, def.stuffProps) = (true, new() { color = new(.78f, .6f, .42f) });
        if (name.StartsWith("Blocks")) (def.IsStuff, def.stuffProps) = (true, new() { color = def.graphicData.color });
        DefDatabase<ThingDef>.Add(def);
        return def;
    }
    // Names of the game that share one picture of the site.
    private static string Picture(string name) => name switch { "ChunkSlagSteel" => "Slag", "WoodLog" => "Wood", "ComponentIndustrial" => "Component", "InsectJelly" => "Jelly", "MealNutrientPaste" => "Paste", "PRF_ElectronicChip_I" => "Chip", _ => name.StartsWith("Chunk") ? "Stone" : name.StartsWith("Blocks") ? "Blocks" : name };
    private static Color Tint(string name) => name switch
    {
        "BlocksGranite" => new(.74f, .64f, .67f), "BlocksSandstone" => new(.86f, .68f, .55f), "BlocksMarble" => new(.93f, .95f, .93f), "BlocksSlate" => new(.52f, .54f, .6f), "ChunkMarble" => new(1, 1, 1),
        "ChunkGranite" => new(.86f, .78f, .8f), "ChunkSandstone" => new(1, .84f, .72f), "ChunkLimestone" => new(1, .97f, .86f), "ChunkSlate" => new(.62f, .63f, .67f), _ => Color.white,
    };
    internal static Thing Make(string name, int count = 1)
    {
        var thing = ThingMaker.MakeThing(Get(name));
        thing.stackCount = count;
        return thing;
    }

    private static readonly ThingDef Blood = new() { defName = "Filth_Blood", category = ThingCategory.Filth, altitudeLayer = AltitudeLayer.Filth, graphicData = new() { texPath = "Site/Effects/Blood", color = new(.51f, .13f, .11f) } };
    internal static ThingDef Animal(string name) => name switch
    {
        "Sheep" => Animal(name, .75f, 1.35f, 1.9f),
        "Pig" => Animal(name, .9f, 1.45f, 1.8f),
        "Cow" => Animal(name, 1.7f, 2.15f, 1.5f),
        "Boomer" => Animal(name, 1.3f, 1.95f, 1.7f, new DeathActionWorker_BigExplosion()),
        _ => Animal(name, 1.3f, 1.95f, 1.7f, new DeathActionWorker_ToxCloud()),
    };
    private static ThingDef Animal(string name, float body, float size, float speed, DeathActionWorker death = null) => new()
    {
        // The milking hose of the mod knows this animal by its name in the game.
        defName = name == "Boomer" ? "Boomalope" : name, label = name, category = ThingCategory.Pawn, thingClass = typeof(Pawn), altitudeLayer = AltitudeLayer.Pawn,
        graphicData = new() { texPath = "Site/Animals/" + name },
        race = new() { BloodDef = Blood, bodySize = body, drawSize = new(size, size), speed = speed, DeathActionWorker = death ?? new DeathActionWorker_Simple() },
    };
}
