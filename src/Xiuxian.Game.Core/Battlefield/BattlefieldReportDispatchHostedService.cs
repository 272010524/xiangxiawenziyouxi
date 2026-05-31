using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldReportDispatchHostedService(IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var dispatch = scope.ServiceProvider.GetRequiredService<BattlefieldReportDispatchService>();
                await dispatch.ProcessPendingAsync(stoppingToken);
            }
            catch
            {
                // 旁路重试，不影响主循环
            }

            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }
}
