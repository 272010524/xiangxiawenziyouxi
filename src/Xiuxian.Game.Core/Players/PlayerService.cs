using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Core.Cave;
using Xiuxian.Game.Core.HeartMethods;
using Xiuxian.Game.Core.Economy;
using Xiuxian.Game.Core.Inventory;
using System.Text.Json;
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

    public async Task<bool> IsRegisteredAsync(string wxId, CancellationToken cancellationToken = default) =>
        await db.Players.AsNoTracking().AnyAsync(x => x.WxId == wxId, cancellationToken);

    public async Task<bool> HasBasicSpiritRootAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is not null && PlayerFlagsHelper.Load(p).BasicRootChosen;
    }

    public async Task<(bool Created, PlayerSnapshot Player, string? Error)> RegisterAsync(
        string wxId, string displayName, string gender, CancellationToken cancellationToken = default)
    {
        var existing = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (existing is not null)
            return (false, AttributeCalculator.ToSnapshot(existing, config.GetExpToNext(existing.Level)), "已注册");

        if (!ZhengfaTexts.IsValidDisplayName(displayName))
            return (false, default!, ZhengfaTexts.RegisterFormatError);
        if (!ZhengfaTexts.IsValidGender(gender))
            return (false, default!, ZhengfaTexts.RegisterFormatError);

        var nick = displayName.Trim();
        if (await db.Players.AnyAsync(x => x.NickName == nick, cancellationToken))
            return (false, default!, "❌昵称已被占用，请更换昵称后【注册#昵称#性别】");

        var now = DateTimeOffset.UtcNow;
        var starterData = new Equipment.ZhengfaEquipmentData();
        Equipment.EquipmentStateHelper.SeedStarter(starterData);
        var flags = new PlayerFlagsState
        {
            Gender = gender,
            EquipmentJson = System.Text.Json.JsonSerializer.Serialize(starterData)
        };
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
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Players.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return (true, AttributeCalculator.ToSnapshot(entity, config.GetExpToNext(1)), null);
    }

    public async Task<(bool Success, string? Reply)> TryLevelUpAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!PlayerFlagsHelper.Load(p).BasicRootChosen)
            return (false, ZhengfaTexts.NeedBasicRoot);

        var maxLevel = await endgame.GetMaxLevelAsync(wxId, cancellationToken);
        if (p.Level >= maxLevel)
        {
            var cap = await endgame.GetLevelCapMessageAsync(wxId, cancellationToken);
            return (false, cap ?? "已达当前境界等级上限，请【飞升境界】查看突破。");
        }

        var need = config.GetExpToNext(p.Level);
        if (p.Cultivation < need)
            return (false, "❌你的经验不足!无法升级");

        p.Cultivation -= need;
        p.Level++;
        p.RealmName = config.GetRealmName(p.Level);
        p.UnallocatedPotential += 2;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var (hp, atk, def, hit, dodge, crit, res) = AttributeCalculator.CalcCombatStats(p, config);
        return (true, $"""
            🎉恭喜升级成功!
            🎉获得属性：
            🌈境界:{p.RealmName}(Lv.{p.Level})
            🩸生命+{Math.Max(1, hp / 20)}
            🗡攻击+{Math.Max(1, atk / 30)}
            🛡防御+{Math.Max(1, def / 30)}
            💢暴击+1
            💨闪避+1
            🎯命中+1
            🪙韧性+1
            🪫潜能+2
            """);
    }

    public async Task<(bool Success, string? Reply)> StartAfkAsync(
        string wxId, string afkType, int? mapId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!PlayerFlagsHelper.Load(p).BasicRootChosen)
            return (false, ZhengfaTexts.NeedBasicRoot);

        if (!string.IsNullOrEmpty(p.AfkType))
            return (false, $"已在【{p.AfkType}】中，请先【结束{p.AfkType}】或【状态】查看。");

        if (afkType == "历练")
        {
            if (mapId is null or 0) mapId = p.CurrentMapId;
            var map = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId);
            if (map is null) return (false, "地图不存在，请先【地图】查看编号。");
            if (p.Level < map.UnlockLevel)
                return (false, $"等级不足，需要 Lv.{map.UnlockLevel}。");
            p.AfkMapId = mapId;
        }
        else if (afkType == "打坐")
        {
            p.AfkMapId = null;
        }
        else
        {
            return (false, "暂支持：历练、打坐");
        }

        p.AfkType = afkType;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var maxH = PlayerFlagsHelper.GetMaxAfkHours(p, config.ExpLevels.MaxAfkHours, config.ExpLevels.MaxAfkHoursWithDelayToken);
        var cn = DateTime.UtcNow.AddHours(8);
        var delayTokens = InventoryHelper.Parse(p.InventoryJson).GetValueOrDefault("delay_token");
        if (afkType == "历练")
        {
            var mapName = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId)?.Name ?? "未知区域";
            var body = ZhengfaNarratives.StartLilian(mapName, maxH);
            return (true, $"""
                {body}
                🕐开始：{cn:HH:mm}　延时令×{delayTokens}
                ❗︎历练中遭 PK 阵亡将打断计时
                """);
        }
        return (true, $"⏱已开始【打坐】，上限{maxH}小时。满时自动结算，也可【结束打坐】。");
    }

    public async Task<(bool Success, string? Reply)> EndAfkAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (string.IsNullOrEmpty(p.AfkType) || p.AfkStartedAt is null)
            return (false, "当前没有进行中的挂机。");

        var type = p.AfkType;
        var elapsed = DateTimeOffset.UtcNow - p.AfkStartedAt.Value;
        var maxHours = PlayerFlagsHelper.GetMaxAfkHours(p, config.ExpLevels.MaxAfkHours, config.ExpLevels.MaxAfkHoursWithDelayToken);
        var capped = TimeSpan.FromHours(maxHours);
        if (elapsed > capped) elapsed = capped;

        if (elapsed.TotalMinutes < 1)
        {
            ClearAfk(p);
            await db.SaveChangesAsync(cancellationToken);
            return (false, type == "历练" ? "❌历练已结束,时间不足1分钟,无法获得奖励" : "时间不足1分钟，无任何收益。");
        }

        var hours = elapsed.TotalHours;
        var fullHours = (int)Math.Floor(hours);
        var partialHour = hours - fullHours;

        var baseCult = config.ExpLevels.AfkBasePerHour.Cultivation * p.Level;
        var baseStone = config.ExpLevels.AfkBasePerHour.SpiritStones * Math.Max(1, p.Level / 5);
        var baseInsight = config.ExpLevels.AfkBasePerHour.Insight * p.Level;

        var mapMul = 1.0 + (p.AfkMapId ?? 1) * 0.05;
        var veinBonus = await spiritVein.GetPlayerAfkBonusPercentAsync(wxId, cancellationToken);
        var (cultMul, insightMul) = CaveBonusHelper.GetDazuoMultipliers(p, config, veinBonus);
        var nobleBonus = 1.0;
        if (!string.IsNullOrEmpty(p.NobilityKey))
        {
            var tier = config.Nobility.Tiers.FirstOrDefault(t => t.Key == p.NobilityKey);
            if (tier is not null) nobleBonus += tier.AfkBonusPercent / 100.0;
        }
        var charmBonus = 1.0 + await charm.GetCultivationBonusPercentAsync(wxId, cancellationToken) / 100.0;
        long cultGain = (long)(baseCult * hours * mapMul * cultMul * nobleBonus * charmBonus);
        long stoneGain = (long)(baseStone * hours * mapMul);
        long insightGain = 0;
        if (type == "打坐")
        {
            var (_, _, _, heartMul) = HeartMethodStateHelper.SumBonuses(p, config);
            insightGain = (long)(baseInsight * hours * insightMul * (1 + heartMul));
            p.Insight += insightGain;
        }

        p.Cultivation += cultGain;
        p.SpiritStones += CurrencyBoostHelper.ApplySpiritStoneBonus(p, config, stoneGain);
        var flags = PlayerFlagsHelper.Load(p);
        string? delayNote = null;
        if (flags.AfkExtendedHours)
        {
            var billHours = Math.Max(1, (int)Math.Ceiling(hours));
            var crystalCost = billHours * config.ExpLevels.DelaySpiritCrystalPerHour;
            if (p.SpiritCrystals >= crystalCost)
            {
                p.SpiritCrystals -= crystalCost;
                delayNote = $"延时令扣灵晶×{crystalCost}";
            }
            else
                delayNote = $"灵晶不足，延时令未扣费（需{crystalCost}）";
            flags.AfkExtendedHours = false;
            PlayerFlagsHelper.Save(p, flags);
        }

        p.UpdatedAt = DateTimeOffset.UtcNow;
        ClearAfk(p);
        await db.SaveChangesAsync(cancellationToken);
        var hourUnits = Math.Max(1, (int)Math.Floor(hours));
        if (type == "历练")
        {
            await daily.RecordTaskAsync(wxId, "lianli", hourUnits, cancellationToken);
            await runRing.RecordLilianMinutesAsync(wxId, (int)Math.Floor(elapsed.TotalMinutes), cancellationToken);
        }
        else if (type == "打坐")
            await daily.RecordTaskAsync(wxId, "dazuo", hourUnits, cancellationToken);

        var timeText = $"{(int)elapsed.TotalHours}时{elapsed.Minutes:D2}分";
        var extra = delayNote is null ? "" : $"\n📜{delayNote}";
        if (type == "历练")
        {
            var mapPct = (int)(mapMul * 100 - 100);
            var heartPct = (int)((cultMul - 1) * 100);
            var veinPct = veinBonus;
            var bonusCultPart = cultGain / 3;
            var baseCultPart = cultGain - bonusCultPart;
            return (true, AfkRewardFormatter.FormatLilianSettlement(
                elapsed, maxHours, baseCultPart, bonusCultPart, stoneGain / 2, stoneGain / 2,
                mapPct, heartPct, veinPct, 2, 0, 5, 8, 110, 0,
                cultGain, stoneGain, extra));
        }

        return (true, $"""
            ⏹结束打坐，打坐{timeText}
            🧘🏻‍♂获得感悟：{insightGain}（洞府+灵阵+灵脉加成）
            🟨获得灵石：{stoneGain}{extra}
            """);
    }

    public async Task<bool> MoveMapAsync(string wxId, int mapId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return false;
        var (cdOk, _) = Cooldown.CooldownHelper.TryUse(p, "moveMap", config.Cooldowns.MoveMapSeconds);
        if (!cdOk) return false;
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
            return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌请先结束{p.AfkType}状态");
        p.CurrentMapId = -100;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{p.NickName ?? p.Id.ToString()}\n🗺成功进入【洞府】\n🧘‍♂可以发送【打坐】进行挂机\n👩‍❤‍💋‍👨结缘后可以【@道侣 邀请打坐】进行双人打坐");
    }

    public async Task<string> FormatAttributesAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var flags = PlayerFlagsHelper.Load(p);
        var rootSt = SpiritRootStateHelper.Load(p);
        var rootLabel = rootSt.VariantKey is not null
            ? config.SpiritRoots.Variants.FirstOrDefault(v => v.Key == rootSt.VariantKey)?.Name + "灵根"
            : rootSt.WuxingElement is null
                ? "未觉醒"
                : config.SpiritRoots.Elements.FirstOrDefault(e => e.Key == rootSt.WuxingElement)?.Name + "灵根";
        var body = config.Constitution.Constitutions.FirstOrDefault(t => t.Key == p.ConstitutionKey)?.Name ?? "凡体";
        string partner = "无";
        if (!string.IsNullOrEmpty(p.SpouseWxId))
        {
            var mate = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == p.SpouseWxId, cancellationToken);
            partner = mate?.NickName ?? "道侣";
        }
        string guildName = "无";
        if (p.GuildId is { } gid)
        {
            var g = await db.Guilds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == gid, cancellationToken);
            guildName = g?.Name ?? "仙盟";
        }
        var nobility = string.IsNullOrEmpty(p.NobilityKey)
            ? "无"
            : config.Nobility.Tiers.FirstOrDefault(t => t.Key == p.NobilityKey)?.Name ?? p.NobilityKey;
        var expPct = snap.ExpToNext > 0 ? (int)(snap.Cultivation * 100 / snap.ExpToNext) : 0;
        var tokens = ParseExpeditionTokens(p.ExpeditionJson);
        var rankLine = snap.CombatPower >= 100000 ? "50+" : "100+";
        var charm = flags.CharmValue switch
        {
            >= 500 => "名动四方",
            >= 100 => "小有名气",
            _ => "平平无奇"
        };

        return $"""
            =====🧙人物属性🧙=====
            🦋服名：{ZhengfaTexts.ServerName}
            👤昵称：{snap.NickName ?? "无名"}
            👑天阶：{nobility}
            ♨️称号：{GetTitle(p)}
            👫性别：{flags.Gender switch { "男" => "男", "女" => "女", _ => "未知" }}
            🎎道侣：{partner}
            🌈境界：{snap.RealmName} Lv.{snap.Level}
            📈修为：{snap.Cultivation}({expPct}%)
            🔱灵根：{rootLabel}
            💪体质：{body}
            📜征伐令：{tokens}
            👏战斗力：{snap.CombatPower}
            💹战力排名：{rankLine}
            🩸生命：{snap.MaxHp}/{snap.MaxHp}
            🗡攻击：{snap.Attack}
            🛡防御：{snap.Defense}
            🎯命中：{snap.Hit}
            💨闪避：{snap.Dodge}
            💢暴击：{snap.Crit}
            🪙韧性：{snap.Resilience}
            🧠神识：{p.Insight}
            ⛳排位：{p.Rank3v3Score}
            🏯仙盟：{guildName}
            🎉魅力：{charm}
            🪬UID：{snap.Id}
            ===============
            【升级】【潜能】【心法】【背包】
            """;
    }

    private static string GetTitle(PlayerEntity p) =>
        p.Level >= 140 ? "ʚ天征伐尊ɞ" : p.Level >= 91 ? "ʚ征伐真人ɞ" : "ʚ征伐新秀ɞ";

    private static int ParseExpeditionTokens(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "{}") return 0;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("tokenBonusRemaining", out var t))
                return t.GetInt32();
        }
        catch { /* ignore */ }
        return 0;
    }

    public async Task<string> FormatBackpackAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return ZhengfaTexts.NeedRegister;

        return $"""
            =====🧙背包🧙=====
            🧼灵石：{snap.SpiritStones}
            💰灵晶：{snap.SpiritCrystals}
            💎绑定天晶：{snap.BoundTianJing}
            💎天晶：{snap.TianJing}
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
        var totalPages = (int)Math.Ceiling(maps.Count / (double)perPage);
        page = Math.Clamp(page, 1, Math.Max(1, totalPages));
        var slice = maps.Skip((page - 1) * perPage).Take(perPage);

        var lines = slice.Select(m =>
        {
            var explore = flags.MapExplorePercent.GetValueOrDefault(m.Id.ToString());
            var cleared = flags.MapBossCleared.Contains(m.Id) ? "已通关✅" : "未通关";
            var boss = string.IsNullOrEmpty(m.BossName) ? $"战力{m.BossPower}" : $"BOSS（{m.BossName}）战力：{m.BossPower}";
            var rec = string.IsNullOrEmpty(m.Recommend) ? "" : $"推荐{m.Recommend}";
            return $"{m.Id}.【{m.Name}】{rec}\n{boss}    {cleared}\n探索度：{explore}%";
        });
        return $"""
            =====🧙征伐地图·{ZhengfaTexts.ServerName}服🧙=====
            东倭前线→神魔秘境，通关推进探索度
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
        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == snap.AfkMapId)?.Name ?? "-";
        var cn = snap.AfkStartedAt.Value.ToOffset(TimeSpan.FromHours(8));
        return $"""
            😀你当前状态良好
            🗺你当前正在地图：{map}
            🚀当前正在：{snap.AfkType}
            🕐开始时间：{cn:MM-dd  HH:mm}
            🕐截至现在共：{(int)elapsed.TotalHours}时{elapsed.Minutes:D2}分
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
