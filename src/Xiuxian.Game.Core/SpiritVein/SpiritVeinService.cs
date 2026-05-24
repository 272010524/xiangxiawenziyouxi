using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Cave;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.SpiritVein;

public sealed class SpiritVeinService(XiuxianDbContext db, GameConfigStore config) : ISpiritVeinService
{
    public async Task<string> ShowSpiritVeinAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.Level < config.SpiritVeins.MinLevel)
            return $"灵脉争夺需 Lv.{config.SpiritVeins.MinLevel} 开启";
        await EnsureSlotsAsync(cancellationToken);
        var tier = CaveBonusHelper.GetTierForLevel(config, p.Level);
        if (tier is null) return "无适合当前等级的灵脉档位";
        var state = SpiritVeinStateHelper.Load(p);
        SpiritVeinStateHelper.ResetDayIfNeeded(state);
        await TickCrystalsAsync(p, state, tier, cancellationToken);
        var slots = await db.SpiritVeinSlots.AsNoTracking()
            .Where(s => s.TierKey == tier.Key)
            .OrderBy(s => s.SlotIndex)
            .ToListAsync(cancellationToken);
        var lines = slots.Select(s =>
        {
            var holder = string.IsNullOrEmpty(s.HolderNickName) ? "（空）" : s.HolderNickName;
            var mark = s.HolderWxId == wxId ? "★" : "";
            return $"{s.SlotIndex}.{holder}{mark}";
        });
        var occupied = state.OccupiedTier is null
            ? "未占据据点"
            : $"已占据【{config.SpiritVeins.Tiers.FirstOrDefault(t => t.Key == state.OccupiedTier)?.Name ?? state.OccupiedTier}】#{state.OccupiedSlot}";
        var hour = SpiritVeinStateHelper.ContestHour();
        var open = hour >= config.SpiritVeins.ContestHourStart && hour < config.SpiritVeins.ContestHourEnd;
        return $"""
            =====⛰灵脉争夺⛰=====
            档位：{tier.Name}（{tier.MinLevel}-{tier.MaxLevel}级）
            争夺时段：{config.SpiritVeins.ContestHourStart}:00-{config.SpiritVeins.ContestHourEnd}:00（当前{(open ? "开放" : "休战")}）
            {occupied}  挂机+{tier.AfkBonusPercent}%
            💎本日晶魄：{state.CrystalTotal}（{tier.CrystalPerMinute}/分）
            次数：{config.SpiritVeins.DailyAttempts - state.AttemptsUsed}/{config.SpiritVeins.DailyAttempts}
            ---- 据点 ----
            {string.Join("\n", lines)}
            =================
            【争夺#编号】【灵脉排行】
            """;
    }

    public async Task<(bool Ok, string Reply)> ContendSlotAsync(
        string wxId, int slotIndex, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.Level < config.SpiritVeins.MinLevel)
            return (false, $"需要 Lv.{config.SpiritVeins.MinLevel}");
        var hour = SpiritVeinStateHelper.ContestHour();
        if (hour < config.SpiritVeins.ContestHourStart || hour >= config.SpiritVeins.ContestHourEnd)
            return (false, $"争夺仅在 {config.SpiritVeins.ContestHourStart}:00-{config.SpiritVeins.ContestHourEnd}:00 开放");
        var tier = CaveBonusHelper.GetTierForLevel(config, p.Level);
        if (tier is null) return (false, "当前等级无对应灵脉档位");
        if (slotIndex < 1 || slotIndex > tier.Slots) return (false, $"编号 1-{tier.Slots}");
        await EnsureSlotsAsync(cancellationToken);
        var state = SpiritVeinStateHelper.Load(p);
        SpiritVeinStateHelper.ResetDayIfNeeded(state);
        if (state.AttemptsUsed >= config.SpiritVeins.DailyAttempts)
            return (false, "今日争夺次数已用完");
        var slot = await db.SpiritVeinSlots.FirstOrDefaultAsync(
            s => s.TierKey == tier.Key && s.SlotIndex == slotIndex, cancellationToken);
        if (slot is null) return (false, "据点不存在");
        var myPower = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        long defenderPower = tier.DefenderPower;
        string? defeatedWx = null;
        if (!string.IsNullOrEmpty(slot.HolderWxId))
        {
            if (slot.HolderWxId == wxId) return (false, "你已占据该据点");
            var holder = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == slot.HolderWxId, cancellationToken);
            defenderPower = holder is null
                ? tier.DefenderPower
                : AttributeCalculator.ToSnapshot(holder, config.GetExpToNext(holder.Level), config).CombatPower;
            defeatedWx = slot.HolderWxId;
        }
        state.AttemptsUsed++;
        if (myPower < defenderPower)
        {
            SpiritVeinStateHelper.Save(p, state);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return (false, $"⚔争夺失败 战力{myPower}/{defenderPower}");
        }
        if (!string.IsNullOrEmpty(defeatedWx))
            await ReleaseHolderAsync(defeatedWx, tier.Key, slotIndex, cancellationToken);
        if (state.OccupiedTier is not null && state.OccupiedSlot is not null)
            await ReleaseHolderAsync(wxId, state.OccupiedTier, state.OccupiedSlot.Value, cancellationToken);
        slot.HolderWxId = wxId;
        slot.HolderPlayerId = p.Id;
        slot.HolderNickName = p.NickName ?? p.Id.ToString();
        state.OccupiedTier = tier.Key;
        state.OccupiedSlot = slotIndex;
        state.LastCrystalTick = DateTimeOffset.UtcNow;
        SpiritVeinStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🏆占据【{tier.Name}】#{slotIndex}！挂机经验+{tier.AfkBonusPercent}%");
    }

    public async Task<string> LeaderboardAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var tier = CaveBonusHelper.GetTierForLevel(config, p.Level);
        if (tier is null) return "无对应灵脉档位";
        await EnsureSlotsAsync(cancellationToken);
        var holders = await db.SpiritVeinSlots.AsNoTracking()
            .Where(s => s.TierKey == tier.Key && s.HolderWxId != null)
            .OrderBy(s => s.SlotIndex)
            .ToListAsync(cancellationToken);
        if (holders.Count == 0) return $"【{tier.Name}】暂无占据者";
        var lines = new List<string>();
        var rank = 1;
        foreach (var s in holders)
        {
            var pl = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == s.HolderWxId, cancellationToken);
            var power = pl is null ? 0 : AttributeCalculator.ToSnapshot(pl, config.GetExpToNext(pl.Level), config).CombatPower;
            lines.Add($"{rank}.【{s.HolderNickName}】据点#{s.SlotIndex} 战力{power}");
            rank++;
        }
        return $"""
            =====⛰{tier.Name}排行⛰=====
            {string.Join("\n", lines)}
            =================
            """;
    }

    public async Task<int> GetPlayerAfkBonusPercentAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null || p.Level < config.SpiritVeins.MinLevel) return 0;
        var state = SpiritVeinStateHelper.Load(p);
        if (state.OccupiedTier is null) return 0;
        var tier = config.SpiritVeins.Tiers.FirstOrDefault(t => t.Key == state.OccupiedTier);
        if (tier is null) return 0;
        var slot = await db.SpiritVeinSlots.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TierKey == state.OccupiedTier && s.SlotIndex == state.OccupiedSlot, cancellationToken);
        return slot?.HolderWxId == wxId ? tier.AfkBonusPercent : 0;
    }

    private async Task TickCrystalsAsync(
        PlayerEntity p, SpiritVeinPlayerState state, SpiritVeinTierDef tier, CancellationToken ct)
    {
        if (state.OccupiedTier != tier.Key || state.OccupiedSlot is null) return;
        var slot = await db.SpiritVeinSlots.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TierKey == tier.Key && s.SlotIndex == state.OccupiedSlot, ct);
        if (slot?.HolderWxId != p.WxId) return;
        var now = DateTimeOffset.UtcNow;
        var from = state.LastCrystalTick ?? now;
        var minutes = (int)(now - from).TotalMinutes;
        if (minutes < 1) return;
        state.CrystalTotal += minutes * tier.CrystalPerMinute;
        state.LastCrystalTick = now;
        var tracked = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.WxId, ct);
        if (tracked is not null)
        {
            SpiritVeinStateHelper.Save(tracked, state);
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task ReleaseHolderAsync(string wxId, string tierKey, int slotIndex, CancellationToken ct)
    {
        var slot = await db.SpiritVeinSlots.FirstOrDefaultAsync(
            s => s.TierKey == tierKey && s.SlotIndex == slotIndex && s.HolderWxId == wxId, ct);
        if (slot is null) return;
        slot.HolderWxId = null;
        slot.HolderPlayerId = null;
        slot.HolderNickName = null;
        var holder = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (holder is not null)
        {
            var st = SpiritVeinStateHelper.Load(holder);
            if (st.OccupiedTier == tierKey && st.OccupiedSlot == slotIndex)
            {
                st.OccupiedTier = null;
                st.OccupiedSlot = null;
                SpiritVeinStateHelper.Save(holder, st);
            }
        }
    }

    private async Task EnsureSlotsAsync(CancellationToken ct)
    {
        foreach (var tier in config.SpiritVeins.Tiers)
        {
            for (var i = 1; i <= tier.Slots; i++)
            {
                var exists = await db.SpiritVeinSlots.AnyAsync(
                    s => s.TierKey == tier.Key && s.SlotIndex == i, ct);
                if (exists) continue;
                db.SpiritVeinSlots.Add(new SpiritVeinSlotEntity
                {
                    TierKey = tier.Key,
                    SlotIndex = i
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }
}
