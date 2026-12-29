using System;

namespace Web;

internal static class Scenes
{
    internal static Scene Open(string name) => name switch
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
}
