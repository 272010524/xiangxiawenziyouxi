using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Abstractions.World;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Guild;

namespace Xiuxian.Game.Core.Hosted;

public static class GameScheduleBackgroundTickRunner
{
    public static async Task<bool> RunAsync(
        IServiceScope scope,
        IReadOnlyList<BackgroundTickDef> ticks,
        ActivityBroadcastState state,
        ILogger logger,
        CancellationToken ct)
    {
        if (ticks.Count == 0) return false;
        var now = DateTimeOffset.UtcNow;
        var dirty = false;

        foreach (var tick in ticks)
        {
            if (!tick.Enabled || string.IsNullOrWhiteSpace(tick.Kind))
                continue;
            if (!GameScheduleBackgroundTickKinds.All.Contains(tick.Kind))
            {
                logger.LogWarning("游戏日历：未知 backgroundTick kind={Kind}", tick.Kind);
                continue;
            }
            if (!ScheduleIntervalEvaluator.ShouldRun(tick.IntervalMinutes, tick.Kind, now, state.LastTickUtcByKind))
                continue;

            try
            {
                var ran = await ExecuteKindAsync(scope, tick.Kind, logger, ct);
                if (ran)
                {
                    state.LastTickUtcByKind[tick.Kind] = now;
                    dirty = true;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "游戏日历 backgroundTick 异常 kind={Kind}", tick.Kind);
            }
        }

        return dirty;
    }

    private static async Task<bool> ExecuteKindAsync(
        IServiceScope scope,
        string kind,
        ILogger logger,
        CancellationToken ct)
    {
        switch (kind)
        {
            case GameScheduleBackgroundTickKinds.HeavenlyCourt:
                await scope.ServiceProvider.GetRequiredService<IHeavenlyCourtWarService>()
                    .ProcessTickAsync(ct);
                return true;
            case GameScheduleBackgroundTickKinds.WorldBoss:
                var spawned = await scope.ServiceProvider.GetRequiredService<IWorldBossService>()
                    .TickSpawnAsync(ct);
                if (spawned)
                    logger.LogInformation("世界BOSS 已刷新并广播征伐战报");
                return true;
            case GameScheduleBackgroundTickKinds.GuildWar:
                var stateStore = scope.ServiceProvider.GetRequiredService<GuildWarStateStore>();
                var season = stateStore.Load();
                if (!GuildWarSeasonTickHelper.ShouldRunSeasonBattle(season))
                    return false;
                await scope.ServiceProvider.GetRequiredService<IGuildWarService>()
                    .ProcessSeasonTickAsync(ct);
                logger.LogInformation("仙盟战赛季匹配已执行");
                return true;
            case GameScheduleBackgroundTickKinds.CharmWeekly:
                await scope.ServiceProvider.GetRequiredService<ICharmService>()
                    .ProcessWeeklyTickAsync(ct);
                return true;
            default:
                return false;
        }
    }
}
