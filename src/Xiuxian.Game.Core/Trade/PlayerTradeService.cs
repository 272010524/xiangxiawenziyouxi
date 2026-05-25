using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Trade;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Locking;

namespace Xiuxian.Game.Core.Trade;

public sealed class PlayerTradeService(
    XiuxianDbContext db,
    IDistributedLockService locks) : IPlayerTradeService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private static readonly TimeSpan TradeTtl = TimeSpan.FromHours(24);

    public Task<string> ShowTradeHelpAsync(string wxId, CancellationToken ct = default) =>
        Task.FromResult("""
            =====玩家交易=====
            【发起交易#对方UID#灵石#数量】仅赠送
            【交易请求#UID#灵石#5000#灵晶#10】双向交换
            【我的交易】【接受交易#编号】【取消交易#编号】
            手续费：每笔 1% 灵石（最低100）
            挂单：【交易市场】【挂单出售#key#数量#总价】【购买挂单#编号#数量】
            """);

    public async Task<string> ListMyTradesAsync(string wxId, CancellationToken ct = default)
    {
        await ExpireOldAsync(ct);
        var rows = await db.PlayerTrades.AsNoTracking()
            .Where(t => (t.FromWxId == wxId || t.ToWxId == wxId) && t.Status == "pending")
            .OrderByDescending(t => t.Id)
            .Take(10)
            .ToListAsync(ct);
        if (rows.Count == 0) return "暂无待处理交易。";
        var lines = rows.Select(t =>
        {
            var role = t.FromWxId == wxId ? "发出" : "收到";
            return $"#{t.Id} {role} → {FormatBundle(t.OfferJson)} 索求{FormatBundle(t.RequestJson)} 至{t.ExpiresAt.ToLocalTime():MM-dd HH:mm}";
        });
        return $"=====我的交易=====\n{string.Join("\n", lines)}";
    }

    public async Task<(bool Ok, string Reply)> CreateTradeAsync(
        string fromWxId, long toUid, string offerSpec, string? requestSpec, CancellationToken ct = default)
    {
        var from = await db.Players.FirstOrDefaultAsync(x => x.WxId == fromWxId, ct);
        if (from is null) return (false, ZhengfaTexts.NeedRegister);
        var to = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.Id == toUid, ct);
        if (to is null) return (false, "对方不存在");
        if (to.WxId == fromWxId) return (false, "不能与自己交易");

        if (!TradeAssetBundle.TryParseSpec(offerSpec, out var offer, out var err))
            return (false, err!);
        TradeAssetBundle? request = null;
        if (!string.IsNullOrWhiteSpace(requestSpec))
        {
            if (!TradeAssetBundle.TryParseSpec(requestSpec, out request, out err))
                return (false, err!);
        }

        if (!TradeAssetBundle.HasAssets(from, offer))
            return (false, "你的资源不足以发起该交易");

        var fee = Math.Max(100, (long)(offer.SpiritStones * 0.01));
        if (offer.SpiritStones > 0 && from.SpiritStones < offer.SpiritStones + fee)
            return (false, $"灵石不足（含手续费{fee}）");

        var trade = new PlayerTradeEntity
        {
            FromWxId = fromWxId,
            ToWxId = to.WxId,
            Status = "pending",
            OfferJson = JsonSerializer.Serialize(offer, JsonOpts),
            RequestJson = request is null ? "{}" : JsonSerializer.Serialize(request, JsonOpts),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.Add(TradeTtl)
        };
        db.PlayerTrades.Add(trade);
        await db.SaveChangesAsync(ct);
        var reqText = request is null ? "（赠送）" : $" 换 {FormatBundle(trade.RequestJson)}";
        return (true, $"📦已发起交易#{trade.Id} →【{to.NickName}】UID{toUid}\n提供{FormatBundle(trade.OfferJson)}{reqText}\n对方发【接受交易#{trade.Id}】");
    }

    public async Task<(bool Ok, string Reply)> AcceptTradeAsync(string wxId, long tradeId, CancellationToken ct = default)
    {
        await using var gate = await locks.TryAcquireAsync($"trade:{tradeId}", TimeSpan.FromSeconds(30), ct);
        if (gate is null) return (false, "交易处理中，请稍后");

        await ExpireOldAsync(ct);
        var trade = await db.PlayerTrades.FirstOrDefaultAsync(t => t.Id == tradeId && t.Status == "pending", ct);
        if (trade is null) return (false, "交易不存在或已结束");
        if (trade.ToWxId != wxId) return (false, "仅接收方可接受");

        var from = await db.Players.FirstOrDefaultAsync(x => x.WxId == trade.FromWxId, ct);
        var to = await db.Players.FirstOrDefaultAsync(x => x.WxId == trade.ToWxId, ct);
        if (from is null || to is null) return (false, "玩家数据异常");

        var offer = TradeAssetBundle.FromJson(trade.OfferJson);
        var request = TradeAssetBundle.FromJson(trade.RequestJson);
        var fee = Math.Max(100, (long)(offer.SpiritStones * 0.01));

        if (!TradeAssetBundle.HasAssets(from, offer) || from.SpiritStones < offer.SpiritStones + fee)
            return (false, "发起方资源已不足，交易作废");
        if (request.TotalValue() > 0 && !TradeAssetBundle.HasAssets(to, request))
            return (false, "你的资源不足以完成交换");

        TradeAssetBundle.Take(from, offer);
        from.SpiritStones -= fee;
        TradeAssetBundle.Give(to, offer);
        if (request.TotalValue() > 0)
        {
            TradeAssetBundle.Take(to, request);
            TradeAssetBundle.Give(from, request);
        }

        trade.Status = "completed";
        from.UpdatedAt = DateTimeOffset.UtcNow;
        to.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🤝交易#{tradeId}完成！手续费{fee}灵石已从发起方扣除。");
    }

    public async Task<(bool Ok, string Reply)> CancelTradeAsync(string wxId, long tradeId, CancellationToken ct = default)
    {
        var trade = await db.PlayerTrades.FirstOrDefaultAsync(t => t.Id == tradeId && t.Status == "pending", ct);
        if (trade is null) return (false, "交易不存在");
        if (trade.FromWxId != wxId && trade.ToWxId != wxId)
            return (false, "无权取消");
        trade.Status = "cancelled";
        await db.SaveChangesAsync(ct);
        return (true, $"已取消交易#{tradeId}");
    }

    private async Task ExpireOldAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await db.PlayerTrades
            .Where(t => t.Status == "pending" && t.ExpiresAt < now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, "expired"), ct);
    }

    private static string FormatBundle(string json)
    {
        try { return TradeAssetBundle.FromJson(json).Describe(); }
        catch { return json; }
    }
}
