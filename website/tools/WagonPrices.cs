// At import this is compiled in the same file as the pinned WagonEconomy.cs.
// The browser only needs the resulting rows, with one column per resource.
internal record Fleet(int[][] Prices, int[] Limits);
internal record PriceTable(Fleet Platform, Fleet Network, int[][] Upgrades);

[System.Text.Json.Serialization.JsonSourceGenerationOptions(
    PropertyNamingPolicy = System.Text.Json.Serialization.JsonKnownNamingPolicy.CamelCase)]
[System.Text.Json.Serialization.JsonSerializable(typeof(PriceTable))]
internal partial class TableJson : System.Text.Json.Serialization.JsonSerializerContext { }

internal static class WagonPrices
{
    private static readonly Module[] Modules = [Module.Hold, Module.Engine, Module.DroneBay];

    private static int[] Row(Price p) => [p.Steel, p.Silver, p.Parts, p.Plasteel, p.Advanced, p.Gold];

    private static Fleet ReadFleet(bool network) => new(
        Enumerable.Range(1, 13).Select(n => Row(Price.Purchase(n, network))).ToArray(),
        Array.ConvertAll(Modules, m => Price.Limit(m, network)));

    public static void Main(string[] args)
    {
        var table = new PriceTable(ReadFleet(false), ReadFleet(true), Array.ConvertAll(Modules, m => Row(Price.Upgrade(m))));
        System.IO.File.WriteAllText(args[0], System.Text.Json.JsonSerializer.Serialize(table, TableJson.Default.PriceTable));
    }
}
