using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Pvp;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Pvp;

public sealed class DuelService(
    XiuxianDbContext db,
    IRealtimeCombatService combat) : IDuelService
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, PendingDuel> Pending = new();

    public async Task<(bool Ok, string Reply)> ChallengeAsync(
        string wxId, long targetUid, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetUid, cancellationToken);
        if (target is null) return (false, "目标 UID 不存在");
        if (target.WxId == wxId) return (false, "不能挑战自己");
        if (!string.IsNullOrEmpty(p.AfkType) || !string.IsNullOrEmpty(target.AfkType))
            return (false, "决斗双方需先结束挂机");
        Pending[wxId] = new PendingDuel { ChallengerWxId = wxId, TargetWxId = target.WxId, TargetUid = targetUid };
        return (true, $"⚔已向 UID{targetUid}【{target.NickName ?? "无名"}】发起决斗，对方【同意决斗】后 A/技能开战");
    }

    public async Task<(bool Ok, string Reply)> AcceptAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var pending = Pending.Values.FirstOrDefault(s => s.TargetWxId == wxId);
        if (pending is null) return (false, "当前无待接受的决斗");
        Pending.TryRemove(pending.ChallengerWxId, out _);
        return await combat.StartDuelFightAsync(pending.ChallengerWxId, pending.TargetWxId, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> AttackAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var (handled, reply) = await combat.TryHandleCombatInputAsync(wxId, "A", cancellationToken);
        if (handled && !string.IsNullOrEmpty(reply))
            return (true, reply);
        return (false, "不在决斗中或请直接发 A / 技能名");
    }

    public Task<(bool Ok, string Reply)> ForfeitAsync(string wxId, CancellationToken cancellationToken = default) =>
        combat.ForfeitAsync(wxId, cancellationToken);

    private sealed class PendingDuel
    {
        public string ChallengerWxId { get; set; } = "";
        public string TargetWxId { get; set; } = "";
        public long TargetUid { get; set; }
    }
}
