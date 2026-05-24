using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Paradise;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Paradise;

public sealed class ParadiseService(XiuxianDbContext db, GameConfigStore config) : IParadiseService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowParadiseAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var st = Load(p);
        ResetDaily(st);
        var lines = config.Paradise.Games.Select(g =>
            $"🎮{g.Name}：【乐园骰子#大#灵石】或【乐园红包#单#灵石】");
        return $"""
            =====🧙数字乐园🧙=====
            今日已玩：{st.BetsToday}/{config.Paradise.DailyBetLimit} 次
            今日盈亏：{(st.NetToday >= 0 ? "+" : "")}{st.NetToday} 灵石
            赔率：猜中返还 {config.Paradise.WinMultiplier:P0}（含本金）
            下注范围：{config.Paradise.MinBetSpiritStones}~{config.Paradise.MaxBetSpiritStones} 灵石
            {string.Join("\n", lines)}
            🎲骰子：三颗骰子总和 4-10 为小，11-17 为大，豹子庄家通吃
            🧧红包：随机 1-99，猜单/双
            ==================
            """;
    }

    public Task<(bool Ok, string Reply)> PlayDiceAsync(string wxId, string choice, long bet, CancellationToken cancellationToken = default) =>
        PlayAsync(wxId, "dice", choice, bet, cancellationToken);

    public Task<(bool Ok, string Reply)> PlayRedPacketAsync(string wxId, string choice, long bet, CancellationToken cancellationToken = default) =>
        PlayAsync(wxId, "redpacket", choice, bet, cancellationToken);

    private async Task<(bool Ok, string Reply)> PlayAsync(string wxId, string gameKey, string choiceLabel, long bet, CancellationToken ct)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var game = config.Paradise.Games.FirstOrDefault(g => g.Key == gameKey);
        if (game is null) return (false, "玩法不存在");
        var choice = ResolveChoice(game, choiceLabel);
        if (choice is null) return (false, $"请选择：{string.Join("/", game.Choices.Select(c => c.Label))}");

        if (bet < config.Paradise.MinBetSpiritStones || bet > config.Paradise.MaxBetSpiritStones)
            return (false, $"下注须在 {config.Paradise.MinBetSpiritStones}~{config.Paradise.MaxBetSpiritStones} 灵石");

        var st = Load(p);
        ResetDaily(st);
        if (st.BetsToday >= config.Paradise.DailyBetLimit)
            return (false, "今日乐园次数已用完");

        if (p.SpiritStones < bet) return (false, "灵石不足");
        p.SpiritStones -= bet;

        bool win;
        string detail;
        if (gameKey == "dice")
        {
            var d1 = Random.Shared.Next(1, 7);
            var d2 = Random.Shared.Next(1, 7);
            var d3 = Random.Shared.Next(1, 7);
            var sum = d1 + d2 + d3;
            var leopard = d1 == d2 && d2 == d3;
            string size;
            if (leopard) size = "豹子";
            else if (sum <= 10) size = "小";
            else size = "大";
            win = !leopard && ((choice.Key == "big" && size == "大") || (choice.Key == "small" && size == "小"));
            detail = $"🎲{d1}+{d2}+{d3}={sum} →{size}";
        }
        else
        {
            var num = Random.Shared.Next(1, 100);
            var parity = num % 2 == 0 ? "双" : "单";
            win = (choice.Key == "odd" && parity == "单") || (choice.Key == "even" && parity == "双");
            detail = $"🧧灵脉红包开出 {num}（{parity}）";
        }

        long delta;
        if (win)
        {
            var payout = (long)(bet * config.Paradise.WinMultiplier);
            p.SpiritStones += payout;
            delta = payout - bet;
        }
        else
        {
            delta = -bet;
        }

        st.BetsToday++;
        st.NetToday += delta;
        Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var result = win ? "🥰猜中！" : "😢未中";
        return (true, $"{result}\n{detail}\n{(win ? $"获得 {bet * config.Paradise.WinMultiplier:0} 灵石" : $"失去 {bet} 灵石")}\n今日剩余 {config.Paradise.DailyBetLimit - st.BetsToday} 次");
    }

    private static ParadiseChoiceDef? ResolveChoice(ParadiseGameDef game, string label)
    {
        foreach (var c in game.Choices)
        {
            if (c.Key.Equals(label, StringComparison.OrdinalIgnoreCase) ||
                c.Label.Equals(label, StringComparison.OrdinalIgnoreCase) ||
                c.Aliases.Any(a => a.Equals(label, StringComparison.OrdinalIgnoreCase)))
                return c;
        }
        return null;
    }

    private static void ResetDaily(ParadiseState st)
    {
        var today = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        if (st.Day == today) return;
        st.Day = today;
        st.BetsToday = 0;
        st.NetToday = 0;
    }

    private sealed class ParadiseState
    {
        public string Day { get; set; } = "";
        public int BetsToday { get; set; }
        public long NetToday { get; set; }
    }

    private static ParadiseState Load(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.ParadiseJson)) return new();
        try { return JsonSerializer.Deserialize<ParadiseState>(p.ParadiseJson, JsonOpts) ?? new(); }
        catch { return new(); }
    }

    private static void Save(Infrastructure.Data.Entities.PlayerEntity p, ParadiseState s) =>
        p.ParadiseJson = JsonSerializer.Serialize(s, JsonOpts);
}
