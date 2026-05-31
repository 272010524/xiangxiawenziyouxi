using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Dungeons;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Dungeons;

public sealed class DungeonService(
    XiuxianDbContext db,
    GameConfigStore config,
    IDailyService daily,
    IRunRingService runRing,
    IRealtimeCombatService combat,
    IBattlefieldActivityGuard battlefieldGuard) : IDungeonService
{
    private const int PageSize = 3;
    private const int RewardClaimSeconds = 300;

    public async Task<string> ListDungeonsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        ResetDailyIfNeeded(p);
        await db.SaveChangesAsync(cancellationToken);
        return await ListDungeonsAsync(wxId, 1, cancellationToken);
    }

    public async Task<string> ListDungeonsAsync(string wxId, int page, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        ResetDailyIfNeeded(p);
        await db.SaveChangesAsync(cancellationToken);

        var flags = PlayerFlagsHelper.Load(p);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var totalPages = Math.Max(1, (int)Math.Ceiling(config.Dungeons.Dungeons.Count / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var lines = config.Dungeons.Dungeons
            .OrderBy(x => x.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(d =>
            {
                var cleared = flags.DungeonClears.ContainsKey(d.Id.ToString()) ? "✅" : d.Completed ? "✅" : "未完成";
                var drop = string.IsNullOrWhiteSpace(d.DropText) ? "无" : d.DropText;
                return $"""
                    {d.Id}.{d.Name}  {cleared}
                    开启条件：{d.MinLevel}级
                    掉落：{drop}
                    战力需求：{d.BossPower}战力
                    扫荡需求战力：{SweepPower(d)}
                    """;
            });

        var nextLine = page < totalPages ? $"【副本#{page + 1}】进行翻页" : "";
        return $"""
            ====🧙副本🧙====
            剩余领取奖励次数：{Math.Max(0, config.Dungeons.DailyLimit - p.DungeonRunsToday)}
            剩余速通令：{InventoryHelper.Get(inv, "speed_token")}

            {string.Join("\n\n", lines)}
            ======================
            {nextLine}
            【创建队伍#编号】准备开启对应编号副本
            【扫荡副本#编号】已通关副本并达到扫荡战力要求可以直接领取
            ❗挑战比自身境界高的boss会产生等级碾压
            ❗战力不足无法组队进入副本
            """;
    }

    public async Task<(bool Ok, string Reply)> PrepareDungeonPartyAsync(
        string wxId,
        int dungeonId,
        CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        var (blocked, blockMsg) = battlefieldGuard.TryBlockCombatActivity(wxId);
        if (blocked) return (false, blockMsg);
        ResetDailyIfNeeded(p);
        if (p.PartyId is not null)
            return (false, "@你\n❌创建失败\n❌你已经拥有副本队伍");
        var d = FindDungeon(dungeonId);
        if (d is null) return (false, "副本不存在。");

        var check = ValidatePlayerForDungeon(p, d, requireDailyCount: false);
        if (!check.Ok) return (false, $"❌创建失败，{check.Reply}");

        var party = new PartyEntity
        {
            LeaderWxId = wxId,
            Purpose = $"dungeon:{d.Id}",
            CreatedAt = DateTimeOffset.UtcNow
        };
        TeamHelper.SaveMembers(party, [wxId]);
        db.Parties.Add(party);
        await db.SaveChangesAsync(cancellationToken);

        p.PartyId = party.Id;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var inv = InventoryHelper.Parse(p.InventoryJson);
        return (true, $"""
            🆗队伍创建成功
            📜当前副本令牌：{InventoryHelper.Get(inv, config.Dungeons.TokenItem)}个
            🆓进入副本【{d.Name}】需要消费{TokenCost(d)}个副本令牌
            🚙已开启组队状态

            【进入副本】开始副本
            【@xxx 邀请组队】@邀请的玩家
            【我的队伍】查看组队状态
            """);
    }

    public async Task<(bool Ok, string Reply)> EnterDungeonAsync(
        string wxId,
        int dungeonId,
        CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        ResetDailyIfNeeded(p);
        var d = FindDungeon(dungeonId);
        if (d is null) return (false, "副本不存在。");
        var check = ValidatePlayerForDungeon(p, d, requireDailyCount: true);
        if (!check.Ok) return (false, check.Reply);

        ConsumeTokens(p, d);
        MarkPendingReward(p, d.Id);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, BuildSoloClearReply(d));
    }

    public async Task<(bool Ok, string Reply)> EnterPreparedDungeonAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var leader = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (leader is null) return (false, "请先【注册】。");
        if (leader.PartyId is null) return (false, "请先【创建队伍#编号】。");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == leader.PartyId, cancellationToken);
        if (party is null) return (false, "队伍不存在。");
        if (party.LeaderWxId != wxId) return (false, "队员无法主动进入副本。");
        if (!TryGetDungeonId(party, "dungeon", out var dungeonId)) return (false, "当前队伍不是副本队伍。");
        var d = FindDungeon(dungeonId);
        if (d is null) return (false, "副本数据异常。");

        foreach (var member in await LoadHumanMembersAsync(party, cancellationToken))
        {
            ResetDailyIfNeeded(member);
            var check = ValidatePlayerForDungeon(member, d, requireDailyCount: true);
            if (!check.Ok) return (false, $"@{member.NickName ?? member.Id.ToString()}\n{check.Reply}");
        }

        foreach (var member in await LoadHumanMembersAsync(party, cancellationToken))
            ConsumeTokens(member, d);
        party.Purpose = $"dungeon_entry:{d.Id}";
        await db.SaveChangesAsync(cancellationToken);

        var bossName = BossName(d);
        var bossPower = ScaledBossPower(d, TeamHelper.ParseMembers(party).Count);
        return (true, $"""
            🚶🏻‍♂副本入口
            🗺看着倭寇敬仰的神邸高傲的站在神宫之端，彷佛听到了无数先烈的不甘怒吼！
            ====================
            👹BOSS：{bossName}
            👏战斗力：{bossPower}
            ====================
            【队伍状态】查看血量
            【开始挑战】队长开启战斗
            副本剩余时间：30分钟
            """);
    }

    public async Task<(bool Ok, string Reply)> StartPreparedDungeonChallengeAsync(
        string wxId,
        CancellationToken cancellationToken = default)
    {
        var leader = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (leader is null) return (false, "请先【注册】。");
        if (leader.PartyId is null) return (false, "请先【创建队伍#编号】。");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == leader.PartyId, cancellationToken);
        if (party is null) return (false, "队伍不存在。");
        if (party.LeaderWxId != wxId) return (false, "仅队长可开启战斗。");
        if (!TryGetDungeonId(party, "dungeon_entry", out var dungeonId)) return (false, "请先【进入副本】。");
        var d = FindDungeon(dungeonId);
        if (d is null) return (false, "副本数据异常。");

        var members = await LoadHumanMembersAsync(party, cancellationToken);
        var teamPower = members.Sum(m => AttributeCalculator.ToSnapshot(m, config.GetExpToNext(m.Level), config).CombatPower);
        var needPower = ScaledBossPower(d, members.Count);
        if (teamPower >= needPower)
            return await combat.StartDungeonFightAsync(wxId, party.Id, d.Id, cancellationToken);
        if (teamPower < needPower) return (false, $"❌队伍战力不足 {teamPower}/{needPower}");

        foreach (var member in members)
            MarkPendingReward(member, d.Id);
        party.Purpose = $"dungeon_done:{d.Id}";
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            🚶🏻‍♂来到了首领区域
            这是一个开阔的战场，仿佛预示着即将到来的决战
            ================
            👹{BossName(d)}
            {SkillLine(d)}
            🧚‍♂等级：{d.MinLevel + 20}
            🩸生命：{needPower}
            🗡攻击：{Math.Max(100, d.BossPower / 7)}
            🛡防御：{Math.Max(80, d.BossPower / 12)}
            🎯命中：{d.MinLevel * 12}
            💨闪避：{d.MinLevel * 12}
            💢暴击：{d.MinLevel * 12}
            🗿韧性：{d.MinLevel * 12}
            ================
            成功击败了{BossName(d)}，荣耀满载而归！
            ====================
            恭喜顺利通关，通关时间：{Random.Shared.Next(3, 8)}分{Random.Shared.Next(10, 59)}秒
            【领取副本】获取副本奖励
            【退出队伍】放弃领取奖励直接退出
            5分钟后自动退出副本
            """);
    }

    public async Task<(bool Ok, string Reply)> SweepDungeonAsync(
        string wxId,
        int dungeonId,
        CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        ResetDailyIfNeeded(p);
        var d = FindDungeon(dungeonId);
        if (d is null) return (false, "副本不存在。");
        if (p.DungeonRunsToday >= config.Dungeons.DailyLimit)
            return (false, "❌今日副本次数不足，无法完成扫荡");
        var flags = PlayerFlagsHelper.Load(p);
        if (!flags.DungeonClears.ContainsKey(d.Id.ToString())) return (false, "❌尚未通关该副本，无法扫荡。");
        var power = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        if (power < SweepPower(d))
            return (false, $"❌战力不足，扫荡副本{d.Id}需要{SweepPower(d)}战力");
        var check = ValidateToken(p, d);
        if (!check.Ok) return (false, check.Reply);

        ConsumeTokens(p, d);
        var reply = GrantReward(p, d);
        p.DungeonRunsToday++;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "dungeon", 1, cancellationToken);
        await runRing.RecordDungeonClearAsync(wxId, cancellationToken);
        return (true, reply);
    }

    public async Task<(bool Ok, string Reply)> ClaimDungeonAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        ResetDailyIfNeeded(p);
        if (p.PendingDungeonId is null) return (false, "没有待领取的副本奖励");
        if (p.DungeonRunsToday >= config.Dungeons.DailyLimit)
            return (false, "❌今日副本次数不足，无法完成领取");
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.PendingDungeonRewardAtUnix > 0 &&
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() - flags.PendingDungeonRewardAtUnix > RewardClaimSeconds)
        {
            p.PendingDungeonId = null;
            flags.PendingDungeonRewardAtUnix = 0;
            PlayerFlagsHelper.Save(p, flags);
            await db.SaveChangesAsync(cancellationToken);
            return (false, "❌副本奖励领取超时，队伍已自动退出。");
        }

        var d = FindDungeon(p.PendingDungeonId.Value);
        if (d is null) return (false, "副本数据异常");
        var reply = GrantReward(p, d);
        p.PendingDungeonId = null;
        p.DungeonRunsToday++;
        flags.PendingDungeonRewardAtUnix = 0;
        flags.DungeonClears[d.Id.ToString()] = Math.Max(1, flags.DungeonClears.GetValueOrDefault(d.Id.ToString()) + 1);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "dungeon", 1, cancellationToken);
        await runRing.RecordDungeonClearAsync(wxId, cancellationToken);
        return (true, reply);
    }

    private (bool Ok, string Reply) ValidatePlayerForDungeon(PlayerEntity p, DungeonDef d, bool requireDailyCount)
    {
        if (requireDailyCount && p.DungeonRunsToday >= config.Dungeons.DailyLimit)
            return (false, "❌今日副本次数不足，无法进入副本");
        if (p.Level < d.MinLevel) return (false, $"进入【{d.Name}】需要{d.MinLevel}级");
        var power = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        if (power < d.BossPower) return (false, $"进入【{d.Name}】需要{d.BossPower}战力");
        return ValidateToken(p, d);
    }

    private (bool Ok, string Reply) ValidateToken(PlayerEntity p, DungeonDef d)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var cost = TokenCost(d);
        if (InventoryHelper.Get(inv, config.Dungeons.TokenItem) < cost)
            return (false, $"📜副本令牌不足,进入【{d.Name}】需要{cost}个副本令牌");
        return (true, "");
    }

    private void ConsumeTokens(PlayerEntity p, DungeonDef d)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var cost = TokenCost(d);
        inv[config.Dungeons.TokenItem] = Math.Max(0, InventoryHelper.Get(inv, config.Dungeons.TokenItem) - cost);
        if (inv[config.Dungeons.TokenItem] <= 0) inv.Remove(config.Dungeons.TokenItem);
        InventoryHelper.Save(p, inv);
    }

    private void MarkPendingReward(PlayerEntity p, int dungeonId)
    {
        p.PendingDungeonId = dungeonId;
        var flags = PlayerFlagsHelper.Load(p);
        flags.PendingDungeonRewardAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        PlayerFlagsHelper.Save(p, flags);
    }

    private string GrantReward(PlayerEntity p, DungeonDef d)
    {
        var baseCult = d.Rewards.GetValueOrDefault("cultivation");
        var baseInsight = d.Rewards.GetValueOrDefault("insight");
        var cult = baseCult + (long)(p.Level * 200);
        var insight = baseInsight + (long)(p.Level * 1000);
        var stones = d.Rewards.GetValueOrDefault("spiritStones");
        p.Cultivation += cult;
        p.Insight += insight;
        p.SpiritStones += stones;

        var inv = InventoryHelper.Parse(p.InventoryJson);
        var granted = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in d.Rewards)
        {
            if (k is "cultivation" or "insight" or "spiritStones") continue;
            if (v > 0)
            {
                InventoryHelper.Add(inv, k, (int)v);
                granted[k] = granted.GetValueOrDefault(k) + (int)v;
            }
        }
        AddDefaultDungeonBundle(inv, granted);
        AddRandomDungeonDrops(inv, d, granted);
        InventoryHelper.Save(p, inv);

        var itemLines = granted
            .Where(x => x.Value > 0)
            .Select(x => $"🎁{config.GetItemName(x.Key)}×{x.Value}")
            .ToList();
        return $"""
            🎉获得{d.Name}通关奖励
            🥗修为增加{cult}
            🧘‍♂感悟增加{insight}
            -----获得物品----
            🧼灵石×{stones}
            {string.Join("\n", itemLines)}
            """;
    }

    private static string RollHighTierFuling()
    {
        var roll = Random.Shared.NextDouble();
        if (roll < 0.50) return "bajie_fuling";
        if (roll < 0.90) return "jiujie_fuling";
        return "shijie_fuling";
    }

    private static void AddGrant(Dictionary<string, int> inv, Dictionary<string, int> granted, string key, int count)
    {
        if (count <= 0) return;
        InventoryHelper.Add(inv, key, count);
        granted[key] = granted.GetValueOrDefault(key) + count;
    }

    private static void AddDefaultDungeonBundle(Dictionary<string, int> inv, Dictionary<string, int> granted)
    {
        AddGrant(inv, granted, "skill_book", 3);
        AddGrant(inv, granted, "xinfa_canjuan", 3);
        AddGrant(inv, granted, RollHighTierFuling(), 1);

        var lifeBooks = new[] { "alchemy_book", "forge_book", "herb_book", "mining_book" }
            .OrderBy(_ => Random.Shared.Next())
            .Take(3);
        foreach (var key in lifeBooks)
            AddGrant(inv, granted, key, 1);
    }

    private void AddRandomDungeonDrops(Dictionary<string, int> inv, DungeonDef d, Dictionary<string, int> granted)
    {
        if (Random.Shared.NextDouble() < 0.10) AddGrant(inv, granted, "xianhua", 1);
        if (Random.Shared.NextDouble() < 0.20) AddGrant(inv, granted, "chest_low", 1);
        if (d.Id >= 8 && Random.Shared.NextDouble() < 0.15) AddGrant(inv, granted, "chest_mid", 1);
        if (d.Id >= 10 && Random.Shared.NextDouble() < 0.10) AddGrant(inv, granted, "chest_high", 1);
        if (d.Id >= 11 && Random.Shared.NextDouble() < 0.10) AddGrant(inv, granted, "heart_scroll", 1);
    }

    private string BuildSoloClearReply(DungeonDef d) =>
        $"""
        ⚔挑战【{d.Name}】成功！
        👹击败最终BOSS【{BossName(d)}】
        发送【领取副本】领取奖励
        """;

    private async Task<List<PlayerEntity>> LoadHumanMembersAsync(PartyEntity party, CancellationToken ct)
    {
        var members = new List<PlayerEntity>();
        foreach (var wx in TeamHelper.ParseMembers(party).Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
        {
            var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (p is not null) members.Add(p);
        }
        return members;
    }

    private DungeonDef? FindDungeon(int dungeonId) =>
        config.Dungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);

    private static bool TryGetDungeonId(PartyEntity party, string prefix, out int dungeonId)
    {
        dungeonId = 0;
        var parts = party.Purpose.Split(':', 2);
        return parts.Length == 2 &&
               string.Equals(parts[0], prefix, StringComparison.OrdinalIgnoreCase) &&
               int.TryParse(parts[1], out dungeonId);
    }

    private static int TokenCost(DungeonDef d) =>
        d.TokenCost > 0 ? d.TokenCost : d.Id >= 11 ? 4 : d.Id >= 9 ? 2 : 1;

    private static long SweepPower(DungeonDef d) =>
        d.SweepPower > 0 ? d.SweepPower : (long)(d.BossPower * 1.25);

    private static string BossName(DungeonDef d) =>
        string.IsNullOrWhiteSpace(d.BossName) ? d.Name : d.BossName;

    private static long ScaledBossPower(DungeonDef d, int memberCount)
    {
        var power = (long)(d.BossPower * Math.Max(1.0, d.SkillPowerBonus));
        for (var i = 2; i <= Math.Max(1, memberCount); i++)
            power = (long)(power * 1.15);
        return power;
    }

    private static string SkillLine(DungeonDef d) =>
        d.Skills.Count == 0 ? "" : $"🌀技能：{string.Join("、", d.Skills)}";

    private void ResetDailyIfNeeded(PlayerEntity p)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (p.DungeonDailyDate != today)
        {
            p.DungeonDailyDate = today;
            p.DungeonRunsToday = 0;
        }
    }
}
