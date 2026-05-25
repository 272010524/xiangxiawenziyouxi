using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Lundao;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Lundao;

public sealed class LundaoService(
    XiuxianDbContext db,
    GameConfigStore config,
    IDailyService daily,
    ICooldownService cooldown,
    IRealtimeCombatService combat) : ILundaoService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private static readonly string[] WinPhrases = ["挥手可灭", "碾压对手", "胜券在握", "略胜一筹"];
    private static readonly string[] LosePhrases = ["难以匹敌", "岌岌可危", "自挖坟墓", "稍逊一筹"];

    public async Task<string> ShowLundaoAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = Load(p);
        ResetDaily(state);
        if (state.Opponents.Count == 0)
            GenerateOpponents(p, state);
        Save(p, state);
        await db.SaveChangesAsync(cancellationToken);
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var lines = state.Opponents.Select((o, i) =>
            $"{i + 1}.{o.Name}  {o.Hint}（战力约{o.Power}）");
        return $"""
            ⚔轮道次数剩余:{config.Lundao.MaxAttemptsPerDay - state.UsedToday}
            🏹天梯分:{p.LundaoScore}
            =====🧙匹配结果🧙=====
            {string.Join("\n", lines)}
            ==============
            【轮道#编号】挑战对手
            【重新匹配】每日限1次
            我方战力：{snap.CombatPower}
            """;
    }

    public async Task<(bool Ok, string Reply)> RematchAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        ResetDaily(state);
        if (state.RematchedToday)
            return (false, "今日已重新匹配过");
        state.RematchedToday = true;
        GenerateOpponents(p, state);
        Save(p, state);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "🔄已重新匹配对手，发送【轮道】查看");
    }

    public async Task<(bool Ok, string Reply)> ChallengeAsync(string wxId, int index, CancellationToken cancellationToken = default)
    {
        if (index < 1 || index > config.Lundao.OpponentsPerMatch)
            return (false, $"编号1-{config.Lundao.OpponentsPerMatch}");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var (cdOk, cdErr) = cooldown.TryUse(p, "lundao", config.Cooldowns.LundaoSeconds);
        if (!cdOk) return (false, cdErr ?? "轮道冷却中");
        var state = Load(p);
        ResetDaily(state);
        if (state.UsedToday >= config.Lundao.MaxAttemptsPerDay)
            return (false, "今日轮道次数已用完");
        if (state.Opponents.Count < index)
        {
            GenerateOpponents(p, state);
            if (state.Opponents.Count < index) return (false, "请先【轮道】匹配");
        }
        var opp = state.Opponents[index - 1];
        state.UsedToday++;
        Save(p, state);
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "lundao", 1, cancellationToken);
        return await combat.StartLundaoFightAsync(wxId, opp.Name, opp.Power, cancellationToken);
    }

    private void GenerateOpponents(Infrastructure.Data.Entities.PlayerEntity p, LundaoState state)
    {
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        state.Opponents.Clear();
        for (var i = 0; i < config.Lundao.OpponentsPerMatch; i++)
        {
            var factor = 0.7 + Random.Shared.NextDouble() * 0.6;
            var power = (long)(snap.CombatPower * factor);
            var ratio = (double)snap.CombatPower / power;
            var hint = ratio >= 1.2 ? "挥手可灭" : ratio >= 0.9 ? "势均力敌" : "自挖坟墓";
            state.Opponents.Add(new OpponentState
            {
                Name = $"神秘高手·{Random.Shared.Next(100, 999)}",
                Power = power,
                Hint = hint
            });
        }
    }

    private static void ResetDaily(LundaoState state)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (state.Date != today)
        {
            state.Date = today;
            state.UsedToday = 0;
            state.RematchedToday = false;
            state.Opponents.Clear();
        }
    }

    private static LundaoState Load(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.LundaoJson)) return new LundaoState();
        try { return JsonSerializer.Deserialize<LundaoState>(p.LundaoJson, JsonOpts) ?? new(); }
        catch { return new LundaoState(); }
    }

    private static void Save(Infrastructure.Data.Entities.PlayerEntity p, LundaoState s) =>
        p.LundaoJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class LundaoState
    {
        public string Date { get; set; } = "";
        public int UsedToday { get; set; }
        public bool RematchedToday { get; set; }
        public List<OpponentState> Opponents { get; set; } = [];
    }

    private sealed class OpponentState
    {
        public string Name { get; set; } = "";
        public long Power { get; set; }
        public string Hint { get; set; } = "";
    }
}
