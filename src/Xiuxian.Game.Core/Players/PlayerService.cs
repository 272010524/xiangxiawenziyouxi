using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Core.Cave;
using Xiuxian.Game.Core.HeartMethods;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

public sealed class PlayerService(
    XiuxianDbContext db,
    GameConfigStore config,
    IDailyService daily,
    ISpiritVeinService spiritVein,
    IEndgameService endgame,
    IRunRingService runRing) : IPlayerService
{
    public async Task<PlayerSnapshot?> GetByWxIdAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is null ? null : AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
    }

    public async Task<(bool Created, PlayerSnapshot Player, string? Error)> RegisterAsync(
        string wxId, string? nickName, CancellationToken cancellationToken = default)
    {
        var existing = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (existing is not null)
            return (false, AttributeCalculator.ToSnapshot(existing, config.GetExpToNext(existing.Level)), "已注册");

        var now = DateTimeOffset.UtcNow;
        var entity = new PlayerEntity
        {
            WxId = wxId,
            NickName = nickName,
            Level = 1,
            RealmName = config.GetRealmName(1),
            Cultivation = 0,
            SpiritStones = 1000,
            UnallocatedPotential = 2,
            CurrentMapId = 1,
            InventoryJson = """{"lingcao":30,"xuantie":15}""",
            Energy = 100,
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
        if (p is null) return (false, "请先发送【注册】");

        var maxLevel = await endgame.GetMaxLevelAsync(wxId, cancellationToken);
        if (p.Level >= maxLevel)
        {
            var cap = await endgame.GetLevelCapMessageAsync(wxId, cancellationToken);
            return (false, cap ?? "已达当前境界等级上限，请【飞升境界】查看突破。");
        }

        var need = config.GetExpToNext(p.Level);
        if (p.Cultivation < need)
            return (false, $"修为不足：{p.Cultivation}/{need}，请继续历练。");

        p.Cultivation -= need;
        p.Level++;
        p.RealmName = config.GetRealmName(p.Level);
        p.UnallocatedPotential += 2;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level));
        return (true, $"""
            🧨恭喜升级成功!
            👑境界:{snap.RealmName} Lv.{snap.Level}
            🪫潜能+2（剩余未分配{snap.UnallocatedPotential}）
            🥗修为：{snap.Cultivation}/{snap.ExpToNext}
            💪战力：{snap.CombatPower}
            """);
    }

    public async Task<(bool Success, string? Reply)> StartAfkAsync(
        string wxId, string afkType, int? mapId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");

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
        var mapName = config.Maps.Maps.FirstOrDefault(m => m.Id == p.AfkMapId)?.Name ?? "洞府";
        return (true, afkType == "历练"
            ? $"⏱已开始【历练】地图【{mapName}】，上限{maxH}小时。发送【结束历练】结算。"
            : $"⏱已开始【打坐】，上限{maxH}小时。发送【结束打坐】结算。");
    }

    public async Task<(bool Success, string? Reply)> EndAfkAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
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
            return (false, "不足1分钟，无任何收益。");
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
        long cultGain = (long)(baseCult * hours * mapMul * cultMul * nobleBonus);
        long stoneGain = (long)(baseStone * hours * mapMul);
        long insightGain = 0;
        if (type == "打坐")
        {
            var (_, _, _, heartMul) = HeartMethodStateHelper.SumBonuses(p, config);
            insightGain = (long)(baseInsight * hours * insightMul * (1 + heartMul));
            p.Insight += insightGain;
        }

        p.Cultivation += cultGain;
        p.SpiritStones += stoneGain;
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
        if (type == "历练")
        {
            return (true, $"""
                ⏹结束历练，历练{timeText}(上限{maxHours}小时)
                🧘🏻‍♂获得修为：{cultGain}
                🟨获得灵石：{stoneGain}
                📖地图加成：{(int)(mapMul * 100 - 100)}%
                """);
        }

        return (true, $"""
            ⏹结束打坐，打坐{timeText}
            🧘🏻‍♂获得感悟：{insightGain}（洞府+灵阵+灵脉加成）
            🟨获得灵石：{stoneGain}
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

    public async Task<string> FormatAttributesAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return "请先发送【注册】。";

        return $"""
            =====🧙人物属性🧙=====
            🆔UID：{snap.Id}
            🍓昵称：{snap.NickName ?? "无名"}
            🧚‍♂境界：{snap.RealmName} Lv.{snap.Level}
            🥗修为：{snap.Cultivation}/{snap.ExpToNext}
            💪战斗力：{snap.CombatPower}
            🩸生命：{snap.MaxHp}/{snap.MaxHp}
            🗡攻击：{snap.Attack}
            🛡防御：{snap.Defense}
            🎯命中：{snap.Hit}
            💨闪避：{snap.Dodge}
            💢暴击：{snap.Crit}
            🗿韧性：{snap.Resilience}
            🪫未分配潜能：{snap.UnallocatedPotential}
            ===============
            【升级】修为足够时升级
            【背包】查看货币
            """;
    }

    public async Task<string> FormatBackpackAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return "请先【注册】。";

        return $"""
            =====🧙背包🧙=====
            🧼灵石：{snap.SpiritStones}
            💰灵晶：{snap.SpiritCrystals}
            💎绑定天晶：{snap.BoundTianJing}
            💎天晶：{snap.TianJing}
            =================
            【兑换灵晶#数量】11000灵石=1灵晶（待开放）
            """;
    }

    public async Task<string> FormatMapListAsync(string wxId, int page, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return "请先【注册】。";

        var perPage = Math.Max(1, config.Maps.PerPage);
        var maps = config.Maps.Maps.OrderBy(m => m.Id).ToList();
        var totalPages = (int)Math.Ceiling(maps.Count / (double)perPage);
        page = Math.Clamp(page, 1, Math.Max(1, totalPages));
        var slice = maps.Skip((page - 1) * perPage).Take(perPage);

        var lines = slice.Select(m =>
            $"{m.Id}.【{m.Name}】推荐{m.Recommend} BOSS战力{m.BossPower} {(snap.CurrentMapId == m.Id ? "📍当前" : "")}");
        return $"""
            =====🧙地图大全 第{page}/{totalPages}页🧙=====
            {string.Join("\n", lines)}
            ===============
            【移动地图#编号】进入地图
            【历练】当前地图挂机
            【地图#页码】翻页
            """;
    }

    public async Task<string> FormatStatusAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var snap = await GetByWxIdAsync(wxId, cancellationToken);
        if (snap is null) return "请先【注册】。";

        if (string.IsNullOrEmpty(snap.AfkType) || snap.AfkStartedAt is null)
            return "当前无挂机。可【历练】或【打坐】。";

        var elapsed = DateTimeOffset.UtcNow - snap.AfkStartedAt.Value;
        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == snap.AfkMapId)?.Name ?? "-";
        return $"""
            =====🧙状态🧙=====
            挂机类型：{snap.AfkType}
            地图：{map}
            已进行：{(int)elapsed.TotalHours}时{elapsed.Minutes:D2}分
            上限：{config.ExpLevels.MaxAfkHours}小时
            ===============
            发送【结束{snap.AfkType}】结算收益
            """;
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
