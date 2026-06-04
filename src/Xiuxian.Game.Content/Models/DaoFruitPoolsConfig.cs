using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class DaoFruitPoolsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string FruitItemKey { get; set; } = "dao_guo";
    public bool UnlimitedOpens { get; set; } = true;
    public long KunlunExchangeCombatPowerCost { get; set; } = 20_000;
    [Display(Name = "掉落池")]
    public List<DaoFruitPoolDropDef> Drops { get; set; } = [];
}

public sealed class DaoFruitPoolDropDef
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public int WeightPercent { get; set; }
    public string? GrantType { get; set; }
    public string? ItemKey { get; set; }
    public int ItemCount { get; set; } = 1;
    public int SoulBonus { get; set; }
    public string? TierLabel { get; set; }
}
