using System.Text.Json;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Trade;

public sealed class TradeAssetBundle
{
    public long SpiritStones { get; set; }
    public long SpiritCrystals { get; set; }
    public long BoundTianJing { get; set; }
    public long TianJing { get; set; }
    public Dictionary<string, int> Items { get; set; } = new();

    public long TotalValue() =>
        SpiritStones + SpiritCrystals * 10000 + BoundTianJing * 1000000 + TianJing * 10000000 + Items.Values.Sum();

    public string Describe()
    {
        var parts = new List<string>();
        if (SpiritStones > 0) parts.Add($"灵石{SpiritStones}");
        if (SpiritCrystals > 0) parts.Add($"灵晶{SpiritCrystals}");
        if (BoundTianJing > 0) parts.Add($"天晶{BoundTianJing}");
        if (TianJing > 0) parts.Add($"仙玉{TianJing}");
        foreach (var (k, c) in Items) parts.Add($"{k}×{c}");
        return parts.Count == 0 ? "空" : string.Join("+", parts);
    }

    public static bool TryParseSpec(string spec, out TradeAssetBundle bundle, out string? error)
    {
        bundle = new TradeAssetBundle();
        error = null;
        if (string.IsNullOrWhiteSpace(spec)) { error = "内容为空"; return false; }
        foreach (var part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var seg = part.Split('#', StringSplitOptions.TrimEntries);
            if (seg.Length < 2 || !long.TryParse(seg[^1], out var n) || n < 0)
            {
                error = "格式：灵石#5000 或 物品#key#数量";
                return false;
            }
            switch (seg[0])
            {
                case "灵石": bundle.SpiritStones = n; break;
                case "灵晶": bundle.SpiritCrystals = n; break;
                case "天晶": bundle.BoundTianJing = n; break;
                case "仙玉": bundle.TianJing = n; break;
                case "物品" when seg.Length >= 3:
                    bundle.Items[seg[1]] = (int)n;
                    break;
                default:
                    error = $"未知：{seg[0]}";
                    return false;
            }
        }
        if (bundle.TotalValue() == 0) { error = "不能为空"; return false; }
        return true;
    }

    public static bool HasAssets(PlayerEntity p, TradeAssetBundle b)
    {
        if (p.SpiritStones < b.SpiritStones || p.SpiritCrystals < b.SpiritCrystals ||
            p.BoundTianJing < b.BoundTianJing || p.TianJing < b.TianJing)
            return false;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var (k, c) in b.Items)
            if (InventoryHelper.Get(inv, k) < c) return false;
        return true;
    }

    public static void Take(PlayerEntity p, TradeAssetBundle b)
    {
        p.SpiritStones -= b.SpiritStones;
        p.SpiritCrystals -= b.SpiritCrystals;
        p.BoundTianJing -= b.BoundTianJing;
        p.TianJing -= b.TianJing;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var (k, c) in b.Items)
            InventoryHelper.Add(inv, k, -c);
        InventoryHelper.Save(p, inv);
    }

    public static void Give(PlayerEntity p, TradeAssetBundle b)
    {
        p.SpiritStones += b.SpiritStones;
        p.SpiritCrystals += b.SpiritCrystals;
        p.BoundTianJing += b.BoundTianJing;
        p.TianJing += b.TianJing;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var (k, c) in b.Items)
            InventoryHelper.Add(inv, k, c);
        InventoryHelper.Save(p, inv);
    }

    public static TradeAssetBundle FromJson(string json) =>
        JsonSerializer.Deserialize<TradeAssetBundle>(json, JsonOpts) ?? new();

    public string ToJson() => JsonSerializer.Serialize(this, JsonOpts);

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
}
