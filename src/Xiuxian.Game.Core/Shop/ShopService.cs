using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Shop;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Shop;

public sealed class ShopService(XiuxianDbContext db, GameConfigStore config) : IShopService
{
    public Task<string> ListPagesAsync(CancellationToken cancellationToken = default)
    {
        var lines = config.Shop.Pages.Select(p => $"·{p.Name}（{p.Key}）");
        return Task.FromResult($"""
            =====🛒商城目录=====
            {string.Join("\n", lines)}
            【万仙商城】查看万仙页
            【商城#页key】如【商城#daily】
            【购买#物品key#数量】在万仙/日常页
            【兑换灵晶#数量】【兑换灵石#灵晶数】
            """);
    }

    public Task<string> ShowWanxianAsync(CancellationToken cancellationToken = default) =>
        ShowPageAsync("wanxian", cancellationToken);

    public Task<string> ShowPageAsync(string pageKey, CancellationToken cancellationToken = default)
    {
        var page = FindPage(pageKey);
        if (page is null) return Task.FromResult("页面不存在，发【商城列表】查看。");
        var sb = new StringBuilder();
        sb.AppendLine($"====={page.Name}=====");
        foreach (var o in page.Offers)
        {
            var costs = new List<string>();
            if (o.CostSpiritStones > 0) costs.Add($"{o.CostSpiritStones:N0}灵石");
            if (o.CostSpiritCrystals > 0) costs.Add($"{o.CostSpiritCrystals:N0}灵晶");
            if (o.CostBoundTianJing > 0) costs.Add($"{o.CostBoundTianJing:N0}绑定天晶");
            var limit = o.MaxBuyPerDay > 0 ? $" 日限{o.MaxBuyPerDay}" : "";
            sb.AppendLine($"{config.GetItemName(o.ItemKey)} | {o.ItemKey} | {string.Join("+", costs)}{limit}");
        }
        sb.AppendLine("【购买#key#数量】例【购买#lingcao#10】");
        return Task.FromResult(sb.ToString());
    }

    public async Task<(bool Ok, string Reply)> BuyAsync(
        string wxId, string pageKey, string itemKey, int count, CancellationToken cancellationToken = default)
    {
        if (count <= 0) return (false, "数量须大于 0");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var page = FindPage(pageKey);
        if (page is null) page = config.Shop.Pages.FirstOrDefault(x =>
            x.Key.Equals(pageKey, StringComparison.OrdinalIgnoreCase) ||
            x.Name.Contains(pageKey, StringComparison.OrdinalIgnoreCase));
        if (page is null) return (false, "商城页不存在");
        var offer = page.Offers.FirstOrDefault(o =>
            o.ItemKey.Equals(itemKey, StringComparison.OrdinalIgnoreCase));
        if (offer is null) return (false, "该页无此物品");
        if (p.Level < offer.MinLevel) return (false, $"需要 Lv.{offer.MinLevel}");

        var flags = PlayerFlagsHelper.Load(p);
        ResetShopDaily(flags);
        if (offer.MaxBuyPerDay > 0)
        {
            flags.ShopDailyBuys.TryGetValue(offer.ItemKey, out var bought);
            if (bought + count > offer.MaxBuyPerDay)
                return (false, $"今日限购 {offer.MaxBuyPerDay}，已购 {bought}");
        }

        var totalStone = offer.CostSpiritStones * count;
        var totalCrystal = offer.CostSpiritCrystals * count;
        var totalTj = offer.CostBoundTianJing * count;
        if (p.SpiritStones < totalStone) return (false, "灵石不足");
        if (p.SpiritCrystals < totalCrystal) return (false, "灵晶不足");
        if (p.BoundTianJing < totalTj) return (false, "绑定天晶不足");

        p.SpiritStones -= totalStone;
        p.SpiritCrystals -= totalCrystal;
        p.BoundTianJing -= totalTj;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, offer.ItemKey, count);
        InventoryHelper.Save(p, inv);
        string? extra = null;
        if (config.Economy.Effects.ContainsKey(offer.ItemKey))
        {
            inv[offer.ItemKey] = Math.Max(0, InventoryHelper.Get(inv, offer.ItemKey) - count);
            if (inv[offer.ItemKey] <= 0) inv.Remove(offer.ItemKey);
            InventoryHelper.Save(p, inv);
            for (var i = 0; i < count; i++)
            {
                var eff = config.Economy.Effects[offer.ItemKey];
                switch (eff.Type)
                {
                    case "randomCrystal":
                        p.SpiritCrystals += Random.Shared.Next(eff.Min, eff.Max + 1);
                        break;
                    case "randomTianJing":
                        p.BoundTianJing += Random.Shared.Next(eff.Min, eff.Max + 1);
                        break;
                    case "treasureChest":
                        p.SpiritStones += Random.Shared.Next(5000, 50000);
                        break;
                }
            }
            extra = "（已自动开启）";
        }
        if (offer.MaxBuyPerDay > 0)
        {
            flags.ShopDailyBuys.TryGetValue(offer.ItemKey, out var n);
            flags.ShopDailyBuys[offer.ItemKey] = n + count;
        }
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🛒购入 {config.GetItemName(offer.ItemKey)}×{count}{extra}");
    }

    public async Task<(bool Ok, string Reply)> ExchangeAsync(
        string wxId, string mode, long amount, CancellationToken cancellationToken = default)
    {
        if (amount <= 0) return (false, "数量须大于 0");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var ex = config.Shop.Exchange;
        return mode.ToLowerInvariant() switch
        {
            "灵晶" or "crystal" => await ExchangeCrystal(p, amount, ex),
            "灵石" or "stone" => await ExchangeStone(p, amount, ex),
            _ => (false, "用法：【兑换灵晶#数量】或【兑换灵石#灵晶数量】")
        };
    }

    private async Task<(bool Ok, string Reply)> ExchangeCrystal(
        Infrastructure.Data.Entities.PlayerEntity p, long crystals, ShopExchangeRates ex)
    {
        var cost = crystals * ex.SpiritStonesPerCrystal;
        if (p.SpiritStones < cost) return (false, $"需要灵石 {cost:N0}");
        p.SpiritStones -= cost;
        p.SpiritCrystals += crystals;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(CancellationToken.None);
        return (true, $"💱兑换灵晶×{crystals}，消耗灵石 {cost:N0}");
    }

    private async Task<(bool Ok, string Reply)> ExchangeStone(
        Infrastructure.Data.Entities.PlayerEntity p, long crystals, ShopExchangeRates ex)
    {
        if (p.SpiritCrystals < crystals) return (false, "灵晶不足");
        var gain = crystals * ex.SpiritStonesPerCrystal;
        p.SpiritCrystals -= crystals;
        p.SpiritStones += gain;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(CancellationToken.None);
        return (true, $"💱灵晶×{crystals} → 灵石 {gain:N0}");
    }

    private ShopPageDef? FindPage(string key) =>
        config.Shop.Pages.FirstOrDefault(p =>
            p.Key.Equals(key, StringComparison.OrdinalIgnoreCase) ||
            p.Name.Equals(key, StringComparison.OrdinalIgnoreCase));

    private static void ResetShopDaily(PlayerFlagsState flags)
    {
        var today = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        if (flags.ShopDailyDate == today) return;
        flags.ShopDailyDate = today;
        flags.ShopDailyBuys.Clear();
    }
}
