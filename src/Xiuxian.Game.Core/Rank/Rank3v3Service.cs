using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Abstractions.Rank;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Rank;

public sealed class Rank3v3Service(XiuxianDbContext db, GameConfigStore config, ICooldownService cooldown) : IRank3v3Service
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowRankAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var daily = LoadDaily(p);
        ResetDaily(daily, p);
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var tier = GetTier(p.Rank3v3Score);
        return $"""
            =====🧙排位3V3🧙=====
            段位：{tier}
            积分：{p.Rank3v3Score}
            战力：{snap.CombatPower}（需≥{config.Rank3v3.MinCombatPower}）
            今日：{daily.MatchesUsed}/{config.Rank3v3.DailyMatches}场
            =================
            【匹配排位】【排位榜】
            """;
    }

    public async Task<(bool Ok, string Reply)> MatchAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var daily = LoadDaily(p);
        ResetDaily(daily, p);
        if (daily.MatchesUsed >= config.Rank3v3.DailyMatches)
            return (false, "今日排位次数已用完");
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        if (snap.CombatPower < config.Rank3v3.MinCombatPower)
            return (false, $"战力需≥{config.Rank3v3.MinCombatPower}");
        var (cdOk, cdErr) = cooldown.TryUse(p, "rank3v3", config.Cooldowns.RankMatchSeconds);
        if (!cdOk) return (false, cdErr ?? "匹配冷却中");
        daily.MatchesUsed++;
        var enemyPower = (long)(snap.CombatPower * (0.85 + Random.Shared.NextDouble() * 0.3));
        var win = snap.CombatPower >= enemyPower * (0.95 + Random.Shared.NextDouble() * 0.1);
        int delta;
        if (win)
        {
            delta = config.Rank3v3.WinScore;
            p.Cultivation += config.Rank3v3.WinCultivation;
            p.SpiritStones += config.Rank3v3.WinStones;
        }
        else
        {
            delta = p.Rank3v3Score <= config.Rank3v3.ProtectedScore ? 0 : -config.Rank3v3.LoseScore;
        }
        p.Rank3v3Score = Math.Max(0, p.Rank3v3Score + delta);
        SaveDaily(p, daily);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var result = win ? "胜利" : "落败";
        return (true, $"""
            ⚔3V3{result}！敌方战力约{enemyPower}
            积分{(delta >= 0 ? "+" : "")}{delta} → {p.Rank3v3Score}（{GetTier(p.Rank3v3Score)}）
            {(win ? $"修为+{config.Rank3v3.WinCultivation} 灵石+{config.Rank3v3.WinStones}" : "低段位保护不扣分")}
            """);
    }

    public async Task<string> LeaderboardAsync(CancellationToken cancellationToken = default)
    {
        var top = await db.Players.AsNoTracking()
            .OrderByDescending(p => p.Rank3v3Score)
            .Take(10)
            .ToListAsync(cancellationToken);
        if (top.Count == 0) return "暂无排位数据";
        var lines = top.Select((p, i) => $"{i + 1}.{p.NickName ?? "无名"} {p.Rank3v3Score}分 {GetTier(p.Rank3v3Score)}");
        return $"=====排位榜 TOP10=====\n{string.Join("\n", lines)}";
    }

    private string GetTier(int score)
    {
        var tier = config.Rank3v3.Tiers.OrderByDescending(t => t.MinScore).FirstOrDefault(t => score >= t.MinScore);
        return tier?.Name ?? "未定段";
    }

    private static void ResetDaily(DailyState daily, Infrastructure.Data.Entities.PlayerEntity p)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (daily.Date != today)
        {
            daily.Date = today;
            daily.MatchesUsed = 0;
            SaveDaily(p, daily);
        }
    }

    private static DailyState LoadDaily(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.Rank3v3Json)) return new DailyState();
        try { return JsonSerializer.Deserialize<DailyState>(p.Rank3v3Json, JsonOpts) ?? new(); }
        catch { return new DailyState(); }
    }

    private static void SaveDaily(Infrastructure.Data.Entities.PlayerEntity p, DailyState s) =>
        p.Rank3v3Json = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class DailyState
    {
        public string Date { get; set; } = "";
        public int MatchesUsed { get; set; }
    }
}
