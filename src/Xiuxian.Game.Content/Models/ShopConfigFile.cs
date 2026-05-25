using System.Text.Json.Serialization;

namespace Xiuxian.Game.Content.Models;

public sealed class ShopConfigFile
{
    public int Version { get; set; } = 1;

    [JsonPropertyName("exchange")]
    public ShopExchangeRates Exchange { get; set; } = new();
    public List<ShopPageDef> Pages { get; set; } = [];
}

public sealed class ShopExchangeRates
{
    public long SpiritStonesPerCrystal { get; set; } = 10000;
    public long SpiritCrystalsPerBoundTianJing { get; set; } = 10;
    public long SpiritStonesPerTianJing { get; set; } = 50000;
}

public sealed class ShopPageDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public List<ShopOfferDef> Offers { get; set; } = [];
}

public sealed class ShopOfferDef
{
    public string ItemKey { get; set; } = "";
    public long CostSpiritStones { get; set; }
    public long CostSpiritCrystals { get; set; }
    public long CostBoundTianJing { get; set; }
    public int MinLevel { get; set; }
    public int MaxBuyPerDay { get; set; }
}
