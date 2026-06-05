using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Cave;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Economy;
using Xiuxian.Game.Core.HeartMethods;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.SpiritRoot;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

public sealed class PlayerService(
    XiuxianDbContext db,
    GameConfigStore config,
    IDailyService daily,
    ISpiritVeinService spiritVein,
    IEndgameService endgame,
    IRunRingService runRing,
    ICharmService charm) : IPlayerService
{
    public async Task<PlayerSnapshot?> GetByWxIdAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is null ? null : AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
    }

    public Task<bool> IsRegisteredAsync(string wxId, CancellationToken cancellationToken = default) =>
        db.Players.AsNoTracking().AnyAsync(x => x.WxId == wxId, cancellationToken);

    public async Task<bool> HasBasicSpiritRootAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is not null && PlayerFlagsHelper.HasChosenBasicSpiritRoot(PlayerFlagsHelper.Load(p));
    }

    public async Task<(bool Created, PlayerSnapshot Player, string? Error)> RegisterAsync(
        string wxId,
        string displayName,
        string gender,
        CancellationToken cancellationToken = default)
    {
        var existing = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (existing is not null)
            return (false, AttributeCalculator.ToSnapshot(existing, config.GetExpToNext(existing.Level), config), "已注册");

        if (!ZhengfaTexts.IsValidDisplayName(displayName) || !ZhengfaTexts.IsValidGender(gender))
            return (false, default!, ZhengfaTexts.RegisterFormatError);

        var nick = displayName.Trim();
        if (await db.Players.AnyAsync(x => x.NickName == nick, cancellationToken))
            return (false, default!, "❌昵称已被占用，请更换昵称后【注册#昵称#性别】");

        var starterData = new Equipment.ZhengfaEquipmentData();
        Equipment.EquipmentStateHelper.SeedStarter(starterData);
        var flags = new PlayerFlagsState
        {
            Gender = gender.Trim(),
            EquipmentJson = JsonSerializer.Serialize(starterData)
        };

        var now = DateTimeOffset.UtcNow;
        var entity = new PlayerEntity
        {
            WxId = wxId,
            NickName = nick,
            Level = 1,
            RealmName = config.GetRealmName(1),
            Cultivation = 0,
            SpiritStones = 1000,
            UnallocatedPotential = 2,
            CurrentMapId = 1,
            InventoryJson = """{"lingcao":30,"xuantie":15,"xilian_shi":10}""",
            Energy = 100,
            PlayerFlagsJson = JsonSerializer.Serialize(flags),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Players.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return (true, AttributeCalculator.ToSnapshot(entity, config.GetExpToNext(1), config), null);
    }

    public async Task<(bool Success, string? Reply)> TryLevelUpAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!PlayerFlagsHelper.HasChosenBasicSpiritRoot(PlayerFlagsHelper.Load(p)))
            return (false, ZhengfaTexts.NeedBasicRoot);

        var maxLevel = await endgame.GetMaxLevelAsync(wxId, cancellationToken);
        if (p.Level >= maxLevel)
        {
            var cap = await endgame.GetLevelCapMessageAsync(wxId, cancellationToken);
            return (false, cap ?? "❌已达当前境界等级上限，请【飞升境界】查看突破。");
        }

        var need = config.GetExpToNext(p.Level);
        if (p.Cultivation < need)
            return (false, "❌你的修为不足，无法升级");

        var flags = PlayerFlagsHelper.Load(p);
        if (!RealmAscensionHelper.TryGateLevelUp(config, p, flags, out var gateReply, out var pendingAncestor))
        {
            if (pendingAncestor)
                await db.SaveChangesAsync(cancellationToken);
            return (false, gateReply);
        }

        var oldStats = AttributeCalculator.CalcCombatStats(p, config);
        var oldPower = AttributeCalculator.CalcCombatPower(oldStats.Hp, oldStats.Atk, oldStats.Def, oldStats.Hit, oldStats.Dodge, oldStats.Crit, oldStats.Res);
        var oldLevel = p.Level;
        p.Cultivation -= need;
        p.Level++;
        RealmAscensionHelper.ApplyAfterLevelUp(config, p, oldLevel);
        var grant = LevelGrowthService.ApplyForLevel(config, p, flags, p.Level);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var newStats = AttributeCalculator.CalcCombatStats(p, config);
        var newPower = AttributeCalculator.CalcCombatPower(newStats.Hp, newStats.Atk, newStats.Def, newStats.Hit, newStats.Dodge, newStats.Crit, newStats.Res)
                       + AttributeCalculator.GetGmCombatPowerBonus(p);
        var nick = string.IsNullOrWhiteSpace(p.NickName) ? p.WxId : p.NickName;

        return (true, $"""
            @{nick}
            🧨恭喜升级成功!
            🧨获得属性：
            👑境界:{p.RealmName}(Lv.{p.Level})
            {LevelGrowthService.FormatGrantMessage(grant).TrimEnd()}
            ⚔战力 {oldPower:N0} → {newPower:N0}
            """);
    }

    public async Task<(bool Success, string? Reply)> StartAfkAsync(
        string wxId,
        string afkType,
        int? mapId,
        CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!PlayerFlagsHelper.HasChosenBasicSpiritRoot(PlayerFlagsHelper.Load(p)))
            return (false, ZhengfaTexts.NeedBasicRoot);
        if (!string.IsNullOrEmpty(p.AfkType))
            return (false, $"❌已在【{p.AfkType}】中，请先结束当前状态");

        if (afkType == "历练")
        {
            var targetMapId = mapId.GetValueOrDefault(p.CurrentMapId);
            var map = config.Maps.Maps.FirstOrDefault(m => m.Id == targetMapId);
            if (map is null) return (false, "❌地图不存在，请先【地图】查看编号。");
            if (p.Level < map.UnlockLevel) return (false, $"❌等级不足，需要 Lv.{map.UnlockLevel}");
            p.AfkMapId = targetMapId;
        }
        else if (afkType == "打坐")
        {
            p.AfkMapId = null;
            if (p.CurrentMapId != -100)
                return (false, "❌请先发送【移动洞府】进入洞府后再打坐");
        }
        else
        {
            return (false, "❌暂支持：历练、打坐");
        }

        p.AfkType = afkType;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var maxHours = PlayerFlagsHelper.GetMaxAfkHours(p, config.ExpLevels.MaxAfkHours, config.ExpLevels.MaxAfkHoursWithDelayToken);
        var cn = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
        if (afkType == "历练")
        {
            var mapName = config.Maps.Maps.FirstOrDefault(m => m.Id == p.AfkMapId)?.Name ?? "未知地图";
            return (true, $"""
                ⏱已开始【历练】，地点：{mapName}
                🕐开始时间：{cn:HH:mm}
                🆙最长历练{maxHours}小时

                🔍发送【状态】查看当前状态
                ⏸发送【结束历练】停止历练
                """);
        }

        var delayTokens = InventoryHelper.Parse(p.InventoryJson).GetValueOrDefault("delay_token");
        return (true, $"""
            🧘‍♂已成功开始打坐
            🕐开始时间：{cn:HH:mm}
            🆙当前延时令牌：{delayTokens}个，最长打坐{maxHours}小时

            🔍发送【状态】查看当前状态
            ⏸发送【结束打坐】停止打坐
            """);
    }

    public async Task<(bool Success, string? Reply)> EndAfkAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (string.IsNullOrEmpty(p.AfkType) || p.AfkStartedAt is null)
            return (false, "❌当前没有进行中的挂机。");

        var type = p.AfkType;
        var elapsed = DateTimeOffset.UtcNow - p.AfkStartedAt.Value;
        var maxHours = PlayerFlagsHelper.GetMaxAfkHours(p, config.ExpLevels.MaxAfkHours, config.ExpLevels.MaxAfkHoursWithDelayToken);
        if (elapsed > TimeSpan.FromHours(maxHours))
            elapsed = TimeSpan.FromHours(maxHours);
        if (elapsed.TotalMinutes < 1)
        {
            ClearAfk(p);
            await db.SaveChangesAsync(cancellationToken);
            return (false, $"❌{type}时间不足1分钟，无法获得奖励");
        }

        var hours = elapsed.TotalHours;
        var fullHours = Math.Max(1, (int)Math.Floor(hours));
        var baseCult = config.ExpLevels.AfkBasePerHour.Cultivation * Math.Max(1, p.Level);
        var baseStone = config.ExpLevels.AfkBasePerHour.SpiritStones * Math.Max(1, p.Level / 5);
        var baseInsight = config.ExpLevels.AfkBasePerHour.Insight * Math.Max(1, p.Level);
        var mapMul = type == "历练" ? 1.0 + (p.AfkMapId ?? 1) * 0.05 : 1.0;
        var veinBonus = await spiritVein.GetPlayerAfkBonusPercentAsync(wxId, cancellationToken);
        var (cultMul, insightMul) = CaveBonusHelper.GetDazuoMultipliers(p, config, veinBonus);
        var charmMul = 1.0 + await charm.GetCultivationBonusPercentAsync(wxId, cancellationToken) / 100.0;

        var cultGain = (long)(baseCult * hours * mapMul * cultMul * charmMul);
        var stoneGain = CurrencyBoostHelper.ApplySpiritStoneBonus(p, config, (long)(baseStone * hours * mapMul));
        var heartBonus = HeartMethodStateHelper.SumBonuses(p, config).AfkCultMul;
        var insightGain = type == "打坐"
            ? (long)(baseInsight * hours * insightMul * (1 + heartBonus))
            : 0;

        p.Cultivation += DaoFruit.DaoFruitRewardHelper.ApplyCultivationMultiplier(p, cultGain);
        p.SpiritStones += stoneGain;
        if (insightGain > 0) p.Insight += insightGain;
        if (type == "打坐")
            p.Energy = Math.Min(160, p.Energy + fullHours * 15);
        ClearAfk(p);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        if (type == "历练")
        {
            await daily.RecordTaskAsync(wxId, "lianli", fullHours, cancellationToken);
            await runRing.RecordLilianMinutesAsync(wxId, (int)Math.Floor(elapsed.TotalMinutes), cancellationToken);
            return (true, $"""
                ⏹结束历练，历练{FormatDuration(elapsed)}
                🧘🏻‍♂获得修为：{cultGain}
                🟨获得灵石：{stoneGain}
                """);
        }

        await daily.RecordTaskAsync(wxId, "dazuo", fullHours, cancellationToken);
        return (true, $"""
            ⏹结束打坐，打坐{FormatDuration(elapsed)}
            🧘🏻‍♂基础修为：{cultGain}
            🎉共获得修为：{cultGain}

            🧘🏻‍♂基础感悟：{insightGain}
            🎉共获得感悟：{insightGain}

            🟨获得灵石：{stoneGain}
            🍫回复精力：{fullHours * 15}
            """);
    }

    public async Task<bool> MoveMapAsync(string wxId, int mapId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return false;
        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId);
        if (map is null || p.Level < map.UnlockLevel || map.Id > p.MaxMapUnlocked) return false;
        p.CurrentMapId = mapId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<(bool Success, string Reply)> MoveCaveAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!string.IsNullOrEmpty(p.AfkType))
            return (false, $"❌请先结束{p.AfkType}状态");
        p.CurrentMapId = -100;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, """
            🗺成功进入【洞府】
            🧘‍♂可以发送【打坐】进行挂机
            👩‍❤‍💋‍👨结缘后可以【@道侣 邀请打坐】进行双人打坐
            """);
    }

    public async Task<string> FormatAttributesAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var flags = PlayerFlagsHelper.Load(p);
        var rootLabel = ResolveRootLabel(p);
        var body = config.Constitution.Constitutions.FirstOrDefault(t => t.Key == p.ConstitutionKey)?.Name ?? "先天灵体";
        var partner = await ResolvePartnerNameAsync(p, cancellationToken);
        var guildName = await ResolveGuildNameAsync(p, cancellationToken);
        var expPct = snap.ExpToNext > 0 ? Math.Clamp((int)(snap.Cultivation * 100 / snap.ExpToNext), 0, 100) : 0;
        var charmText = flags.CharmValue switch
        {
            >= 500 => "名动四方",
            >= 100 => "小有名气",
            _ => "平平无奇"
        };

        var domain = ResolveDomainLabel(p);
        var spiritPower = CalcSpiritPower(snap);
        var soulPower = CalcSoulPower(p, snap);

        return $"""
            =====🧙人物属性🧙=====
            🦋服名：{ZhengfaTexts.ServerName}
            👤昵称：{snap.NickName ?? "无名"}
            👑天阶：炎黄血脉
            ♨️称号：{(string.IsNullOrWhiteSpace(flags.HeavenlyTitleKey) ? "无" : flags.HeavenlyTitleKey)}
            👫性别：{ResolveGender(flags)}
            🎎道侣：{partner}
            🌈境界：{snap.RealmName} Lv.{snap.Level}
            📈修为：{snap.Cultivation} ({expPct}%)
            🔱灵根：{rootLabel}
            💪体质：{body}
            🌀领域：{domain}
            📜征伐令：{ParseExpeditionTokens(p.ExpeditionJson)}
            👏战斗力：{snap.CombatPower}{(flags.GmCombatPowerBonus != 0 ? $"（含GM+{flags.GmCombatPowerBonus}）" : "")}
            💹战力排名：{(snap.CombatPower >= 100000 ? "50+" : "100+")}
            🩸生命：{snap.MaxHp}/{snap.MaxHp}
            🗡攻击：{snap.Attack}
            🛡防御：{snap.Defense}
            🎯命中：{snap.Hit}
            💨闪避：{snap.Dodge}
            💢暴击：{snap.Crit}
            🪙韧性：{snap.Resilience}
            🧠神识：{p.Insight}
            🧿灵力：{spiritPower}
            🔮魂力：{soulPower}
            🏯仙盟：{guildName}
            🎉魅力：{charmText}
            🪬UID：{PlayerUid.ToDisplay(snap.Id)}
            """;
    }
    public async Task<string> FormatBackpackAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return ZhengfaTexts.NeedRegister;
        return $"""
            =====🧙背包🧙=====
            🟨灵石：{snap.SpiritStones}
            💎灵晶：{snap.SpiritCrystals}
            💠绑定天晶：{snap.BoundTianJing}
            💠天晶：{snap.TianJing}
            =================
            【兑换灵晶#数量】【兑换灵石#灵晶数】
            【商城列表】【万仙商城】【购买#key#数量】
            """;
    }

    public async Task<string> FormatMapListAsync(string wxId, int page, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return ZhengfaTexts.NeedRegister;

        var p = await db.Players.AsNoTracking().FirstAsync(x => x.WxId == wxId, cancellationToken);
        var flags = PlayerFlagsHelper.Load(p);
        var perPage = Math.Max(1, config.Maps.PerPage);
        var maps = config.Maps.Maps.OrderBy(m => m.Id).ToList();
        var totalPages = Math.Max(1, (int)Math.Ceiling(maps.Count / (double)perPage));
        page = Math.Clamp(page, 1, totalPages);
        var lines = maps.Skip((page - 1) * perPage).Take(perPage).Select(m =>
        {
            var explore = flags.MapExplorePercent.GetValueOrDefault(m.Id.ToString());
            var cleared = flags.MapBossCleared.Contains(m.Id) ? "已通关✅" : "未通关";
            var boss = string.IsNullOrEmpty(m.BossName) ? $"战力{m.BossPower}" : $"BOSS：{m.BossName} 战力：{m.BossPower}";
            var rec = string.IsNullOrEmpty(m.Recommend) ? "" : $"推荐{m.Recommend}";
            return $"{m.Id}.【{m.Name}】{rec}\n{boss}    {cleared}\n探索度：{explore}%";
        });

        return $"""
            =====🧙征伐地图·{ZhengfaTexts.ServerName}服🧙=====
            {string.Join("\n", lines)}
            ===============
            【地图#{Math.Min(page + 1, totalPages)}】进行翻页
            【挑战BOSS】击败守关兽解锁下一图
            【移动地图#编号】【历练】【秘境#编号】
            """;
    }

    public async Task<string> FormatStatusAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return ZhengfaTexts.NeedRegister;

        if (string.IsNullOrEmpty(snap.AfkType) || snap.AfkStartedAt is null)
            return "😀你当前状态良好\n可【历练】【打坐】【挖矿】【采药】";

        var elapsed = DateTimeOffset.UtcNow - snap.AfkStartedAt.Value;
        var map = snap.CurrentMapId == -100
            ? "洞府"
            : config.Maps.Maps.FirstOrDefault(m => m.Id == snap.AfkMapId)?.Name ?? "-";
        var cn = snap.AfkStartedAt.Value.ToOffset(TimeSpan.FromHours(8));
        return $"""
            😀你当前状态良好
            🗺你当前正在地图：{map}
            🧘‍♂当前正在：{snap.AfkType}
            🕐开始时间：{cn:MM-dd  HH:mm}
            🕐截至现在共：{FormatDuration(elapsed)}
            """;
    }

    public async Task<string> ClaimNewbieGiftAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.NewbieGiftClaimed) return "❌新手礼包已领取";
        flags.NewbieGiftClaimed = true;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, "lingcao", 50);
        InventoryHelper.Add(inv, "xuantie", 30);
        InventoryHelper.Add(inv, "xianhua", 10);
        InventoryHelper.Add(inv, "delay_token", 1);
        InventoryHelper.Save(p, inv);
        p.SpiritStones += 2000;
        p.SpiritCrystals += 5;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return "🎁新手礼包已领取！灵石+2000 灵晶+5 灵草/玄铁/鲜花/延时令";
    }

    public async Task MarkMapBossClearedAsync(string wxId, int mapId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return;
        var flags = PlayerFlagsHelper.Load(p);
        flags.MapBossCleared.Add(mapId);
        flags.MapExplorePercent[mapId.ToString()] = 100;
        if (mapId >= p.MaxMapUnlocked)
        {
            var next = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId + 1);
            if (next is not null) p.MaxMapUnlocked = next.Id;
        }
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    internal static int GetLevelPotentialGain(int level)
    {
        if (level >= 281) return 8;
        if (level >= 181) return 6;
        if (level >= 101) return 5;
        if (level >= 51) return 4;
        return 3;
    }

    internal static int TotalPotentialForLevel(int level)
    {
        var total = 2;
        for (var lv = 2; lv <= Math.Max(1, level); lv++)
            total += GetLevelPotentialGain(lv);
        return total;
    }

    private static int LevelHpGain(int level) => Math.Max(7, 6 + level / 8);

    private static int LevelAttackGain(int level) => Math.Max(2, 2 + level / 32);

    private static int LevelDefenseGain(int level) => Math.Max(1, 1 + level / 48);

    private string ResolveDomainLabel(PlayerEntity p)
    {
        if (p.ConstitutionKey == config.Constitution.DefaultKey)
            return "无";

        var state = ConstitutionStateHelper.Load(p);
        if (!state.DomainEnabled)
            return "无";

        var def = ConstitutionStateHelper.GetActiveDef(p, config);
        if (def is null || string.IsNullOrWhiteSpace(def.DomainName))
            return "无";

        return $"{def.DomainName}{state.DomainLevel}级";
    }

    private static long CalcSpiritPower(PlayerSnapshot snap) =>
        Math.Max(500, snap.MaxHp / 10);

    private static long CalcSoulPower(PlayerEntity p, PlayerSnapshot snap) =>
        Math.Max(0, p.Insight / 10 + snap.Level * 3L + snap.Crit + snap.Resilience);

    private string ResolveRootLabel(PlayerEntity p)
    {
        var rootSt = SpiritRootStateHelper.Load(p);
        if (rootSt.VariantKey is not null)
        {
            var name = config.SpiritRoots.Variants.FirstOrDefault(v => v.Key == rootSt.VariantKey)?.Name ?? rootSt.VariantKey;
            return $"{name}灵根";
        }

        if (rootSt.WuxingElement is null)
            return "未觉醒";
        var element = config.SpiritRoots.Elements.FirstOrDefault(e => e.Key == rootSt.WuxingElement)?.Name ?? rootSt.WuxingElement;
        return $"{element}灵根";
    }

    private async Task<string> ResolvePartnerNameAsync(PlayerEntity p, CancellationToken cancellationToken)
    {
        var partnerWxId = !string.IsNullOrEmpty(p.PartnerWxId) ? p.PartnerWxId : p.SpouseWxId;
        if (string.IsNullOrEmpty(partnerWxId)) return "无";
        var mate = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == partnerWxId, cancellationToken);
        return mate?.NickName ?? "道侣";
    }

    private async Task<string> ResolveGuildNameAsync(PlayerEntity p, CancellationToken cancellationToken)
    {
        if (p.GuildId is not { } gid) return "无";
        var g = await db.Guilds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == gid, cancellationToken);
        return g?.Name ?? "仙盟";
    }

    private static string ResolveGender(PlayerFlagsState flags) =>
        flags.Gender switch
        {
            "男" => "👨🏻‍🦰",
            "女" => "👩🏻",
            _ when flags.Gender.Contains('男', StringComparison.Ordinal) => "👨🏻‍🦰",
            _ when flags.Gender.Contains('女', StringComparison.Ordinal) => "👩🏻",
            _ => "未知"
        };

    private static int ParseExpeditionTokens(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "{}") return 0;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("tokenBonusRemaining", out var t) ? t.GetInt32() : 0;
        }
        catch
        {
            return 0;
        }
    }

    private static string FormatDuration(TimeSpan elapsed)
    {
        if (elapsed.TotalSeconds < 60) return $"{Math.Max(1, (int)elapsed.TotalSeconds)}秒";
        if (elapsed.TotalHours < 1) return $"{elapsed.Minutes}分{elapsed.Seconds}秒";
        return $"{(int)elapsed.TotalHours}时{elapsed.Minutes}分";
    }

    private static void ClearAfk(PlayerEntity p)
    {
        p.AfkType = null;
        p.AfkMapId = null;
        p.AfkStartedAt = null;
        var flags = PlayerFlagsHelper.Load(p);
        flags.AfkExtendedHours = false;
        PlayerFlagsHelper.Save(p, flags);
    }
}
