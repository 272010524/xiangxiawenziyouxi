using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Expedition;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Expedition;

public sealed class ExpeditionService(
    XiuxianDbContext db,
    GameConfigStore config,
    Xiuxian.Game.Abstractions.Combat.IRealtimeCombatService combat) : IExpeditionService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowExpeditionAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = Load(p);
        ResetWeek(state);
        var lines = config.Expedition.Campaigns.Select(c =>
        {
            var used = state.WeeklyRuns.GetValueOrDefault(c.Key);
            return $"【{c.Name}】战力≥{c.MinCombatPower} 本周{used}/{config.Expedition.WeeklyRunsPerCampaign}次";
        }).ToList();
        lines.Add($"征伐令额外次数：{state.TokenBonusRemaining}（【使用征伐令】）");
        var active = state.ActiveCampaign is null
            ? "无进行中的征伐"
            : $"进行中：{state.ActiveCampaign} 第{state.BossIndex + 1}/{config.Expedition.BossesPerRun}关 状态{state.HpPercent}%";
        var partyHint = p.PartyId is null ? "未组队" : $"已组队 ID{p.PartyId}";
        return $"""
            =====🧙征伐🧙=====
            {string.Join("\n", lines)}
            状态：{active}
            队伍：{partyHint}（详情【征伐队伍】）
            =================
            【创建队伍】【征伐队伍】【东征】【诸神黄昏】
            【征伐挑战】【领取征伐】【使用征伐令】
            """;
    }

    public async Task<string> ShowExpeditionPartyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.PartyId is null) return "未组队。【创建队伍】【邀请组队#UID】";
        var party = await db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return "队伍数据异常";
        var state = Load(p);
        var members = TeamHelper.ParseMembers(party);
        var lines = new List<string>();
        foreach (var m in members)
        {
            var pl = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == m, cancellationToken);
            var power = pl is null ? 0 : AttributeCalculator.ToSnapshot(pl, config.GetExpToNext(pl.Level), config).CombatPower;
            var role = m == party.LeaderWxId ? "👑队长" : "队员";
            lines.Add($"{role} {pl?.NickName ?? m} UID{pl?.Id} 战力{power}");
        }
        var teamPower = await TeamHelper.GetTeamCombatPowerAsync(db, config, party, cancellationToken);
        var purpose = party.Purpose switch
        {
            "expedition" => "征伐中",
            "hard_dungeon" => "困难副本",
            _ => "空闲"
        };
        var expStatus = state.ActiveCampaign is null
            ? "无征伐"
            : $"{state.ActiveCampaign} 第{state.BossIndex + 1}关 状态{state.HpPercent}%";
        return $"""
            =====🧙征伐队伍🧙=====
            队伍ID：{party.Id}  {members.Count}人  用途：{purpose}
            组队战力：{teamPower}（征伐取个人与组队较高者）
            征伐进度：{expStatus}
            {string.Join("\n", lines)}
            =================
            队长可【东征】【诸神黄昏】【征伐挑战】
            """;
    }

    public async Task<(bool Ok, string Reply)> StartCampaignAsync(string wxId, string campaignKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is not null)
        {
            var currentParty = await db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
            if (currentParty is not null && TeamHelper.ParseMembers(currentParty).Count > 3)
                return (false, "征伐副本最多3人组队");
        }
        var camp = config.Expedition.Campaigns.FirstOrDefault(c =>
            c.Key.Equals(campaignKey, StringComparison.OrdinalIgnoreCase) ||
            c.Name == campaignKey);
        if (camp is null) return (false, "征伐不存在，可用：东征、诸神黄昏");
        var state = Load(p);
        ResetWeek(state);
        if (state.ActiveCampaign is not null) return (false, "已有进行中的征伐，请先完成或放弃（通关领取）");
        var used = state.WeeklyRuns.GetValueOrDefault(camp.Key);
        if (used >= config.Expedition.WeeklyRunsPerCampaign)
        {
            if (state.TokenBonusRemaining <= 0)
                return (false, $"本周【{camp.Name}】次数已用完，可使用【使用征伐令】");
            state.TokenBonusRemaining--;
        }
        var power = await GetEffectivePowerAsync(p, cancellationToken);
        if (power < camp.MinCombatPower)
            return (false, $"战力不足 {power}/{camp.MinCombatPower}");
        state.ActiveCampaign = camp.Key;
        state.BossIndex = 0;
        state.HpPercent = 100;
        state.PendingClaim = false;
        Save(p, state);
        if (p.PartyId is not null)
        {
            var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
            if (party is not null) party.Purpose = "expedition";
        }
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var boss = GetBoss(camp, 0);
        var teamNote = p.PartyId is null ? "" : "\n已标记队伍为征伐模式，详见【征伐队伍】";
        var skillText = boss.Skills.Count > 0 ? $" 技能:{string.Join("/", boss.Skills)}" : "";
        var domainText = string.IsNullOrWhiteSpace(boss.Domain) ? "" : $" 领域:{boss.Domain}";
        return (true, $"⚔开启【{camp.Name}】！首个BOSS【{boss.Name}】战力{BossPower(boss)}{domainText}{skillText}{teamNote}");
    }

    public async Task<(bool Ok, string Reply)> FightBossAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        if (state.ActiveCampaign is null) return (false, "未开启征伐");
        var rt = await combat.ConsumeBattleResultAsync(wxId, cancellationToken);
        if (rt is { Flow: "expedition" })
        {
            if (!rt.Win)
            {
                state.ActiveCampaign = null;
                Save(p, state);
                await db.SaveChangesAsync(cancellationToken);
                return (false, "☠征伐挑战失败，本次征伐已结束");
            }

            state.BossIndex++;
            var activeCamp = config.Expedition.Campaigns.First(c => c.Key == state.ActiveCampaign);
            if (state.BossIndex >= activeCamp.Bosses.Count)
            {
                state.PendingClaim = true;
                state.WeeklyRuns[state.ActiveCampaign] = state.WeeklyRuns.GetValueOrDefault(state.ActiveCampaign) + 1;
                Save(p, state);
                await db.SaveChangesAsync(cancellationToken);
                return (true, "🏆征伐全部通关，发送【领取征伐】领取奖励");
            }

            Save(p, state);
            await db.SaveChangesAsync(cancellationToken);
            var next = GetBoss(activeCamp, state.BossIndex);
            return (true, $"✅已击败上一关BOSS，全体状态恢复100%\n【继续挑战】下一关：{next.Name}");
        }

        var camp = config.Expedition.Campaigns.FirstOrDefault(c => c.Key == state.ActiveCampaign);
        if (camp is null) return (false, "征伐数据异常");
        if (state.BossIndex >= camp.Bosses.Count)
            return (false, "已通关，请【领取征伐】");
        return await combat.StartExpeditionFightAsync(wxId, state.ActiveCampaign, state.BossIndex, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> ContinueFightAsync(string wxId, CancellationToken cancellationToken = default) =>
        await FightBossAsync(wxId, cancellationToken);

    public async Task<(bool Ok, string Reply)> ClaimExpeditionAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = Load(p);
        if (!state.PendingClaim || state.ActiveCampaign is null) return (false, "无可领取的征伐奖励");
        var camp = config.Expedition.Campaigns.First(c => c.Key == state.ActiveCampaign);
        var bonus = state.ClaimBonusPercent;
        var mul = 1.0 + bonus / 100.0;
        var cult = (long)(camp.RewardCultivation * mul);
        var stones = (long)(camp.RewardStones * mul);
        p.Cultivation += cult;
        p.SpiritStones += stones;
        state.ActiveCampaign = null;
        state.PendingClaim = false;
        state.BossIndex = 0;
        state.ClaimBonusPercent = 0;
        Save(p, state);
        if (p.PartyId is not null)
        {
            var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
            if (party is not null && party.LeaderWxId == wxId) party.Purpose = "general";
        }
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var bonusText = bonus > 0 ? $"（征伐令+{bonus}%）" : "";
        return (true, $"🎁【{camp.Name}】奖励：修为+{cult} 灵石+{stones}{bonusText}");
    }

    public async Task<(bool Ok, string Reply)> UseExpeditionTokenAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var tokenKey = config.Expedition.TokenItem;
        if (InventoryHelper.Get(inv, tokenKey) < 1)
            return (false, $"需要{config.GetItemName(tokenKey)}×1");
        inv[tokenKey] = InventoryHelper.Get(inv, tokenKey) - 1;
        if (inv[tokenKey] <= 0) inv.Remove(tokenKey);
        InventoryHelper.Save(p, inv);
        var state = Load(p);
        if (state.PendingClaim && state.ActiveCampaign is not null)
        {
            state.ClaimBonusPercent = config.Expedition.TokenRewardBonusPercent;
            Save(p, state);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return (true, $"📜征伐令生效：领取奖励+{state.ClaimBonusPercent}%");
        }
        if (state.ActiveCampaign is not null)
        {
            state.HpPercent = Math.Min(100, state.HpPercent + 30);
            Save(p, state);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return (true, $"📜征伐中恢复状态至 {state.HpPercent}%");
        }
        state.TokenBonusRemaining += config.Expedition.TokenExtraWeeklyRun;
        Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📜获得额外征伐次数，当前储备 {state.TokenBonusRemaining} 次");
    }

    private static ExpeditionBoss GetBoss(ExpeditionCampaign camp, int index) =>
        camp.Bosses[Math.Min(index, camp.Bosses.Count - 1)];

    private static long BossPower(ExpeditionBoss boss) =>
        (long)(boss.Power * Math.Max(1.0, boss.SkillPowerBonus));

    private static string WeekKey() =>
        $"{DateTime.UtcNow:yyyy}-W{System.Globalization.ISOWeek.GetWeekOfYear(DateTime.UtcNow):D2}";

    private void ResetWeek(ExpeditionState state)
    {
        var wk = WeekKey();
        if (state.Week != wk)
        {
            state.Week = wk;
            state.WeeklyRuns.Clear();
        }
    }

    private async Task<long> GetEffectivePowerAsync(Infrastructure.Data.Entities.PlayerEntity p, CancellationToken ct)
    {
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        if (p.PartyId is null) return snap.CombatPower;
        var party = await db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.PartyId, ct);
        if (party is null) return snap.CombatPower;
        var team = await TeamHelper.GetTeamCombatPowerAsync(db, config, party, ct);
        return Math.Max(snap.CombatPower, team);
    }

    private static ExpeditionState Load(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.ExpeditionJson)) return new ExpeditionState();
        try { return JsonSerializer.Deserialize<ExpeditionState>(p.ExpeditionJson, JsonOpts) ?? new(); }
        catch { return new ExpeditionState(); }
    }

    private static void Save(Infrastructure.Data.Entities.PlayerEntity p, ExpeditionState s) =>
        p.ExpeditionJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class ExpeditionState
    {
        public string Week { get; set; } = "";
        public Dictionary<string, int> WeeklyRuns { get; set; } = new();
        public string? ActiveCampaign { get; set; }
        public int BossIndex { get; set; }
        public int HpPercent { get; set; } = 100;
        public bool PendingClaim { get; set; }
        public int TokenBonusRemaining { get; set; }
        public int ClaimBonusPercent { get; set; }
    }
}
