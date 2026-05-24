using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Guild;

public sealed class GuildService(XiuxianDbContext db, GameConfigStore config) : IGuildService
{
    public async Task<string> ShowGuildAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.GuildId is null)
        {
            return $"""
                =====🧙仙盟🧙=====
                🏤仙盟：无
                🔱个人贡献：{p.GuildContribution}
                =================
                【创建仙盟#名字】需{config.Guild.CreateCostCrystals}灵晶+{config.Guild.CreateCostBoundTianJing}绑定天晶
                【仙盟列表】加入仙盟
                """;
        }
        var g = await db.Guilds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.GuildId, cancellationToken);
        if (g is null) return "仙盟数据异常";
        var count = await db.Players.CountAsync(x => x.GuildId == g.Id, cancellationToken);
        var levelName = GetLevelName(g.Level);
        var max = g.MaxMembers(config.Guild.BaseMaxMembers, config.Guild.MembersPerLevel);
        return $"""
            =====🧙仙盟🧙=====
            🏤仙盟：{g.Name}
            🏤等级：{g.Level}（{levelName}）
            🧑‍🤝‍🧑人数：{count}/{max}
            📓职位：{p.GuildRole ?? "成员"}
            💰仙盟功绩：{g.Merit}
            🔱个人贡献：{p.GuildContribution}
            =================
            【仙盟捐献#100的倍数】
            【仙盟列表】【退出仙盟】
            """;
    }

    public async Task<(bool Ok, string Reply)> CreateGuildAsync(string wxId, string name, CancellationToken cancellationToken = default)
    {
        name = name.Trim();
        if (name.Length is < 2 or > 12) return (false, "仙盟名需2-12字");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.GuildId is not null) return (false, "已在仙盟中");
        if (p.SpiritCrystals < config.Guild.CreateCostCrystals)
            return (false, $"灵晶不足，需要{config.Guild.CreateCostCrystals}");
        if (p.BoundTianJing < config.Guild.CreateCostBoundTianJing)
            return (false, $"绑定天晶不足，需要{config.Guild.CreateCostBoundTianJing}");
        if (await db.Guilds.AnyAsync(g => g.Name == name, cancellationToken))
            return (false, "仙盟名已存在");
        var now = DateTimeOffset.UtcNow;
        var guild = new GuildEntity
        {
            Name = name,
            Level = 1,
            Merit = 0,
            LeaderWxId = wxId,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Guilds.Add(guild);
        await db.SaveChangesAsync(cancellationToken);
        p.SpiritCrystals -= config.Guild.CreateCostCrystals;
        p.BoundTianJing -= config.Guild.CreateCostBoundTianJing;
        p.GuildId = guild.Id;
        p.GuildRole = "盟主";
        p.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🏤创建仙盟【{name}】成功！你成为盟主。");
    }

    public async Task<string> ListGuildsAsync(CancellationToken cancellationToken = default)
    {
        var list = await db.Guilds.AsNoTracking()
            .OrderByDescending(g => g.Merit)
            .Take(10)
            .ToListAsync(cancellationToken);
        if (list.Count == 0) return "暂无仙盟，发送【创建仙盟#名字】开创基业。";
        var lines = new List<string>();
        foreach (var g in list)
        {
            var cnt = await db.Players.CountAsync(p => p.GuildId == g.Id, cancellationToken);
            var max = g.MaxMembers(config.Guild.BaseMaxMembers, config.Guild.MembersPerLevel);
            lines.Add($"ID{g.Id}【{g.Name}】Lv.{g.Level} {cnt}/{max}人 功绩{g.Merit}");
        }
        return $"=====仙盟列表=====\n{string.Join("\n", lines)}\n【加入仙盟#ID】";
    }

    public async Task<(bool Ok, string Reply)> JoinGuildAsync(string wxId, long guildId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.GuildId is not null) return (false, "已在仙盟中");
        var g = await db.Guilds.FirstOrDefaultAsync(x => x.Id == guildId, cancellationToken);
        if (g is null) return (false, "仙盟不存在");
        var count = await db.Players.CountAsync(x => x.GuildId == g.Id, cancellationToken);
        if (count >= g.MaxMembers(config.Guild.BaseMaxMembers, config.Guild.MembersPerLevel))
            return (false, "仙盟人数已满");
        p.GuildId = g.Id;
        p.GuildRole = "成员";
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅加入仙盟【{g.Name}】");
    }

    public async Task<(bool Ok, string Reply)> DonateAsync(string wxId, int crystalUnits, CancellationToken cancellationToken = default)
    {
        if (crystalUnits < 1) return (false, "用法：【仙盟捐献#100的倍数】，如【仙盟捐献#1】=100灵晶");
        var crystals = crystalUnits * config.Guild.DonateCrystalsPer100;
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.GuildId is null) return (false, "未加入仙盟");
        if (p.SpiritCrystals < crystals) return (false, $"灵晶不足，需要{crystals}");
        var g = await db.Guilds.FirstOrDefaultAsync(x => x.Id == p.GuildId, cancellationToken);
        if (g is null) return (false, "仙盟不存在");
        p.SpiritCrystals -= crystals;
        var contrib = crystalUnits * config.Guild.ContributionPer100Crystals;
        var merit = crystalUnits * config.Guild.MeritPer100Crystals;
        p.GuildContribution += contrib;
        g.Merit += merit;
        g.UpdatedAt = DateTimeOffset.UtcNow;
        TryAutoLevelUp(g);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"💰捐献{crystals}灵晶，贡献+{contrib}，仙盟功绩+{merit}");
    }

    public async Task<(bool Ok, string Reply)> LeaveGuildAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.GuildId is null) return (false, "未加入仙盟");
        if (p.GuildRole == "盟主")
            return (false, "盟主需转让或解散仙盟（暂请保留仙盟）");
        p.GuildId = null;
        p.GuildRole = null;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "已退出仙盟。");
    }

    private void TryAutoLevelUp(GuildEntity g)
    {
        while (g.Level < config.Guild.MaxLevel)
        {
            var idx = g.Level;
            if (idx >= config.Guild.MeritThresholds.Count) break;
            if (g.Merit < config.Guild.MeritThresholds[idx]) break;
            g.Level++;
        }
    }

    private string GetLevelName(int level)
    {
        if (level <= 0 || level > config.Guild.LevelNames.Count)
            return $"Lv.{level}";
        return config.Guild.LevelNames[level - 1];
    }
}
