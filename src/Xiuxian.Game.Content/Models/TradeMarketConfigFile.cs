using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class TradeMarketConfigFile
{
    [Browsable(false)]
    public int Version { get; set; } = 1;
    [Display(Name = "每人最大挂单数")]
    public int MaxOpenOrdersPerPlayer { get; set; } = 10;
    [Display(Name = "挂单有效期(小时)")]
    public int OrderTtlHours { get; set; } = 168;
    [Display(Name = "手续费百分比")]
    public int FeePercent { get; set; } = 2;
    [Display(Name = "最低手续费灵石")]
    public long MinFeeStones { get; set; } = 50;
    [Display(Name = "每页条数")]
    public int MaxListingsPerPage { get; set; } = 12;
    [Display(Name = "允许货币(逗号分隔)")]
    public List<string> AllowedCurrencies { get; set; } = ["灵石"];
    [Display(Name = "允许物品分类(逗号分隔)")]
    public List<string> AllowedItemCategories { get; set; } = [];
}
