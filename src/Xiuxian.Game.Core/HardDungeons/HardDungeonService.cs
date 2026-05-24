using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.HardDungeons;

public sealed class HardDungeonService(XiuxianDbContext db, GameConfigStore config) : IHardDungeonService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ListHardDungeonsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        ResetWeek(p);
        long power = await GetDisplayPowerAsync(p, cancellationToken);
        var state = LoadState(p);
        var battle = state.Active is null
            ? "无进行中战斗"
            : $"⚔战斗中【{GetDungeonName(state.Active.DungeonId)}】第{state.Active.Round}/{config.HardDungeons.RoundsPerFight}回合 队伍{state.Active.TeamHpPercent}%";
        var lines = config.HardDungeons.Dungeons.Select(d =>
        {
            var eff = (long)(d.BossPower * d.SkillPowerBonus);
            var skills = d.Skills.Count > 0 ? $" 技能:{string.Join("/", d.Skills)}" : "";
            return $"{d.Id}.【{d.Name}】战力{eff} Lv.{d.MinLevel}{skills}";
        });
        return $"""
            =====🧙困难副本🧙=====
            本周：{state.RunsUsed}/{config.HardDungeons.WeeklyLimit}（需组队1-3人）
            战力：{power}  {battle}
            {string.Join("\n", lines)}
            【进入困难副本#编号】【困难副本挑战】【领取困难副本】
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
        var state = LoadState(p);
        if (state.Active is not null) return (false, "已有进行中的困难副本，请【困难副本挑战】");
        if (state.RunsUsed >= config.HardDungeons.WeeklyLimit)
            return (false, "本周困难副本次数已用完");
        var d = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (d is null) return (false, "副本不存在");
        if (p.Level < d.MinLevel) return (false, $"需要 Lv.{d.MinLevel}");
        var effectiveBoss = (long)(d.BossPower * d.SkillPowerBonus);
        var power = await TeamHelper.GetTeamCombatPowerAsync(db, config, party, cancellationToken);
        if (power < effectiveBoss) return (false, $"组队战力不足 {power}/{effectiveBoss}");
        party.Purpose = "hard_dungeon";
        state.Active = new ActiveBattle { DungeonId = dungeonId, Round = 0, TeamHpPercent = 100 };
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var skillText = d.Skills.Count > 0 ? $"\nBOSS技能：{string.Join("、", d.Skills)}" : "";
        return (true, $"⚔进入【{d.Name}】！共{config.HardDungeons.RoundsPerFight}回合，发送【困难副本挑战】推进{skillText}");
    }

    public async Task<(bool Ok, string Reply)> FightRoundAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "需组队");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null || party.LeaderWxId != wxId) return (false, "仅队长可推进回合");
        var state = LoadState(p);
        if (state.Active is null) return (false, "未进入困难副本");
        var d = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == state.Active.DungeonId);
        if (d is null) return (false, "副本数据异常");
        state.Active.Round++;
        var dmg = config.HardDungeons.BossDamagePerRound;
        state.Active.TeamHpPercent = Math.Max(0, state.Active.TeamHpPercent - dmg);
        var round = state.Active.Round;
        var maxRounds = config.HardDungeons.RoundsPerFight;
        if (state.Active.TeamHpPercent <= 0)
        {
            state.Active = null;
            party.Purpose = "general";
            SaveState(p, state);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return (false, $"💀第{round}回合队伍溃败！副本失败");
        }
        if (round < maxRounds)
        {
            SaveState(p, state);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return (true, $"⚔第{round}/{maxRounds}回合！BOSS反扑-{dmg}% 队伍剩余{state.Active.TeamHpPercent}%");
        }
        state.RunsUsed++;
        var dungeonId = state.Active.DungeonId;
        state.Active = null;
        SaveState(p, state);
        await GrantPendingRewardToPartyAsync(party, dungeonId, cancellationToken);
        party.Purpose = "general";
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🏆通关【{d.Name}】！队员可【领取困难副本】");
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

    private async Task GrantPendingRewardToPartyAsync(PartyEntity party, int dungeonId, CancellationToken ct)
    {
        foreach (var wx in TeamHelper.ParseMembers(party))
        {
            var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (member is null) continue;
            member.PendingHardDungeonId = dungeonId;
            member.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }

    private string GetDungeonName(int id) =>
        config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == id)?.Name ?? id.ToString();

    private async Task<long> GetDisplayPowerAsync(PlayerEntity p, CancellationToken ct)
    {
        if (p.PartyId is null)
            return AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        var party = await db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartyId, ct);
        return party is null ? 0 : await TeamHelper.GetTeamCombatPowerAsync(db, config, party, ct);
    }

    private static string WeekKey() =>
        $"{DateTime.UtcNow:yyyy}-W{System.Globalization.ISOWeek.GetWeekOfYear(DateTime.UtcNow):D2}";

    private void ResetWeek(PlayerEntity p)
    {
        var state = LoadState(p);
        if (state.Week != WeekKey())
        {
            state.Week = WeekKey();
            state.RunsUsed = 0;
            state.Active = null;
            SaveState(p, state);
        }
    }

    private static HardDungeonPlayerState LoadState(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.HardDungeonJson)) return new HardDungeonPlayerState();
        try
        {
            var state = JsonSerializer.Deserialize<HardDungeonPlayerState>(p.HardDungeonJson, JsonOpts);
            if (state is not null) return state;
            var legacy = JsonSerializer.Deserialize<LegacyWeekly>(p.HardDungeonJson, JsonOpts);
            if (legacy is not null)
                return new HardDungeonPlayerState { Week = legacy.Week, RunsUsed = legacy.RunsUsed };
        }
        catch { /* ignore */ }
        return new HardDungeonPlayerState();
    }

    private static void SaveState(PlayerEntity p, HardDungeonPlayerState s) =>
        p.HardDungeonJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class HardDungeonPlayerState
    {
        public string Week { get; set; } = "";
        public int RunsUsed { get; set; }
        public ActiveBattle? Active { get; set; }
    }

    private sealed class ActiveBattle
    {
        public int DungeonId { get; set; }
        public int Round { get; set; }
        public int TeamHpPercent { get; set; } = 100;
    }

    private sealed class LegacyWeekly
    {
        public string Week { get; set; } = "";
        public int RunsUsed { get; set; }
    }
}
