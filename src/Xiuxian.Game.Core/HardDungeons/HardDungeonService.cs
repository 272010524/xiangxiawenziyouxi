using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.HardDungeons;

public sealed class HardDungeonService(XiuxianDbContext db, GameConfigStore config) : IHardDungeonService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ListHardDungeonsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        ResetWeek(p);
        long power;
        if (p.PartyId is not null)
        {
            var party = await db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
            power = party is null ? 0 : await TeamHelper.GetTeamCombatPowerAsync(db, config, party, cancellationToken);
        }
        else
            power = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        var state = LoadWeekly(p);
        var lines = config.HardDungeons.Dungeons.Select(d =>
        {
            var eff = (long)(d.BossPower * d.SkillPowerBonus);
            var skills = d.Skills.Count > 0 ? $" 技能:{string.Join("/", d.Skills)}" : "";
            return $"{d.Id}.【{d.Name}】战力{eff} Lv.{d.MinLevel}{skills}";
        });
        return $"""
            =====🧙困难副本🧙=====
            本周：{state.RunsUsed}/{config.HardDungeons.WeeklyLimit}（需组队1-3人）
            战力：{power}
            {string.Join("\n", lines)}
            【进入困难副本#编号】【领取困难副本】
            """;
    }

    public async Task<(bool Ok, string Reply)> EnterHardDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "困难副本需组队，请先【创建队伍】");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "队伍无效");
        if (party.LeaderWxId != wxId) return (false, "仅队长可开启困难副本");
        var members = TeamHelper.ParseMembers(party);
        if (members.Count < config.HardDungeons.MinPartySize)
            return (false, $"至少{config.HardDungeons.MinPartySize}人组队");
        ResetWeek(p);
        var state = LoadWeekly(p);
        if (state.RunsUsed >= config.HardDungeons.WeeklyLimit)
            return (false, "本周困难副本次数已用完");
        var d = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (d is null) return (false, "副本不存在");
        if (p.Level < d.MinLevel) return (false, $"需要 Lv.{d.MinLevel}");
        var effectiveBoss = (long)(d.BossPower * d.SkillPowerBonus);
        var power = await TeamHelper.GetTeamCombatPowerAsync(db, config, party, cancellationToken);
        if (power < effectiveBoss) return (false, $"组队战力不足 {power}/{effectiveBoss}");
        state.RunsUsed++;
        SaveWeekly(p, state);
        p.PendingHardDungeonId = dungeonId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var skillText = d.Skills.Count > 0 ? $"\nBOSS发动：{string.Join("、", d.Skills)}" : "";
        return (true, $"⚔队伍击退【{d.Name}】BOSS！{skillText}\n发送【领取困难副本】领取奖励");
    }

    public async Task<(bool Ok, string Reply)> ClaimHardDungeonAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PendingHardDungeonId is null) return (false, "没有待领取的困难副本奖励");
        var d = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == p.PendingHardDungeonId);
        if (d is null) return (false, "副本数据异常");
        p.Cultivation += d.Rewards.GetValueOrDefault("cultivation");
        p.SpiritStones += d.Rewards.GetValueOrDefault("spiritStones");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var (k, v) in d.Rewards)
        {
            if (k is "cultivation" or "spiritStones") continue;
            if (v > 0) InventoryHelper.Add(inv, k, (int)v);
        }
        InventoryHelper.Save(p, inv);
        p.PendingHardDungeonId = null;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🎁领取困难副本【{d.Name}】奖励");
    }

    private static string WeekKey() =>
        $"{DateTime.UtcNow:yyyy}-W{System.Globalization.ISOWeek.GetWeekOfYear(DateTime.UtcNow):D2}";

    private void ResetWeek(Infrastructure.Data.Entities.PlayerEntity p)
    {
        var state = LoadWeekly(p);
        if (state.Week != WeekKey())
        {
            state.Week = WeekKey();
            state.RunsUsed = 0;
            SaveWeekly(p, state);
        }
    }

    private static WeeklyState LoadWeekly(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.HardDungeonJson)) return new WeeklyState();
        try { return JsonSerializer.Deserialize<WeeklyState>(p.HardDungeonJson, JsonOpts) ?? new(); }
        catch { return new WeeklyState(); }
    }

    private static void SaveWeekly(Infrastructure.Data.Entities.PlayerEntity p, WeeklyState s) =>
        p.HardDungeonJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class WeeklyState
    {
        public string Week { get; set; } = "";
        public int RunsUsed { get; set; }
    }
}
