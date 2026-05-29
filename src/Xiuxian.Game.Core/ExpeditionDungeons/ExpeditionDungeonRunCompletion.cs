using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.ExpeditionDungeons;

/// <summary>征伐副本通关：按人发放修为/感悟/灵石与随机物品，并生成战报。</summary>
internal static class ExpeditionDungeonRunCompletion
{
    private const int AutoExitMinutes = 5;

    internal static async Task<string> CompleteVictoryAsync(
        XiuxianDbContext db,
        GameConfigStore config,
        CombatSession session,
        PlayerEntity leader,
        CancellationToken ct)
    {
        var hard = string.Equals(session.Flow, ExpeditionDungeonFlows.Hard, StringComparison.Ordinal);
        var dungeonId = session.FlowDungeonId ?? 0;
        var dungeon = ResolveDungeon(config, dungeonId, hard);
        if (dungeon is null) return "🏆击败BOSS！（副本配置异常，请联系管理员）";

        var party = session.PartyId is long pid
            ? await db.Parties.FirstOrDefaultAsync(x => x.Id == pid, ct)
            : null;
        var members = await LoadMembersAsync(db, session, ct);
        if (members.Count == 0) return "🏆击败BOSS！";

        var state = ExpeditionDungeonStateHelper.Load(leader);
        ExpeditionDungeonStateHelper.EnsureWeekly(state);
        var tier = ExpeditionDungeonStateHelper.GetTier(state, hard);
        var prog = ExpeditionDungeonStateHelper.GetProgress(tier, dungeonId);
        var runNumber = prog.RunsThisWeek + 1;
        var hellBossCount = ExpeditionDungeonRewardCatalog.ResolveHellBossCount(dungeonId, runNumber);
        var isUltimate = dungeonId == 2 || hard;

        var startedAt = session.ExpeditionFightStartedAt ?? DateTimeOffset.UtcNow;
        var clearSpan = DateTimeOffset.UtcNow - startedAt;

        prog.RunsThisWeek++;
        prog.CooldownUntilUnix = DateTimeOffset.UtcNow
            .AddMinutes(config.ExpeditionDungeons.EntryCooldownMinutes).ToUnixTimeSeconds();
        tier.Active = null;
        tier.LastVictoryAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        ExpeditionDungeonStateHelper.Save(leader, state);

        var blocks = new List<string>();
        foreach (var member in members)
        {
            var roll = RollMemberRewards(member, dungeon, isUltimate, hellBossCount);
            ApplyRewards(member, roll);
            member.UpdatedAt = DateTimeOffset.UtcNow;
            blocks.Add(FormatMemberBlock(member, dungeon, roll, config));
        }

        if (party is not null)
            party.Purpose = ExpeditionDungeonFlows.PartyPurpose(hard, dungeonId);

        leader.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var footer = BuildFooter(clearSpan, dungeon.DisplayShortName);
        return string.Join("\n", blocks) + "\n" + footer;
    }

