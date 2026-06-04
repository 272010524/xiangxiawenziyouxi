using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun;

public sealed class KunlunCultivationRoomService(
    XiuxianDbContext db,
    GameConfigStore config,
    ISpiritVeinService spiritVein,
    ICharmService charm) : IKunlunCultivationRoomService
{
    private KunlunCultivationRoomConfigFile Rules => config.KunlunCultivationRoom;

    public Task<string> ShowMenuAsync(string wxId, CancellationToken ct = default)
    {
        if (!config.IsKunlunCultivationRoomActive)
            return Task.FromResult("❌昆仑修炼室未激活");
        return Task.FromResult($"""
            =====🧘昆仑山修炼室🧘=====
            入场：{Rules.EntryCrystalCost}灵晶
            修炼：{Rules.CrystalPerHour}灵晶/小时（基础修为{Rules.BaseCultivationPerHour:N0}/时，等同历练{Rules.ReferenceMapId}图×2）
            单次最长：{Rules.MaxHoursPerSession}小时；>{Rules.DualAutoDelayTokenAfterHours}小时自动消耗延时令
            洞府/灵阵/灵脉/心法/魅力加成继承；双人取较高洞府感悟与熟练度加成（无双修倍率）
            与历练/打坐/采药/挖矿互斥
            =================
            【移动修炼室】进入（可选【移动修炼室#编号】）
            【修炼#1-24】须先入场
            【结束修炼】结算
            【邀请双人修炼】须道侣且双方在场
            【@道侣 同意修炼】接受邀请
            【结束双人修炼】【领取双人修炼】
            """);
    }

    public async Task<(bool Ok, string Reply)> EnterRoomAsync(string wxId, int roomSlot, CancellationToken ct = default)
    {
        if (!config.IsKunlunCultivationRoomActive) return (false, "❌昆仑修炼室未激活");
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        if (Rules.RedNameBlocked && p.RedName >= KunlunCultivationRoomTexts.RedNameBlockThreshold)
            return (false, "❌红名状态无法进入修炼室");
        var flags = PlayerFlagsHelper.Load(p);
        var room = flags.KunlunRoom ?? new KunlunCultivationRoomState();
        if (room.InRoom) return (false, "❌已在修炼室中");
        var busy = KunlunCultivationActivityGuard.ValidateIdle(p, flags);
        if (busy is not null) return (false, busy);
        if (p.SpiritCrystals < Rules.EntryCrystalCost)
            return (false, $"❌灵晶不足，入场需要{Rules.EntryCrystalCost}");
        p.SpiritCrystals -= Rules.EntryCrystalCost;
        room.InRoom = true;
        room.RoomSlot = Math.Max(1, roomSlot);
        room.EnteredAtUtc = DateTimeOffset.UtcNow;
        flags.KunlunRoom = room;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"""
            🗺已进入昆仑修炼室#{room.RoomSlot}
            消耗灵晶×{Rules.EntryCrystalCost}
            【修炼#小时】开始（{Rules.CrystalPerHour}灵晶/时预扣）
            """);
    }

    public async Task<(bool Ok, string Reply)> StartCultivateAsync(string wxId, int hours, CancellationToken ct = default)
    {
        if (!config.IsKunlunCultivationRoomActive) return (false, "❌昆仑修炼室未激活");
        if (hours < Rules.MinBillableHours || hours > Rules.MaxHoursPerSession)
            return (false, $"❌修炼时长请填写{Rules.MinBillableHours}-{Rules.MaxHoursPerSession}小时");
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var flags = PlayerFlagsHelper.Load(p);
        var room = flags.KunlunRoom;
        if (room is null || !room.InRoom) return (false, "❌请先【移动修炼室】入场");
        if (p.AfkType == KunlunCultivationRoomTexts.AfkType)
            return (false, "❌已在修炼中，【结束修炼】后再开");
        var busy = KunlunCultivationActivityGuard.ValidateIdle(p, flags);
        if (busy is not null) return (false, busy);

        var maxHours = config.ExpLevels.MaxAfkHours;
        var usedDelay = false;
        if (hours > Rules.DualAutoDelayTokenAfterHours)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            if (InventoryHelper.Get(inv, "delay_token") < 1)
                return (false, $"❌超过{Rules.DualAutoDelayTokenAfterHours}小时需延时令×1");
            InventoryHelper.TryConsume(inv, new Dictionary<string, int> { ["delay_token"] = 1 });
            InventoryHelper.Save(p, inv);
            usedDelay = true;
            maxHours = config.ExpLevels.MaxAfkHoursWithDelayToken;
            flags.AfkExtendedHours = true;
        }
        if (hours > maxHours)
            return (false, $"❌最长修炼{maxHours}小时");

        var hourCost = Rules.CrystalPerHour * hours;
        if (p.SpiritCrystals < hourCost)
            return (false, $"❌灵晶不足，需要{hourCost}（{Rules.CrystalPerHour}×{hours}）");

        p.SpiritCrystals -= hourCost;
        room.PlannedHours = hours;
        room.UsedDelayToken = usedDelay;
        flags.KunlunRoom = room;
        PlayerFlagsHelper.Save(p, flags);
        p.AfkType = KunlunCultivationRoomTexts.AfkType;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        p.AfkMapId = null;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var delayNote = usedDelay ? "（已自动消耗延时令，上限24h）" : "";
        return (true, $"""
            ✈开始昆仑修炼{hours}小时{delayNote}
            预扣灵晶×{hourCost}
            【结束修炼】提前结算（不足1小时按1小时计）
            """);
    }

    public async Task<(bool Ok, string Reply)> EndCultivateAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        if (p.AfkType != KunlunCultivationRoomTexts.AfkType || p.AfkStartedAt is null)
            return (false, "❌当前未在昆仑修炼");
        var reply = await SettleAndClearAsync(p, notifyPartnerEarlyEnd: true, ct);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, reply);
    }

    public async Task<(bool Ok, string Reply)> InviteDualAsync(string wxId, string? targetWxId, CancellationToken ct = default)
    {
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var room = flags.KunlunRoom;
        if (room is null || !room.InRoom) return (false, "❌请先进入修炼室");
        if (Rules.DualRequiresPartner && string.IsNullOrEmpty(p.PartnerWxId))
            return (false, "❌对方不是你道侣");
        var partnerWx = targetWxId ?? p.PartnerWxId;
        if (string.IsNullOrEmpty(partnerWx))
            return (false, "❌请 @道侣 或指定对方");
        if (!string.Equals(partnerWx, p.PartnerWxId, StringComparison.Ordinal))
            return (false, "❌只能邀请道侣双人修炼");
        var mate = await db.Players.FirstOrDefaultAsync(x => x.WxId == partnerWx, ct);
        if (mate is null) return (false, "❌道侣不存在");
        var mateFlags = PlayerFlagsHelper.Load(mate);
        var mateRoom = mateFlags.KunlunRoom;
        if (mateRoom is null || !mateRoom.InRoom)
            return (false, "❌对方并未移动到修炼室");
        if (mateRoom.DualInviteFromWxId is not null)
            return (false, "❌对方已有待处理的双修邀请");
        mateRoom.DualInviteFromWxId = wxId;
        mateFlags.KunlunRoom = mateRoom;
        PlayerFlagsHelper.Save(mate, mateFlags);
        await db.SaveChangesAsync(ct);
        return (true, $"🆗已向【{mate.NickName ?? "道侣"}】发出双人修炼邀请，请对方【同意修炼】");
    }

    public async Task<(bool Ok, string Reply)> AcceptDualAsync(string wxId, string? inviterWxId, CancellationToken ct = default)
    {
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var room = flags.KunlunRoom;
        if (room is null || !room.InRoom) return (false, "❌请先进入修炼室");
        var fromWx = inviterWxId ?? room.DualInviteFromWxId;
        if (string.IsNullOrEmpty(fromWx)) return (false, "❌暂无双修邀请");
        var inviter = await db.Players.FirstOrDefaultAsync(x => x.WxId == fromWx, ct);
        if (inviter is null) return (false, "❌邀请方已失效");
        if (!string.Equals(p.PartnerWxId, fromWx, StringComparison.Ordinal)
            || !string.Equals(inviter.PartnerWxId, wxId, StringComparison.Ordinal))
            return (false, "❌对方不是你道侣");
        var invFlags = PlayerFlagsHelper.Load(inviter);
        var invRoom = invFlags.KunlunRoom;
        if (invRoom is null || !invRoom.InRoom) return (false, "❌对方并未在修炼室");
        room.DualActive = true;
        room.DualPartnerWxId = fromWx;
        room.DualInviteFromWxId = null;
        invRoom.DualActive = true;
        invRoom.DualPartnerWxId = wxId;
        invRoom.DualInviteFromWxId = null;
        flags.KunlunRoom = room;
        invFlags.KunlunRoom = invRoom;
        PlayerFlagsHelper.Save(p, flags);
        PlayerFlagsHelper.Save(inviter, invFlags);
        await db.SaveChangesAsync(ct);
        return (true, $"🧘与【{inviter.NickName ?? "道侣"}】开始双人修炼（取较高洞府加成，无双修倍率）");
    }

    public async Task<(bool Ok, string Reply)> EndDualAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var room = flags.KunlunRoom;
        if (room is null || !room.DualActive) return (false, "❌未在双人修炼中");
        await ClearDualLinkAsync(p, flags, room, ct);
        return (true, "⏹已结束双人修炼链接（个人修炼可继续至【结束修炼】）");
    }

    public async Task<(bool Ok, string Reply)> ClaimDualAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var room = flags.KunlunRoom;
        if (room is null || !room.PartnerEndedEarly || room.PartnerSettledHours <= 0)
            return (false, "❌暂无可领取的双人修炼时长");
        if (p.AfkType == KunlunCultivationRoomTexts.AfkType)
            return (false, "❌请先【结束修炼】再领取");
        var mate = string.IsNullOrEmpty(room.DualPartnerWxId)
            ? null
            : await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == room.DualPartnerWxId, ct);
        var vein = await spiritVein.GetPlayerAfkBonusPercentAsync(wxId, ct);
        var charmMul = 1.0 + await charm.GetCultivationBonusPercentAsync(wxId, ct) / 100.0;
        var elapsed = TimeSpan.FromHours(room.PartnerSettledHours);
        var settle = KunlunCultivationRoomCalculator.Settle(p, mate, room, Rules, config, elapsed, vein, charmMul);
        p.Cultivation += settle.Cultivation;
        if (settle.Insight > 0) p.Insight += settle.Insight;
        KunlunCultivationRoomCalculator.ApplySkillProficiency(p, settle.SkillProficiencyTotal);
        room.PartnerEndedEarly = false;
        room.PartnerSettledHours = 0;
        flags.KunlunRoom = room;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"""
            🆗领取双人修炼收益（道友提前结束，有效{settle.BillableHours}小时）
            🧘修为+{settle.Cultivation}
            🧠感悟+{settle.Insight}
            🎓熟练度经验+{settle.SkillProficiencyTotal}
            """);
    }

    internal async Task<string> SettleAndClearAsync(
        PlayerEntity p, bool notifyPartnerEarlyEnd, CancellationToken ct)
    {
        var flags = PlayerFlagsHelper.Load(p);
        var room = flags.KunlunRoom ?? new KunlunCultivationRoomState();
        var elapsed = DateTimeOffset.UtcNow - (p.AfkStartedAt ?? DateTimeOffset.UtcNow);
        var maxHours = room.UsedDelayToken
            ? config.ExpLevels.MaxAfkHoursWithDelayToken
            : config.ExpLevels.MaxAfkHours;
        if (elapsed > TimeSpan.FromHours(maxHours))
            elapsed = TimeSpan.FromHours(maxHours);

        PlayerEntity? partner = null;
        if (room.DualActive && !string.IsNullOrEmpty(room.DualPartnerWxId))
            partner = await db.Players.FirstOrDefaultAsync(x => x.WxId == room.DualPartnerWxId, ct);

        var vein = await spiritVein.GetPlayerAfkBonusPercentAsync(p.WxId, ct);
        var charmMul = 1.0 + await charm.GetCultivationBonusPercentAsync(p.WxId, ct) / 100.0;
        var settle = KunlunCultivationRoomCalculator.Settle(p, partner, room, Rules, config, elapsed, vein, charmMul);

        if (elapsed.TotalMinutes < 1)
        {
            ClearSession(p, flags, room);
            return "❌修炼不足1分钟，无收益";
        }

        p.Cultivation += settle.Cultivation;
        if (settle.Insight > 0) p.Insight += settle.Insight;
        KunlunCultivationRoomCalculator.ApplySkillProficiency(p, settle.SkillProficiencyTotal);

        if (notifyPartnerEarlyEnd && partner is not null && room.DualActive)
        {
            var mateFlags = PlayerFlagsHelper.Load(partner);
            var mateRoom = mateFlags.KunlunRoom ?? new KunlunCultivationRoomState();
            if (partner.AfkType == KunlunCultivationRoomTexts.AfkType)
            {
                mateRoom.PartnerEndedEarly = true;
                mateRoom.PartnerSettledHours = settle.BillableHours;
                mateFlags.KunlunRoom = mateRoom;
                PlayerFlagsHelper.Save(partner, mateFlags);
            }
            await ClearDualLinkAsync(p, flags, room, ct, partner, mateFlags, mateRoom);
        }

        var wasDual = room.DualActive;
        var planned = room.PlannedHours;
        ClearSession(p, flags, room);
        var dualTag = wasDual ? "（双人·高洞府加成）" : "";
        return $"""
            ⏹结束昆仑修炼{FormatDuration(elapsed)}{dualTag}
            有效{settle.BillableHours}小时（预计划{planned}小时）
            🧘修为+{settle.Cultivation}
            🧠感悟+{settle.Insight}
            🎓熟练度经验+{settle.SkillProficiencyTotal}
            洞府档Lv{settle.EffectiveCaveLevel} 加成×{settle.CultMul:F2}
            """;
    }

    private void ClearSession(PlayerEntity p, PlayerFlagsState flags, KunlunCultivationRoomState room)
    {
        p.AfkType = null;
        p.AfkStartedAt = null;
        p.AfkMapId = null;
        room.InRoom = false;
        room.PlannedHours = 0;
        room.UsedDelayToken = false;
        room.DualActive = false;
        room.DualPartnerWxId = null;
        room.DualInviteFromWxId = null;
        room.PartnerEndedEarly = false;
        room.PartnerSettledHours = 0;
        flags.AfkExtendedHours = false;
        flags.KunlunRoom = room;
        PlayerFlagsHelper.Save(p, flags);
    }

    private async Task ClearDualLinkAsync(
        PlayerEntity p, PlayerFlagsState flags, KunlunCultivationRoomState room, CancellationToken ct,
        PlayerEntity? partner = null, PlayerFlagsState? mateFlags = null, KunlunCultivationRoomState? mateRoom = null)
    {
        room.DualActive = false;
        room.DualPartnerWxId = null;
        room.DualInviteFromWxId = null;
        flags.KunlunRoom = room;
        PlayerFlagsHelper.Save(p, flags);
        partner ??= string.IsNullOrEmpty(room.DualPartnerWxId)
            ? null
            : await db.Players.FirstOrDefaultAsync(x => x.WxId == room.DualPartnerWxId, ct);
        if (partner is null) return;
        mateFlags ??= PlayerFlagsHelper.Load(partner);
        mateRoom ??= mateFlags.KunlunRoom ?? new KunlunCultivationRoomState();
        mateRoom.DualActive = false;
        mateRoom.DualPartnerWxId = null;
        mateRoom.DualInviteFromWxId = null;
        mateFlags.KunlunRoom = mateRoom;
        PlayerFlagsHelper.Save(partner, mateFlags);
        await db.SaveChangesAsync(ct);
    }

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);

    private string? LevelError(PlayerEntity p) =>
        p.Level < config.Kunlun.MinPlayerLevel ? $"需 Lv.{config.Kunlun.MinPlayerLevel}" : null;

    private static string FormatDuration(TimeSpan t) =>
        $"{(int)t.TotalHours}时{t.Minutes:D2}分";
}

internal static class KunlunCultivationActivityGuard
{
    public static string? ValidateIdle(PlayerEntity p, PlayerFlagsState flags)
    {
        if (!string.IsNullOrEmpty(p.AfkType) && p.AfkType != KunlunCultivationRoomTexts.AfkType)
            return $"❌请先结束【{p.AfkType}】";
        if (flags.TimedHerb is not null) return "❌请先结束采药";
        if (flags.TimedMine is not null) return "❌请先结束挖矿";
        return null;
    }
}
