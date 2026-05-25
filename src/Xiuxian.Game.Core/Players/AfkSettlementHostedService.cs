using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Core.Players;

/// <summary>定时扫描挂机是否已满 12h/24h（或生活技能上限），自动结算。</summary>
public sealed class AfkSettlementHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<AfkSettlementHostedService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var settlement = scope.ServiceProvider.GetRequiredService<IAfkSettlementService>();
                await settlement.SettleAllExpiredAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "挂机自动结算任务异常");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
