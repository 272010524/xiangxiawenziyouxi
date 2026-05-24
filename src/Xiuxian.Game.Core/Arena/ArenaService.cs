using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Arena;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Pvp;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Arena;

public sealed class ArenaService(XiuxianDbContext db, GameConfigStore config) : IArenaService
{
    public Task<string> ShowArenaHelpAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult($"""
            =====比武场=====
            入场费{config.Arena.EntryCostStones}灵石，场内可【挑战#UID】
            胜+修为，败掉{config.Arena.LoseStoneLossPercent}%灵石
            场内PK不计红名
            领域/神技在比武场生效（【领域开】【查看体质】）
            【进入比武场】【退出比武场】
            """);

    public async Task<(bool Ok, string Reply)> EnterArenaAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.InArena) return (false, "已在比武场中");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, "请先结束挂机");
        if (p.SpiritStones < config.Arena.EntryCostStones)
            return (false, $"需要灵石×{config.Arena.EntryCostStones}");
        p.SpiritStones -= config.Arena.EntryCostStones;
        p.InArena = true;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🎟消耗{config.Arena.EntryCostStones}灵石，已进入比武场！可【挑战#对方UID】");
    }

    public async Task<(bool Ok, string Reply)> LeaveArenaAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!p.InArena) return (false, "不在比武场");
        p.InArena = false;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "已退出比武场。");
    }

    public async Task<(bool Ok, string Reply)> ChallengePlayerAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!p.InArena) return (false, "请先【进入比武场】");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetPlayerId, cancellationToken);
        if (target is null) return (false, "对手不存在");
        if (target.WxId == wxId) return (false, "不能挑战自己");
        if (!target.InArena) return (false, "对方不在比武场");
        var atkPower = (long)(AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower
            * ConstitutionStateHelper.GetCombatPowerMultiplier(p, config));
        var defPower = (long)(AttributeCalculator.ToSnapshot(target, config.GetExpToNext(target.Level), config).CombatPower
            * ConstitutionStateHelper.GetCombatPowerMultiplier(target, config));
        var win = atkPower >= defPower * Random.Shared.NextDouble() * 0.15 + defPower * 0.92;
        if (win)
        {
            p.Cultivation += config.Arena.WinCultivation;
            var loot = Math.Max(1, target.SpiritStones * config.Arena.WinStonesLootPercent / 100);
            target.SpiritStones -= loot;
            p.SpiritStones += loot;
            if (!config.Arena.NoRedNamePenalty)
                PvpService.AddRedNameOnKill(p);
            target.InArena = false;
            p.UpdatedAt = target.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return (true, $"⚔击败【{target.NickName ?? target.Id.ToString()}】！修为+{config.Arena.WinCultivation} 缴获灵石{loot}");
        }
        var loss = Math.Max(1, p.SpiritStones * config.Arena.LoseStoneLossPercent / 100);
        p.SpiritStones -= loss;
        p.InArena = false;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⚰不敌对手，失去灵石{loss}并退出比武场");
    }
}
