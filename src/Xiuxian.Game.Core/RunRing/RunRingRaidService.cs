using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.RunRing;

namespace Xiuxian.Game.Core.RunRing;

/// <summary>跑环讨伐战斗 — 委托统一即时战引擎。</summary>
public sealed class RunRingRaidService(IRealtimeCombatService combat) : IRunRingRaidService
{
    public Task<bool> IsInRaidCombatAsync(string wxId, CancellationToken ct = default) =>
        combat.IsInRunRingTaofaAsync(wxId, ct);

    public Task<(bool Ok, string Reply)> StartRaidAsync(string wxId, CancellationToken ct = default) =>
        combat.StartRunRingTaofaAsync(wxId, ct);

    public Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(string wxId, string input, CancellationToken ct = default) =>
        combat.TryHandleCombatInputAsync(wxId, input, ct);
}
