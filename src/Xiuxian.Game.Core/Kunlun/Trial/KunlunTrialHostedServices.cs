using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed class KunlunTrialMatchHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<KunlunTrialMatchHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                scope.ServiceProvider.GetRequiredService<IKunlunTrialService>().TickMatchmaking(DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Kunlun trial match tick failed");
            }
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }
}

public sealed class KunlunTrialCombatHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<KunlunTrialCombatHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                scope.ServiceProvider.GetRequiredService<IKunlunTrialCombatService>().Tick(DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Kunlun trial combat tick failed");
            }
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }
}

public sealed class KunlunTrialRuntimeRecoveryHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<KunlunTrialRuntimeRecoveryHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<XiuxianDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<GameConfigStore>();
        var combatStore = scope.ServiceProvider.GetRequiredService<KunlunTrialCombatStore>();
        var n = await KunlunTrialRuntimeRecovery.RecoverPlayersAsync(db, combatStore, config, cancellationToken);
        if (n > 0)
            logger.LogInformation("Kunlun trial runtime recovery cleared {Count} players", n);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
