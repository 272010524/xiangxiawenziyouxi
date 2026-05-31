using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Xiuxian.Game.Core.Battlefield;

/// <summary>
/// 启动时清理进程内已失战斗态的 <see cref="BattlefieldAuxState"/> 残留，并返还异常扣次。
/// 不支持战斗中断恢复；详见 docs/17。
/// </summary>
public sealed class BattlefieldRuntimeRecoveryHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<BattlefieldRuntimeRecoveryHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Data.XiuxianDbContext>();
            var combatStore = scope.ServiceProvider.GetRequiredService<BattlefieldCombatStateStore>();
            var config = scope.ServiceProvider.GetRequiredService<Content.GameConfigStore>();
            var recovered = await BattlefieldRuntimeRecovery.RecoverPlayersAsync(db, combatStore, config, cancellationToken);
            if (recovered > 0)
                logger.LogInformation("Battlefield startup recovery cleared {Count} player(s)", recovered);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Battlefield startup recovery failed");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