    private static MemberRewardRoll RollMemberRewards(
        PlayerEntity member,
        ExpeditionDungeonDef dungeon,
        bool isUltimate,
        int hellBossCount)
    {
        var baseTier = ExpeditionDungeonRewardCatalog.GetBase(dungeon.Id);
        var levelExtra = member.Level > ExpeditionDungeonRewardCatalog.LevelBonusFromLevel
            ? (member.Level - ExpeditionDungeonRewardCatalog.LevelBonusFromLevel)
              * ExpeditionDungeonRewardCatalog.LevelBonusPerLevel
            : 0L;

        var scale = hellBossCount;
        var variance = 0.95 + Random.Shared.NextDouble() * 0.15;

        long Scale(long v)
        {
            var x = (long)((v + levelExtra) * variance) * scale;
            if (isUltimate) x = (long)(x * ExpeditionDungeonRewardCatalog.UltimateBossMultiplier);
            return Math.Max(1, x);
        }

        var stones = Scale(baseTier.Stones);
        var cult = Scale(baseTier.Cultivation);
        var insight = Scale(baseTier.Insight);

        var fixedPool = dungeon.Id == 1
            ? ExpeditionDungeonRewardCatalog.EastFixedConsumables
            : ExpeditionDungeonRewardCatalog.TwilightFixedConsumables;
        var randomPool = dungeon.Id == 1
            ? ExpeditionDungeonRewardCatalog.EastRandomPool
            : ExpeditionDungeonRewardCatalog.TwilightRandomPool;

        var items = new List<(string Key, int Qty)>();
        foreach (var key in fixedPool)
            items.Add((key, 1));

        var extraKinds = Random.Shared.Next(1, 5);
        for (var i = 0; i < extraKinds; i++)
        {
            var key = randomPool[Random.Shared.Next(randomPool.Length)];
            var qty = Random.Shared.Next(1, 3);
            var existing = items.FindIndex(x => x.Key == key);
            if (existing >= 0)
                items[existing] = (key, items[existing].Qty + qty);
            else
                items.Add((key, qty));
        }

        return new MemberRewardRoll(stones, cult, insight, items);
    }

    private static void ApplyRewards(PlayerEntity member, MemberRewardRoll roll)
    {
        member.Cultivation += roll.Cultivation;
        member.Insight += roll.Insight;
        member.SpiritStones += roll.Stones;
        var inv = InventoryHelper.Parse(member.InventoryJson);
        foreach (var (key, qty) in roll.Items)
            InventoryHelper.Add(inv, key, qty);
        InventoryHelper.Save(member, inv);
    }

    private static string FormatMemberBlock(
        PlayerEntity member,
        ExpeditionDungeonDef dungeon,
        MemberRewardRoll roll,
        GameConfigStore config)
    {
        var name = member.NickName ?? member.WxId;
        var itemLine = string.Join("，", roll.Items.Select(i =>
            $"{config.GetItemName(i.Key)}×{i.Qty}"));
        return $"""
            【{name}】
            🎉获得{dungeon.DisplayShortName}-BOSS挑战成功奖励
            🥗修为增加{roll.Cultivation}
            🧘‍♂感悟增加{roll.Insight}
            -----获得物品----
            🧼灵石×{roll.Stones}
            🎁{itemLine}
            """;
    }

    private static string BuildFooter(TimeSpan clearSpan, string shortName)
    {
        var min = Math.Max(0, (int)clearSpan.TotalMinutes);
        var sec = Math.Max(0, clearSpan.Seconds);
        return $"""
            ---------------------
            恭喜顺利通关【{shortName}】，通关时间：{min}分{sec}秒
            【继续挑战】进入下个BOSS回合战（需队长【进入征伐副本#编号】，消耗灵晶）
            【解散队伍】放弃挑战直接退出
            {AutoExitMinutes}分钟后自动退出副本
            """;
    }

    private static ExpeditionDungeonDef? ResolveDungeon(GameConfigStore config, int id, bool hard)
    {
        var list = hard ? config.ExpeditionDungeons.HardDungeons : config.ExpeditionDungeons.Dungeons;
        var src = list.FirstOrDefault(x => x.Id == id);
        return src is null ? null : ExpeditionDungeonDefaults.Enrich(ExpeditionDungeonDefaults.Clone(src), hard);
    }

    private static async Task<List<PlayerEntity>> LoadMembersAsync(
        XiuxianDbContext db,
        CombatSession session,
        CancellationToken ct)
    {
        var wxIds = session.ParticipantWxIds.Count > 0
            ? session.ParticipantWxIds
            : session.Team.Keys.ToList();
        var list = new List<PlayerEntity>();
        foreach (var wx in wxIds.Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
        {
            var m = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (m is not null) list.Add(m);
        }
        return list;
    }

    private sealed record MemberRewardRoll(
        long Stones,
        long Cultivation,
        long Insight,
        List<(string Key, int Qty)> Items);
}
