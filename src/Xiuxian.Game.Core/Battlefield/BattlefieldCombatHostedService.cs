using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldCombatHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<BattlefieldCombatHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var combat = scope.ServiceProvider.GetRequiredService<BattlefieldCombatService>();
                combat.Tick(DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Battlefield combat tick failed");
            }
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }
}
