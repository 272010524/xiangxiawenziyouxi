using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class TianjiShopConfigFile
{
    [Display(Name = "结构版本")]
    public int SchemaVersion { get; set; } = 1;
    [Display(Name = "状态")]
    public string Status { get; set; } = "draft";
    [Display(Name = "货币显示")]
    public string CurrencyLabel { get; set; } = "🪐";
    [Display(Name = "商品列表")]
    public List<TianjiShopEntryDef> Entries { get; set; } = [];
}

public sealed class TianjiShopEntryDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public string Kind { get; set; } = "item";
    public string? ItemKey { get; set; }
    public int Count { get; set; } = 1;
    public string? TimesType { get; set; }
    public int TimesAmount { get; set; } = 1;
    public string? LimitPeriod { get; set; }
    public int? LimitCount { get; set; }
}
