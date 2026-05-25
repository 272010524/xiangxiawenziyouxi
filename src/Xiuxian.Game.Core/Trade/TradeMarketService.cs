using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Trade;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Locking;

namespace Xiuxian.Game.Core.Trade;

public sealed class TradeMarketService(
    XiuxianDbContext db,
    GameConfigStore config,
    IDistributedLockService locks) : ITradeMarketService
{
    public Task<string> ShowMarketHelpAsync(CancellationToken ct = default)
    {
        var cfg = config.TradeMarket;
        return Task.FromResult($"""
            =====交易市场·挂单=====
            【挂单出售#物品key#数量#总价灵石】托管物品
            【挂单收购#物品key#数量#总价灵石】托管灵石待成交
            【市场列表#页码】【市场列表#页码#物品key】
            【购买挂单#编号#数量】
            【我的挂单】【撤销挂单#编号】
            手续费：成交额的{cfg.FeePercent}%（最低{cfg.MinFeeStones}灵石，卖方承担）
            挂单有效期：{cfg.OrderTtlHours}小时
            """);
    }

    public async Task<string> ListMarketAsync(int page, string? filterItem, CancellationToken ct = default)
    {
        await ExpireOrdersAsync(ct);
        page = Math.Max(1, page);
        var q = db.TradeMarketOrders.AsNoTracking().Where(o => o.Status == "open" && o.Side == "sell");
        if (!string.IsNullOrWhiteSpace(filterItem))
            q = q.Where(o => o.AssetKey == filterItem);
        var total = await q.CountAsync(ct);
        var pageSize = config.TradeMarket.MaxListingsPerPage;
        var rows = await q.OrderByDescending(o => o.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        if (rows.Count == 0) return "市场暂无卖单。";
        var lines = rows.Select(o =>
            $"#{o.Id} 售 {DescribeOrder(o)} 单价{o.UnitPriceStones:N0}/个 余{o.QuantityRemaining}/{o.Quantity}");
        return $"=====市场列表 {page}/{(total + pageSize - 1) / pageSize}=====\n{string.Join("\n", lines)}\n【购买挂单#编号#数量】";
    }

    public async Task<string> ListMyOrdersAsync(string wxId, CancellationToken ct = default)
    {
        await ExpireOrdersAsync(ct);
        var rows = await db.TradeMarketOrders.AsNoTracking()
            .Where(o => o.SellerWxId == wxId && o.Status == "open")
            .OrderByDescending(o => o.Id).Take(15).ToListAsync(ct);
        if (rows.Count == 0) return "你没有进行中的挂单。";
        var lines = rows.Select(o => $"#{o.Id} {o.Side} {DescribeOrder(o)} 余{o.QuantityRemaining} 至{o.ExpiresAt.ToLocalTime():MM-dd HH:mm}");
        return $"=====我的挂单=====\n{string.Join("\n", lines)}";
    }

    public async Task<(bool Ok, string Reply)> PostSellOrderAsync(
        string wxId, string itemKey, int qty, long totalPrice, CancellationToken ct = default)
    {
        if (qty <= 0 || totalPrice <= 0) return (false, "数量与总价须大于0");
        var item = config.GetItem(itemKey);
        if (item is null) return (false, $"未知物品：{itemKey}");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (await OpenOrderCountAsync(wxId, ct) >= config.TradeMarket.MaxOpenOrdersPerPlayer)
            return (false, "挂单数量已达上限");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, itemKey) < qty) return (false, "物品不足");
        InventoryHelper.Add(inv, itemKey, -qty);
        InventoryHelper.Save(p, inv);

        var escrow = new TradeAssetBundle { Items = { [itemKey] = qty } };
        var order = BuildOrder(wxId, "sell", "item", itemKey, qty, totalPrice, escrow, config.TradeMarket.OrderTtlHours);
        db.TradeMarketOrders.Add(order);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"📋卖单#{order.Id}：{item.Name}×{qty} 总价{totalPrice:N0}灵石（已托管）");
    }

    public async Task<(bool Ok, string Reply)> PostBuyOrderAsync(
        string wxId, string itemKey, int qty, long totalPrice, CancellationToken ct = default)
    {
        if (qty <= 0 || totalPrice <= 0) return (false, "数量与总价须大于0");
        if (config.GetItem(itemKey) is null) return (false, $"未知物品：{itemKey}");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.SpiritStones < totalPrice) return (false, "灵石不足，收购单需预先托管灵石");
        if (await OpenOrderCountAsync(wxId, ct) >= config.TradeMarket.MaxOpenOrdersPerPlayer)
            return (false, "挂单数量已达上限");

        p.SpiritStones -= totalPrice;
        var escrow = new TradeAssetBundle { SpiritStones = totalPrice };
        var order = BuildOrder(wxId, "buy", "item", itemKey, qty, totalPrice, escrow, config.TradeMarket.OrderTtlHours);
        db.TradeMarketOrders.Add(order);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"📋买单#{order.Id}：收购{itemKey}×{qty} 限价{totalPrice:N0}灵石（已托管）");
    }

    public async Task<(bool Ok, string Reply)> BuyOrderAsync(string wxId, long orderId, int qty, CancellationToken ct = default)
    {
        if (qty <= 0) return (false, "数量须大于0");
        await using var gate = await locks.TryAcquireAsync($"market:{orderId}", TimeSpan.FromSeconds(20), ct);
        if (gate is null) return (false, "订单处理中");

        var order = await db.TradeMarketOrders.FirstOrDefaultAsync(o => o.Id == orderId && o.Status == "open", ct);
        if (order is null) return (false, "挂单不存在或已结束");
        if (order.SellerWxId == wxId) return (false, "不能购买自己的挂单");
        if (qty > order.QuantityRemaining) return (false, $"剩余仅{order.QuantityRemaining}");

        var buyer = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (buyer is null) return (false, ZhengfaTexts.NeedRegister);

        if (order.Side == "sell")
            return await FillSellOrderAsync(buyer, order, qty, ct);

        return await FillBuyOrderAsync(buyer, order, qty, ct);
    }

    private async Task<(bool Ok, string Reply)> FillSellOrderAsync(
        Infrastructure.Data.Entities.PlayerEntity buyer, TradeMarketOrderEntity order, int qty, CancellationToken ct)
    {
        var payStones = order.UnitPriceStones * qty;
        var fee = Math.Max(config.TradeMarket.MinFeeStones, payStones * config.TradeMarket.FeePercent / 100);
        if (buyer.SpiritStones < payStones) return (false, "灵石不足");

        var seller = await db.Players.FirstOrDefaultAsync(x => x.WxId == order.SellerWxId, ct);
        if (seller is null) return (false, "卖家数据异常");
        var key = order.AssetKey!;
        var inv = InventoryHelper.Parse(buyer.InventoryJson);
        InventoryHelper.Add(inv, key, qty);
        InventoryHelper.Save(buyer, inv);
        buyer.SpiritStones -= payStones;
        seller.SpiritStones += payStones - fee;

        order.QuantityRemaining -= qty;
        if (order.QuantityRemaining <= 0) order.Status = "filled";
        buyer.UpdatedAt = DateTimeOffset.UtcNow;
        seller.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🤝成交！购入{config.GetItemName(key)}×{qty} 支付{payStones:N0}灵石（卖方手续费{fee}）");
    }

    private async Task<(bool Ok, string Reply)> FillBuyOrderAsync(
        Infrastructure.Data.Entities.PlayerEntity seller, TradeMarketOrderEntity order, int qty, CancellationToken ct)
    {
        var key = order.AssetKey!;
        var inv = InventoryHelper.Parse(seller.InventoryJson);
        if (InventoryHelper.Get(inv, key) < qty) return (false, "你的物品不足，无法卖给该收购单");
        InventoryHelper.Add(inv, key, -qty);
        InventoryHelper.Save(seller, inv);

        var payStones = order.UnitPriceStones * qty;
        var fee = Math.Max(config.TradeMarket.MinFeeStones, payStones * config.TradeMarket.FeePercent / 100);
        var buyer = await db.Players.FirstOrDefaultAsync(x => x.WxId == order.SellerWxId, ct);
        if (buyer is null) return (false, "买家挂单方异常");
        if (buyer.SpiritStones < payStones) return (false, "收购方托管灵石不足");

        buyer.SpiritStones -= payStones;
        seller.SpiritStones += payStones - fee;
        var bInv = InventoryHelper.Parse(buyer.InventoryJson);
        InventoryHelper.Add(bInv, key, qty);
        InventoryHelper.Save(buyer, bInv);

        order.QuantityRemaining -= qty;
        if (order.QuantityRemaining <= 0) order.Status = "filled";
        seller.UpdatedAt = DateTimeOffset.UtcNow;
        buyer.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🤝成交！售出{config.GetItemName(key)}×{qty} 获得{payStones - fee:N0}灵石");
    }

    public async Task<(bool Ok, string Reply)> CancelOrderAsync(string wxId, long orderId, CancellationToken ct = default)
    {
        var order = await db.TradeMarketOrders.FirstOrDefaultAsync(o => o.Id == orderId && o.Status == "open", ct);
        if (order is null) return (false, "挂单不存在");
        if (order.SellerWxId != wxId) return (false, "只能撤销自己的挂单");

        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var escrow = TradeAssetBundle.FromJson(order.EscrowJson);
        TradeAssetBundle.Give(p, escrow);
        order.Status = "cancelled";
        order.QuantityRemaining = 0;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"已撤销挂单#{orderId}，托管资源已退回");
    }

    private static TradeMarketOrderEntity BuildOrder(
        string wxId, string side, string assetType, string? assetKey, int qty, long totalPrice, TradeAssetBundle escrow, int ttlHours)
    {
        var unit = Math.Max(1, totalPrice / qty);
        return new TradeMarketOrderEntity
        {
            SellerWxId = wxId,
            Side = side,
            AssetType = assetType,
            AssetKey = assetKey,
            Quantity = qty,
            QuantityRemaining = qty,
            TotalPriceStones = totalPrice,
            UnitPriceStones = unit,
            EscrowJson = escrow.ToJson(),
            Status = "open",
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(ttlHours)
        };
    }

    private async Task<int> OpenOrderCountAsync(string wxId, CancellationToken ct) =>
        await db.TradeMarketOrders.CountAsync(o => o.SellerWxId == wxId && o.Status == "open", ct);

    private async Task ExpireOrdersAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var expired = await db.TradeMarketOrders.Where(o => o.Status == "open" && o.ExpiresAt < now).ToListAsync(ct);
        foreach (var o in expired)
        {
            var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == o.SellerWxId, ct);
            if (p is not null)
            {
                TradeAssetBundle.Give(p, TradeAssetBundle.FromJson(o.EscrowJson));
                p.UpdatedAt = DateTimeOffset.UtcNow;
            }
            o.Status = "expired";
            o.QuantityRemaining = 0;
        }
        if (expired.Count > 0) await db.SaveChangesAsync(ct);
    }

    private static string DescribeOrder(TradeMarketOrderEntity o) =>
        o.AssetType == "item" ? $"{o.AssetKey}×{o.Quantity}" : o.AssetType;
}
