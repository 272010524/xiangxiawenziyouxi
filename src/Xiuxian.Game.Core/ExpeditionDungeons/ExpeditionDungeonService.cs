using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.ExpeditionDungeons;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.ExpeditionDungeons;

public sealed class ExpeditionDungeonService(
    XiuxianDbContext db,
    GameConfigStore config,
    Xiuxian.Game.Abstractions.Combat.IRealtimeCombatService combat) : IExpeditionDungeonService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private ExpeditionDungeonsConfigFile Cfg => config.ExpeditionDungeons;

    public async Task<string> ListAsync(string wxId, bool hard, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = LoadState(p);
        EnsureWeeklyState(state);
        var tier = GetTierState(state, hard);
        var dungeons = GetDungeonList(hard);
        var remainRuns = Math.Max(0, Cfg.WeeklyRunLimit + tier.BonusWeeklyRuns - tier.WeeklyRunsUsed);
        var title = hard ? "困难征伐副本" : "征伐副本";
        var lines = dungeons.OrderBy(d => d.Id).Select(d =>
        {
            var prog = GetDungeonProgress(tier, d.Id);
            var cd = prog.CooldownUntilUnix > DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                ? $" CD{Math.Max(1, (int)Math.Ceiling(TimeSpan.FromSeconds(prog.CooldownUntilUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds()).TotalMinutes))}分"
                : "";
            var powerRange = FormatPowerRange(d.BossPowerMin, d.BossPowerMax);
            return $"""
                {d.Id}.{d.Name}
                进入条件：战力{d.MinCombatPower}
                👹BOSS：{d.BossName}
                👏战斗力：{powerRange}
                本周已挑战：{prog.RunsThisWeek}/{Cfg.MaxRunsPerDungeonPerWeek}次{cd}
                特殊掉落物品:{config.GetItemName(Cfg.SpecialDropItem)}
                """;
        });
        var createCmd = hard ? "创建困难征伐副本" : "创建征伐副本";
        var disbandCmd = hard ? "解散困难征伐副本" : "解散征伐副本";
        var enterCmd = hard ? "进入困难征伐副本" : "进入征伐副本";
        var buyCmd = hard ? "兑换困难征伐次数" : "兑换征伐副本次数";
        return $"""
            ====🔥{title}🔥====
            本周剩余次数:{remainRuns}

            {string.Join("\n\n", lines)}
            ======================
            【随机掉宝】消灭当前BOSS后随机分配宝物
            【{createCmd}#编号】准备开启对应编号副本
            【{disbandCmd}】解散队伍
            【{enterCmd}#编号】队长开启挑战（消耗{Cfg.CrystalCostPerEntry}灵晶💰，开始不退还）
            【{buyCmd}】天晶💎兑换本周挑战次数（上限{Cfg.WeeklyRunLimit}次）
            ❗每个副本最高挑战{Cfg.MaxRunsPerDungeonPerWeek}次,进入CD{Cfg.EntryCooldownMinutes}分钟限制
            ❗每周一凌晨0:00重置所有副本进度与次数
            """;
    }

    public async Task<(bool Ok, string Reply)> CreatePartyAsync(
        string wxId, int dungeonId, bool hard, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var d = FindDungeon(dungeonId, hard);
        if (d is null) return (false, hard ? "困难征伐副本编号不存在" : "征伐副本编号不存在");

        PartyEntity party;
        if (p.PartyId is null)
        {
            party = new PartyEntity
            {
                LeaderWxId = wxId,
                Purpose = ExpeditionDungeonFlows.PartyPurpose(hard, dungeonId),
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
            if (party.LeaderWxId != wxId) return (false, "仅队长可创建征伐队伍");
        }

        party.Purpose = ExpeditionDungeonFlows.PartyPurpose(hard, dungeonId);
        var state = LoadState(p);
        EnsureWeeklyState(state);
        var tier = GetTierState(state, hard);
        tier.Active = new ActiveRun { DungeonId = dungeonId };
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return (true, BuildCreatePartyReply(p, d));
    }

    public async Task<(bool Ok, string Reply)> TryEnterPreparedAsync(
        string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "not_expedition_party");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "not_expedition_party");
        if (party.LeaderWxId != wxId) return (false, "仅队长可【进入副本】");
        if (!ExpeditionDungeonFlows.TryParsePartyPurpose(party.Purpose, out var hard, out var dungeonId))
            return (false, "not_expedition_party");
        return await EnterAsync(wxId, dungeonId, hard, cancellationToken);
    }

    private string BuildCreatePartyReply(PlayerEntity leader, ExpeditionDungeonDef d) =>
        $"""
            🆗队伍创建成功
            📜当前灵晶：{leader.SpiritCrystals}💰
            🆓进入副本【{d.DisplayShortName}】需要消费{Cfg.CrystalCostPerEntry}灵晶
            🚙已开启组队状态

            【进入副本】开始副本
            【@xxx 邀请组队】@邀请的玩家
            【我的队伍】查看组队状态
            """;

    public async Task<(bool Ok, string Reply)> EnterAsync(
        string wxId, int dungeonId, bool hard, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null)
            return (false, hard ? "请先【创建困难征伐副本#编号】" : "请先【创建征伐副本#编号】");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "队伍无效");
        if (party.LeaderWxId != wxId) return (false, "仅队长可开启征伐副本");
        var members = TeamHelper.ParseMembers(party);
        if (members.Count > Cfg.MaxPartySize)
            return (false, $"征伐副本最多{Cfg.MaxPartySize}人组队");
        if (members.Count < Cfg.MinPartySize)
            return (false, $"至少{Cfg.MinPartySize}人组队");

        var d = FindDungeon(dungeonId, hard);
        if (d is null) return (false, "副本不存在");
        var state = LoadState(p);
        EnsureWeeklyState(state);
        var tier = GetTierState(state, hard);
        var prog = GetDungeonProgress(tier, dungeonId);

        var maxRuns = Cfg.WeeklyRunLimit + tier.BonusWeeklyRuns;
        if (tier.WeeklyRunsUsed >= maxRuns)
            return (false, hard ? "本周困难征伐副本次数已用完，可【兑换困难征伐次数】" : "本周征伐副本次数已用完，可【兑换征伐副本次数】");

        if (prog.RunsThisWeek >= Cfg.MaxRunsPerDungeonPerWeek)
            return (false, $"【{d.Name}】本周已达{Cfg.MaxRunsPerDungeonPerWeek}次上限");
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() < prog.CooldownUntilUnix)
        {
            var remain = TimeSpan.FromSeconds(prog.CooldownUntilUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            return (false, $"该副本仍在CD中，剩余{Math.Max(1, (int)Math.Ceiling(remain.TotalMinutes))}分钟");
        }

        var power = await TeamHelper.GetTeamCombatPowerAsync(db, config, party, cancellationToken);
        if (power < d.MinCombatPower) return (false, $"组队战力不足 {power}/{d.MinCombatPower}");

        foreach (var wx in members.Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
        {
            var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, cancellationToken);
            if (member is null) continue;
            if (member.SpiritCrystals < Cfg.CrystalCostPerEntry)
                return (false, $"队员【{member.NickName ?? member.WxId}】灵晶不足{Cfg.CrystalCostPerEntry}");
        }

        foreach (var wx in members.Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
        {
            var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, cancellationToken);
            if (member is null) continue;
            member.SpiritCrystals -= Cfg.CrystalCostPerEntry;
            member.UpdatedAt = DateTimeOffset.UtcNow;
        }

        tier.WeeklyRunsUsed++;
        tier.Active = new ActiveRun { DungeonId = dungeonId, BossPower = RollBossPower(d) };
        party.Purpose = ExpeditionDungeonFlows.PartyPurpose(hard, dungeonId);
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var bossPower = tier.Active.BossPower;
        var line1 = string.IsNullOrWhiteSpace(d.EnterSceneLine1)
            ? $"🚶🏻‍♂征伐大军列阵，{d.DisplayShortName}之门洞开"
            : d.EnterSceneLine1;
        var line2 = string.IsNullOrWhiteSpace(d.EnterSceneLine2)
            ? $"🗺{d.BossName}威压如山，战意冲霄！"
            : d.EnterSceneLine2;
        return (true, $"""
            {line1}
            {line2}
            ====================
            👹BOSS：{d.BossName}
            👏战斗力：{FormatCombatPowerW(bossPower)}
            ====================
            【队伍状态】查看血量
            【开始挑战】队长开启战斗
            队员@我 发【A】或已学技能名出手
            副本剩余时间：60分
            """);
    }

    public async Task<(bool Ok, string Reply)> FightRoundAsync(
        string wxId, bool hard, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "需组队");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null || party.LeaderWxId != wxId) return (false, "仅队长可推进战斗");

        var state = LoadState(p);
        var tier = GetTierState(state, hard);
        if (tier.Active is null)
            return (false, hard ? "未进入困难征伐副本" : "未进入征伐副本");

        var flow = ExpeditionDungeonFlows.ForTier(hard);
        var rt = await combat.ConsumeBattleResultAsync(wxId, cancellationToken);
        if (rt is { Flow: var f } && string.Equals(f, flow, StringComparison.Ordinal))
        {
            var d = FindDungeon(tier.Active.DungeonId, hard);
            if (d is null) return (false, "副本数据异常");
            var prog = GetDungeonProgress(tier, d.Id);

            if (!rt.Win)
            {
                tier.Active = null;
                prog.CooldownUntilUnix = DateTimeOffset.UtcNow.AddMinutes(Cfg.EntryCooldownMinutes).ToUnixTimeSeconds();
                SaveState(p, state);
                await db.SaveChangesAsync(cancellationToken);
                return (false, $"☠挑战失败，队伍已退出，进入CD{Cfg.EntryCooldownMinutes}分钟（灵晶不退还）");
            }

            prog.RunsThisWeek++;
            prog.CooldownUntilUnix = DateTimeOffset.UtcNow.AddMinutes(Cfg.EntryCooldownMinutes).ToUnixTimeSeconds();
            tier.Active = null;
            SaveState(p, state);

            var lootLines = await DistributeRandomLootAsync(party, d, hard, cancellationToken);
            await GrantBaseRewardsAsync(party, d, cancellationToken);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            var remainDungeon = Cfg.MaxRunsPerDungeonPerWeek - prog.RunsThisWeek;
            return (true, $"""
                🏆击败【{d.BossName}】！
                {string.Join("\n", lootLines)}
                本周该副本还可挑战{Math.Max(0, remainDungeon)}次
                CD{Cfg.EntryCooldownMinutes}分钟后可再次【{(hard ? "进入困难征伐副本" : "进入征伐副本")}#{d.Id}】
                """);
        }

        var d2 = FindDungeon(tier.Active.DungeonId, hard);
        if (d2 is null) return (false, "副本数据异常");
        var bossPower = tier.Active.BossPower > 0 ? tier.Active.BossPower : RollBossPower(d2);
        tier.Active.BossPower = bossPower;
        SaveState(p, state);
        await db.SaveChangesAsync(cancellationToken);

        var (ok, reply) = await combat.StartExpeditionDungeonFightAsync(
            wxId, tier.Active.DungeonId, bossPower, hard, cancellationToken);
        if (!ok) return (false, reply);
        return (true, $"⚔征伐副本开战\n{reply}");
    }

    public Task<(bool Ok, string Reply)> ContinueAsync(string wxId, bool hard, CancellationToken cancellationToken = default) =>
        FightRoundAsync(wxId, hard, cancellationToken);

    public async Task<(bool Ok, string Reply)> DisbandAsync(string wxId, bool hard, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PartyId is null) return (false, "当前无征伐副本队伍");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null) return (false, "队伍不存在");
        if (party.LeaderWxId != wxId) return (false, "仅队长可解散");

        var state = LoadState(p);
        GetTierState(state, hard).Active = null;
        SaveState(p, state);
        party.Purpose = "general";
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, hard ? "🆗已解散困难征伐副本队伍" : "🆗已解散征伐副本队伍");
    }

    public async Task<(bool Ok, string Reply)> BuyWeeklyRunAsync(string wxId, bool hard, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = LoadState(p);
        EnsureWeeklyState(state);
        var tier = GetTierState(state, hard);
        if (tier.WeeklyRunsUsed <= 0)
            return (false, "本周尚无已消耗次数，无需兑换");
        if (p.TianJing < Cfg.TianJingCostPerExtraRun)
            return (false, $"天晶不足，需要{Cfg.TianJingCostPerExtraRun}💎");
        p.TianJing -= Cfg.TianJingCostPerExtraRun;
        tier.WeeklyRunsUsed = Math.Max(0, tier.WeeklyRunsUsed - 1);
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var remain = Math.Max(0, Cfg.WeeklyRunLimit + tier.BonusWeeklyRuns - tier.WeeklyRunsUsed);
        return (true, $"📜天晶兑换成功，本周剩余征伐副本次数{remain}次");
    }

    private async Task<List<string>> DistributeRandomLootAsync(
        PartyEntity party, ExpeditionDungeonDef dungeon, bool hard, CancellationToken ct)
    {
        var members = await LoadHumanMembersAsync(party, ct);
        if (members.Count == 0) return ["（无队员获得掉宝）"];
        var winner = members[Random.Shared.Next(members.Count)];
        var lines = new List<string> { $"🎲【随机掉宝】{winner.NickName ?? winner.WxId} 获得分配权" };

        if (Random.Shared.NextDouble() < Cfg.SpecialDropChance)
        {
            var inv = InventoryHelper.Parse(winner.InventoryJson);
            InventoryHelper.Add(inv, Cfg.SpecialDropItem, 1);
            InventoryHelper.Save(winner, inv);
            lines.Add($"🎁【{config.GetItemName(Cfg.SpecialDropItem)}×1】");
        }
        else
        {
            var inv = InventoryHelper.Parse(winner.InventoryJson);
            InventoryHelper.Add(inv, "xilian_shi", Random.Shared.Next(3, 8));
            InventoryHelper.Save(winner, inv);
            lines.Add("🎁洗练石×若干");
        }

        winner.UpdatedAt = DateTimeOffset.UtcNow;
        return lines;
    }

    private async Task GrantBaseRewardsAsync(PartyEntity party, ExpeditionDungeonDef dungeon, CancellationToken ct)
    {
        foreach (var member in await LoadHumanMembersAsync(party, ct))
        {
            member.Cultivation += dungeon.RewardCultivation;
            member.SpiritStones += dungeon.RewardStones;
            member.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }

    private async Task<List<PlayerEntity>> LoadHumanMembersAsync(PartyEntity party, CancellationToken ct)
    {
        var list = new List<PlayerEntity>();
        foreach (var wx in TeamHelper.ParseMembers(party).Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase)))
        {
            var m = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (m is not null) list.Add(m);
        }
        return list;
    }

    private ExpeditionDungeonDef? FindDungeon(int id, bool hard)
    {
        var src = GetDungeonList(hard).FirstOrDefault(x => x.Id == id);
        return src is null ? null : ExpeditionDungeonDefaults.Enrich(ExpeditionDungeonDefaults.Clone(src), hard);
    }

    private List<ExpeditionDungeonDef> GetDungeonList(bool hard) =>
        hard ? Cfg.HardDungeons : Cfg.Dungeons;

    private static long RollBossPower(ExpeditionDungeonDef d) =>
        Random.Shared.NextInt64(Math.Max(1, d.BossPowerMin), Math.Max(d.BossPowerMin + 1, d.BossPowerMax + 1));

    private static string FormatPowerRange(long min, long max)
    {
        if (min == max) return FormatCombatPowerW(min);
        return $"{FormatCombatPowerW(min)}-{FormatCombatPowerW(max)}";
    }

    internal static string FormatCombatPowerW(long v) =>
        v >= 1_000_000 ? $"{v / 10000}W" : v >= 10_000 ? $"{v / 10000}万" : v.ToString();

    private static string WeekKey()
    {
        var bj = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).DateTime;
        return $"{bj:yyyy}-W{System.Globalization.ISOWeek.GetWeekOfYear(bj):D2}";
    }

    private static bool EnsureWeeklyState(ExpeditionDungeonPlayerState state)
    {
        if (state.Week != WeekKey())
        {
            state.Week = WeekKey();
            state.Normal = new TierState();
            state.Hard = new TierState();
            return true;
        }
        return false;
    }

    private static TierState GetTierState(ExpeditionDungeonPlayerState state, bool hard) =>
        hard ? state.Hard : state.Normal;

    private static DungeonProgress GetDungeonProgress(TierState tier, int dungeonId)
    {
        if (!tier.Dungeons.TryGetValue(dungeonId, out var prog))
        {
            prog = new DungeonProgress();
            tier.Dungeons[dungeonId] = prog;
        }
        return prog;
    }

    private static ExpeditionDungeonPlayerState LoadState(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.ExpeditionDungeonJson)) return new ExpeditionDungeonPlayerState();
        try
        {
            return JsonSerializer.Deserialize<ExpeditionDungeonPlayerState>(p.ExpeditionDungeonJson, JsonOpts)
                ?? new ExpeditionDungeonPlayerState();
        }
        catch { return new ExpeditionDungeonPlayerState(); }
    }

    private static void SaveState(PlayerEntity p, ExpeditionDungeonPlayerState s) =>
        p.ExpeditionDungeonJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class ExpeditionDungeonPlayerState
    {
        public string Week { get; set; } = "";
        public TierState Normal { get; set; } = new();
        public TierState Hard { get; set; } = new();
    }

    private sealed class TierState
    {
        public int WeeklyRunsUsed { get; set; }
        public int BonusWeeklyRuns { get; set; }
        public Dictionary<int, DungeonProgress> Dungeons { get; set; } = new();
        public ActiveRun? Active { get; set; }
    }

    private sealed class DungeonProgress
    {
        public int RunsThisWeek { get; set; }
        public long CooldownUntilUnix { get; set; }
    }

    private sealed class ActiveRun
    {
        public int DungeonId { get; set; }
        public long BossPower { get; set; }
    }
}
