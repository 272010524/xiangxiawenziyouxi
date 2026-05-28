using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.HardDungeons;

public sealed class HardDungeonService(
    XiuxianDbContext db,
    GameConfigStore config,
    Xiuxian.Game.Abstractions.Combat.IRealtimeCombatService combat) : IHardDungeonService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private const int BossCountPerDungeon = 7;
    private const string DungeonTokenKey = "fubenlingpai";
    private const string RefineStoneKey = "xilian_shi";
    private const string XianJieFuKey = "xianjie_fu";
    private const string XianQiOriginKey = "fabao_origin";
    private const string CodexFragmentKey = "tiandao_fragment";
    private const string StarFragmentKey = "xingxiang_fragment";

    public async Task<string> ListHardDungeonsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = LoadState(p);
        EnsureWeeklyState(state);
        var activeText = state.Active is null
            ? "无"
            : $"【{GetDungeonName(state.Active.DungeonId)}】挑战中";

        var lines = new List<string>();
        foreach (var dungeon in config.HardDungeons.Dungeons.OrderBy(d => d.Id))
        {
            var progress = GetDungeonState(state, dungeon.Id);
            var progressPercent = ToPercent(progress.BossesPassed);
            var claimPercent = progress.Claimed ? 100 : 0;
            var finalBoss = dungeon.Bosses.LastOrDefault();
            var finalBossName = finalBoss?.Name ?? "未知";
            var finalBossPower = finalBoss?.Power ?? GetEntryPower(dungeon);
            var extra = dungeon.Id switch
            {
                3 => "\n💪体质：真龙体\n🌀领域：时空领域",
                4 => "\n💪体质：天魔圣体\n🌀领域：魔神降世",
                _ => ""
            };
            lines.Add($"""
                {dungeon.Id}.{dungeon.Name}
                进入条件：战力{GetEntryPower(dungeon)}
                👹守关BOSS：{finalBossName}
                👏战斗力：{finalBossPower}{extra}
                本周进度：{progressPercent}%
                领取进度：{claimPercent}%
                掉落物品:稀有物品及{dungeon.DropText}
                """);
        }

        return $"""
            =====🧙困难副本🧙=====
            本周剩余重置次数:{Math.Max(0, config.HardDungeons.ManualResetLimit - state.ManualResetsUsed)}
            当前战斗：{activeText}
            {string.Join("\n", lines)}
            ======================
            【领取困难副本#副本编号】根据完成进度值领取副本奖励
            【创建困难队伍#编号】准备开启对应编号副本
            【重置困难副本】重置所有副本进度
            ❗每个副本有7个boss,单次通过越多boss进度值越高,进入CD1小时,每次消耗5个副本令牌,退出不返还
            ❗每周一凌晨0:00重置所有副本进度,重置次数需要天机阁兑换,重置次数上限1次
            """;
    }

    public async Task<(bool Ok, string Reply)> CreateHardPartyAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var dungeon = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (dungeon is null) return (false, "困难副本编号不存在");

        PartyEntity party;
        if (p.PartyId is null)
        {
            party = new PartyEntity
            {
                LeaderWxId = wxId,
                Purpose = "hard_dungeon",
                CreatedAt = DateTimeOffset.UtcNow
            };
            TeamHelper.SaveMembers(party, [wxId]);
            db.Parties.Add(party);
            await db.SaveChangesAsync(cancellationToken);
            p.PartyId = party.Id;
        }
        else
        {
            party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken)
                ?? throw new InvalidOperationException("队伍数据异常");
            if (party.LeaderWxId != wxId) return (false, "仅队长可创建困难队伍");
        }

        party.Purpose = "hard_dungeon";
        var state = LoadState(p);
        EnsureWeeklyState(state);
        state.Active = new ActiveBattle { DungeonId = dungeonId, BossIndex = GetDungeonState(state, dungeonId).BossesPassed };
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"🛡已创建困难队伍，目标【{dungeon.Name}】\n队员到齐后发送【进入困难副本#{dungeonId}】");
    }

    public async Task<(bool Ok, string Reply)> EnterHardDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "困难副本需组队，请先【创建困难队伍#编号】");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "队伍无效");
        if (party.LeaderWxId != wxId) return (false, "仅队长可开启困难副本");
        var members = TeamHelper.ParseMembers(party);
        if (members.Count > config.HardDungeons.MaxPartySize)
            return (false, $"困难副本最多{config.HardDungeons.MaxPartySize}人组队");
        if (members.Count < config.HardDungeons.MinPartySize)
            return (false, $"至少{config.HardDungeons.MinPartySize}人组队");
        var state = LoadState(p);
        EnsureWeeklyState(state);
        var d = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (d is null) return (false, "副本不存在");
        var progress = GetDungeonState(state, dungeonId);
        if (progress.BossesPassed >= BossCountPerDungeon)
            return (false, "该困难副本本周已满进度，请直接【领取困难副本#编号】");
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() < progress.CooldownUntilUnix)
        {
            var remain = TimeSpan.FromSeconds(progress.CooldownUntilUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            return (false, $"该副本仍在CD中，剩余{Math.Max(1, (int)Math.Ceiling(remain.TotalMinutes))}分钟");
        }
        var effectiveBoss = GetEntryPower(d);
        var power = await TeamHelper.GetTeamCombatPowerAsync(db, config, party, cancellationToken);
        if (power < effectiveBoss) return (false, $"组队战力不足 {power}/{effectiveBoss}");

        foreach (var wx in members.Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
        {
            var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, cancellationToken);
            if (member is null) continue;
            var inv = InventoryHelper.Parse(member.InventoryJson);
            if (InventoryHelper.Get(inv, DungeonTokenKey) < config.HardDungeons.TokenCost)
                return (false, $"队员【{member.NickName ?? member.WxId}】副本令牌不足{config.HardDungeons.TokenCost}");
        }

        party.Purpose = "hard_dungeon";
        state.Active = new ActiveBattle { DungeonId = dungeonId, BossIndex = progress.BossesPassed };
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var firstBoss = d.Bosses.Count == 0 ? null : d.Bosses[Math.Clamp(progress.BossesPassed, 0, d.Bosses.Count - 1)];
        var bossName = firstBoss?.Name ?? "未知BOSS";
        var bossPower = firstBoss?.Power ?? GetEntryPower(d);
        return (true, $"""
            🚶🏻‍♂宇来到了机械星球，到处都是散发强大威压的高达
            🗺不久，一个浑身插满利刃的黑色高达朝我方冲来，战斗吧！
            ====================
            👹BOSS：{bossName}
            👏战斗力：{bossPower}
            ====================
            【队伍状态】查看血量
            【开始挑战】队长开启战斗
            副本剩余时间：60分
            """);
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
        var dungeonState = GetDungeonState(state, d.Id);
        var rt = await combat.ConsumeBattleResultAsync(wxId, cancellationToken);
        if (rt is { Flow: "hard" })
        {
            if (!rt.Win)
            {
                state.Active = null;
                dungeonState.CooldownUntilUnix = DateTimeOffset.UtcNow.AddMinutes(config.HardDungeons.EntryCooldownMinutes).ToUnixTimeSeconds();
                SaveState(p, state);
                await db.SaveChangesAsync(cancellationToken);
                return (false, $"☠挑战失败，队伍已退出本次挑战，进入CD{config.HardDungeons.EntryCooldownMinutes}分钟");
            }

            foreach (var wx in TeamHelper.ParseMembers(party).Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
            {
                var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, cancellationToken);
                if (member is null) continue;
                var inv = InventoryHelper.Parse(member.InventoryJson);
                inv[DungeonTokenKey] = Math.Max(0, InventoryHelper.Get(inv, DungeonTokenKey) - config.HardDungeons.TokenCost);
                if (inv[DungeonTokenKey] <= 0) inv.Remove(DungeonTokenKey);
                InventoryHelper.Save(member, inv);
                member.UpdatedAt = DateTimeOffset.UtcNow;
            }

            dungeonState.BossesPassed = Math.Min(BossCountPerDungeon, dungeonState.BossesPassed + 1);
            state.Active!.BossIndex = dungeonState.BossesPassed;
            if (dungeonState.BossesPassed >= BossCountPerDungeon)
            {
                dungeonState.CooldownUntilUnix = DateTimeOffset.UtcNow.AddMinutes(config.HardDungeons.EntryCooldownMinutes).ToUnixTimeSeconds();
                state.Active = null;
                SaveState(p, state);
                await db.SaveChangesAsync(cancellationToken);
                return (true, $"🏆【{d.Name}】7-BOSS已全部击败，当前进度100%\n可发送【领取困难副本#{d.Id}】");
            }

            SaveState(p, state);
            await db.SaveChangesAsync(cancellationToken);
            return (true, $"✅已击败第{dungeonState.BossesPassed}个BOSS，全体恢复100%\n发送【继续挑战】进入第{dungeonState.BossesPassed + 1}个BOSS");
        }

        var memberWxIds = TeamHelper.ParseMembers(party).Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var wx in memberWxIds)
        {
            var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, cancellationToken);
            if (member is null) continue;
            var inv = InventoryHelper.Parse(member.InventoryJson);
            if (InventoryHelper.Get(inv, DungeonTokenKey) < config.HardDungeons.TokenCost)
                return (false, $"队员【{member.NickName ?? member.WxId}】副本令牌不足{config.HardDungeons.TokenCost}");
        }

        var bossIndex = Math.Clamp(state.Active.BossIndex, 0, Math.Max(0, d.Bosses.Count - 1));
        var (ok, reply) = await combat.StartHardDungeonFightAsync(wxId, d.Id, bossIndex, cancellationToken);
        if (!ok) return (false, reply);
        return (true, $"⚔第{bossIndex + 1}/7关开始\n{reply}");
    }

    public async Task<(bool Ok, string Reply)> ContinueHardDungeonAsync(string wxId, CancellationToken cancellationToken = default) =>
        await FightRoundAsync(wxId, cancellationToken);

    public async Task<(bool Ok, string Reply)> ClaimHardDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var d = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (d is null) return (false, "副本数据异常");

        var state = LoadState(p);
        EnsureWeeklyState(state);
        var progress = GetDungeonState(state, dungeonId);
        if (progress.BossesPassed < BossCountPerDungeon)
            return (false, $"当前进度{ToPercent(progress.BossesPassed)}%，尚未达到领取条件");
        if (progress.Claimed)
            return (false, "该困难副本本周奖励已领取");

        var reward = BuildReward(d, p.Level);
        p.Cultivation += reward.Cultivation;
        p.Insight += reward.Insight;
        p.SpiritStones += reward.SpiritStones;
        p.KunlunFeathers += reward.KunlunReputation;

        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, RefineStoneKey, reward.RefineStones);
        if (reward.XianjieFu > 0) InventoryHelper.Add(inv, XianJieFuKey, reward.XianjieFu);
        if (reward.XianQiOrigin > 0) InventoryHelper.Add(inv, XianQiOriginKey, reward.XianQiOrigin);
        if (reward.CodexFragments > 0) InventoryHelper.Add(inv, CodexFragmentKey, reward.CodexFragments);
        if (reward.StarFragments > 0) InventoryHelper.Add(inv, StarFragmentKey, reward.StarFragments);
        foreach (var drop in reward.BossCodexDrops)
            InventoryHelper.Add(inv, CodexFragmentKey, drop.Count);
        foreach (var (itemKey, count) in reward.SpecialMaterials)
            InventoryHelper.Add(inv, itemKey, count);
        InventoryHelper.Save(p, inv);

        progress.Claimed = true;
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var xianqiLine = reward.XianQiOrigin > 0 ? "🎁获得【仙器本源×1】" : "🎁获得【仙器本源×0】";
        var bossCodexLines = string.Join("\n", reward.BossCodexDrops.Select(x => $"🎁获得【{x.BossName}图鉴碎片×{x.Count}】"));

        return (true, $"""
            🎉获得{d.Name}通关奖励
            🥗修为增加{reward.Cultivation}
            🧘‍♂感悟增加{reward.Insight}
            -----获得物品----
            🧼灵石×{reward.SpiritStones}
            🎁洗练石×{reward.RefineStones}
            🎁昆仑山声望×{reward.KunlunReputation}
            {(reward.XianjieFu > 0 ? $"🎁仙阶附灵符×{reward.XianjieFu}" : "🎁仙阶附灵符×0")}
            🎁星相碎片×{reward.StarFragments}
            {xianqiLine}
            🎁图鉴总碎片×{reward.CodexFragments + reward.BossCodexDrops.Sum(x => x.Count)}
            {bossCodexLines}
            {string.Join("\n", reward.SpecialMaterials.Select(x => $"🎁{config.GetItemName(x.Key)}×{x.Value}"))}
            """);
    }

    public async Task<(bool Ok, string Reply)> ResetHardDungeonAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = LoadState(p);
        EnsureWeeklyState(state);
        if (state.ManualResetsUsed >= config.HardDungeons.ManualResetLimit)
            return (false, "本周重置次数已用完（上限1次）");

        state.ManualResetsUsed++;
        foreach (var dungeon in config.HardDungeons.Dungeons)
        {
            state.Dungeons[dungeon.Id] = new DungeonProgress();
        }
        state.Active = null;
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🌀已重置困难副本进度，本周剩余重置次数{Math.Max(0, config.HardDungeons.ManualResetLimit - state.ManualResetsUsed)}");
    }

    public async Task<(bool Ok, string Reply)> DisbandHardDungeonAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "当前无困难副本队伍");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "队伍不存在");
        if (party.LeaderWxId != wxId) return (false, "仅队长可解散困难副本队伍");

        var state = LoadState(p);
        state.Active = null;
        SaveState(p, state);
        party.Purpose = "general";
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "🆗已解散困难副本队伍");
    }

    private string GetDungeonName(int id) =>
        config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == id)?.Name ?? id.ToString();

    private static string WeekKey()
    {
        var bj = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).DateTime;
        return $"{bj:yyyy}-W{System.Globalization.ISOWeek.GetWeekOfYear(bj):D2}";
    }

    private static bool EnsureWeeklyState(HardDungeonPlayerState state)
    {
        if (state.Week != WeekKey())
        {
            state.Week = WeekKey();
            state.ManualResetsUsed = 0;
            state.Dungeons.Clear();
            state.Active = null;
            return true;
        }
        return false;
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
                return new HardDungeonPlayerState { Week = legacy.Week };
        }
        catch { /* ignore */ }
        return new HardDungeonPlayerState();
    }

    private static void SaveState(PlayerEntity p, HardDungeonPlayerState s) =>
        p.HardDungeonJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class HardDungeonPlayerState
    {
        public string Week { get; set; } = "";
        public int ManualResetsUsed { get; set; }
        public Dictionary<int, DungeonProgress> Dungeons { get; set; } = new();
        public ActiveBattle? Active { get; set; }
    }

    private sealed class DungeonProgress
    {
        public int BossesPassed { get; set; }
        public bool Claimed { get; set; }
        public long CooldownUntilUnix { get; set; }
    }

    private sealed class ActiveBattle
    {
        public int DungeonId { get; set; }
        public int BossIndex { get; set; }
    }

    private sealed class LegacyWeekly
    {
        public string Week { get; set; } = "";
        public int RunsUsed { get; set; }
    }

    private DungeonProgress GetDungeonState(HardDungeonPlayerState state, int dungeonId)
    {
        if (state.Dungeons.TryGetValue(dungeonId, out var progress))
            return progress;
        progress = new DungeonProgress();
        state.Dungeons[dungeonId] = progress;
        return progress;
    }

    private static int ToPercent(int bossesPassed) =>
        (int)Math.Round(Math.Clamp(bossesPassed, 0, BossCountPerDungeon) * 100d / BossCountPerDungeon, MidpointRounding.AwayFromZero);

    private static long GetEntryPower(HardDungeonDef dungeon) =>
        dungeon.MinCombatPower > 0 ? dungeon.MinCombatPower : (long)(dungeon.BossPower * dungeon.SkillPowerBonus);

    private RewardBundle BuildReward(HardDungeonDef dungeon, int playerLevel)
    {
        var spiritStones = dungeon.Rewards.GetValueOrDefault("spiritStones");
        if (spiritStones <= 0)
        {
            spiritStones = dungeon.Id switch
            {
                1 => 5_000_000,
                2 => 6_000_000,
                3 => 8_000_000,
                _ => 10_000_000
            };
        }

        var levelBonus = Math.Max(0, playerLevel - 200) * 5000L;
        var baseCultivation = Math.Min(800_000, 400_000 + levelBonus);
        var baseInsight = Math.Min(2_300_000, 1_900_000 + levelBonus);

        var reward = new RewardBundle
        {
            SpiritStones = spiritStones,
            Cultivation = dungeon.Rewards.GetValueOrDefault("cultivation", baseCultivation),
            Insight = dungeon.Rewards.GetValueOrDefault("insight", baseInsight),
            KunlunReputation = Random.Shared.Next(200, 301),
            RefineStones = Random.Shared.Next(80, 121),
            XianjieFu = Random.Shared.Next(0, 3),
            StarFragments = Random.Shared.Next(1, 3)
        };

        reward.XianQiOrigin = Random.Shared.NextDouble() < 0.20 ? 1 : 0;
        reward.CodexFragments = Random.Shared.Next(1, 4);
        var bossList = dungeon.Bosses.Count == 0
            ? Enumerable.Range(1, BossCountPerDungeon).Select(i => new HardDungeonBossDef { Name = $"守关BOSS{i}" }).ToList()
            : dungeon.Bosses;
        foreach (var boss in bossList.Take(BossCountPerDungeon))
            reward.BossCodexDrops.Add(new BossCodexDrop(boss.Name, Random.Shared.Next(1, 4)));

        var materialPool = new[] { "hongmeng_ziqi", "shenlian_stone", "zhenpan_fragment", "shenge_fragment" };
        var materialCount = Random.Shared.Next(2, 5);
        for (var i = 0; i < materialCount; i++)
        {
            var key = materialPool[Random.Shared.Next(0, materialPool.Length)];
            reward.SpecialMaterials[key] = reward.SpecialMaterials.GetValueOrDefault(key) + Random.Shared.Next(1, 3);
        }

        return reward;
    }

    private sealed class RewardBundle
    {
        public long Cultivation { get; set; }
        public long Insight { get; set; }
        public long SpiritStones { get; set; }
        public int RefineStones { get; set; }
        public int KunlunReputation { get; set; }
        public int XianjieFu { get; set; }
        public int XianQiOrigin { get; set; }
        public int CodexFragments { get; set; }
        public int StarFragments { get; set; }
        public List<BossCodexDrop> BossCodexDrops { get; set; } = new();
        public Dictionary<string, int> SpecialMaterials { get; set; } = new();
    }

    private sealed record BossCodexDrop(string BossName, int Count);
}
