namespace Xiuxian.Game.Content.Models;

public sealed class OreShopConfigFile
{
    public List<OreShopItemDef> Items { get; set; } = [];
}

public sealed class OreShopItemDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string ItemKey { get; set; } = "";
    public long Price { get; set; }
}
