using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Guild;

public sealed class GuildWarService(
    XiuxianDbContext db,
    GameConfigStore config,
    GuildWarStateStore stateStore) : IGuildWarService
{
    public async Task<string> ShowWarMenuAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.GuildId is null) return "请先加入仙盟";
        var guild = await db.Guilds.AsNoTracking().FirstOrDefaultAsync(g => g.Id == p.GuildId, cancellationToken);
        var season = stateStore.Load();
        EnsureSeason(season);
        var registered = season.RegisteredGuildIds.Contains(p.GuildId.Value);
        var points = season.GuildPoints.GetValueOrDefault(p.GuildId.Value);
        return $"""
            =====⚔仙盟战·赛季 {season.SeasonKey}=====
            仙盟：{guild?.Name ?? "?"} {(registered ? "✅已报名" : "未报名")}
            赛季积分：{points}
            报名消耗：仙盟功德 {config.GuildWar.RegisterCostMerit}
            已战：{season.Battles.Count} 场
            【宣战】报名本赛季
            【仙盟战榜】周赛季排行
            【天庭战】周六攻城（完整规则）
            每周一 04:00 周赛匹配
            """;
    }

    public async Task<(bool Ok, string Reply)> RegisterWarAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.GuildId is null) return (false, "请先加入仙盟");
        if (p.GuildRole is not "盟主" and not "副盟主") return (false, "仅盟主/副盟主可报名");
        var guild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == p.GuildId, cancellationToken);
        if (guild is null) return (false, "仙盟不存在");
        if (guild.Merit < config.GuildWar.RegisterCostMerit)
            return (false, $"仙盟功德不足，需要{config.GuildWar.RegisterCostMerit}");
        var season = stateStore.Load();
        EnsureSeason(season);
        if (season.RegisteredGuildIds.Contains(guild.Id))
            return (false, "本盟已报名本赛季");
        guild.Merit -= config.GuildWar.RegisterCostMerit;
        season.RegisteredGuildIds.Add(guild.Id);
        season.GuildPoints[guild.Id] = 0;
        stateStore.Save(season);
        guild.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📯【{guild.Name}】已报名仙盟战赛季 {season.SeasonKey}！");
    }

    public async Task<string> ShowSeasonBoardAsync(CancellationToken cancellationToken = default)
    {
        var season = stateStore.Load();
        EnsureSeason(season);
        if (season.GuildPoints.Count == 0)
            return "=====仙盟战榜=====\n暂无积分，【宣战】报名后等待周一匹配。";
        var guilds = await db.Guilds.AsNoTracking().ToListAsync(cancellationToken);
        var lines = season.GuildPoints.OrderByDescending(kv => kv.Value).Take(15)
            .Select((kv, i) =>
            {
                var g = guilds.FirstOrDefault(x => x.Id == kv.Key);
                return $"{i + 1}.【{g?.Name ?? kv.Key.ToString()}】{kv.Value}分";
            });
        return $"=====仙盟战榜 {season.SeasonKey}=====\n{string.Join("\n", lines)}";
    }

    public async Task ProcessSeasonTickAsync(CancellationToken cancellationToken = default)
    {
        var season = stateStore.Load();
        EnsureSeason(season);
        if (season.RegisteredGuildIds.Count < 2) return;
        var ids = season.RegisteredGuildIds.OrderBy(_ => Random.Shared.Next()).ToList();
        var battles = 0;
        for (var i = 0; i + 1 < ids.Count && battles < config.GuildWar.BattlesPerSeason; i += 2)
        {
            var aId = ids[i];
            var bId = ids[i + 1];
            var powerA = await SumGuildPowerAsync(aId, cancellationToken);
            var powerB = await SumGuildPowerAsync(bId, cancellationToken);
            var winner = powerA >= powerB ? aId : bId;
            var loser = winner == aId ? bId : aId;
            season.GuildPoints[winner] = season.GuildPoints.GetValueOrDefault(winner) + 3;
            season.GuildPoints[loser] = season.GuildPoints.GetValueOrDefault(loser) + 1;
            season.Battles.Add(new GuildWarBattleRecord
            {
                GuildA = aId, GuildB = bId, WinnerGuildId = winner, At = DateTimeOffset.UtcNow
            });
            var winGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == winner, cancellationToken);
            var loseGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == loser, cancellationToken);
            if (winGuild is not null) winGuild.Merit += config.GuildWar.WinMeritReward;
            if (loseGuild is not null) loseGuild.Merit += config.GuildWar.LoseMeritReward;
            await GrantMembersCultivationAsync(winner, cancellationToken);
            battles++;
        }
        season.LastTickAt = DateTimeOffset.UtcNow;
        stateStore.Save(season);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<long> SumGuildPowerAsync(long guildId, CancellationToken ct)
    {
        var members = await db.Players.AsNoTracking().Where(p => p.GuildId == guildId).ToListAsync(ct);
        long sum = 0;
        foreach (var m in members)
            sum += AttributeCalculator.CalcCombatPower(
                AttributeCalculator.CalcCombatStats(m, config).Hp,
                AttributeCalculator.CalcCombatStats(m, config).Atk,
                AttributeCalculator.CalcCombatStats(m, config).Def,
                AttributeCalculator.CalcCombatStats(m, config).Hit,
                AttributeCalculator.CalcCombatStats(m, config).Dodge,
                AttributeCalculator.CalcCombatStats(m, config).Crit,
                AttributeCalculator.CalcCombatStats(m, config).Res);
        return sum;
    }

    private async Task GrantMembersCultivationAsync(long guildId, CancellationToken ct)
    {
        var members = await db.Players.Where(p => p.GuildId == guildId).ToListAsync(ct);
        foreach (var m in members)
        {
            m.Cultivation += config.GuildWar.CultivationRewardPerMember;
            m.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }

    private static void EnsureSeason(GuildWarSeasonState season)
    {
        var key = GetSeasonKey();
        if (season.SeasonKey == key) return;
        season.SeasonKey = key;
        season.RegisteredGuildIds.Clear();
        season.GuildPoints.Clear();
        season.Battles.Clear();
    }

    private static string GetSeasonKey()
    {
        var cn = DateTime.UtcNow.AddHours(8);
        return $"{cn.Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(cn):D2}";
    }
}
