using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Content;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldMatchHostedService(
    IServiceScopeFactory scopeFactory,
    IBattlefieldClock clock,
    GameConfigStore config,
    ILogger<BattlefieldMatchHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ProcessDueLocks();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Battlefield match tick failed");
            }
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private void ProcessDueLocks()
    {
        var schedule = config.BattlefieldRules.Schedule;
        var tz = BattlefieldSchedule.ResolveTimeZone(schedule);
        var now = clock.UtcNow;
        var local = BattlefieldSchedule.ToLocal(now, tz);
        foreach (var start in BattlefieldSchedule.SlotStartsOnDate(local.Date, schedule))
        {
            var slot = BattlefieldSchedule.BuildSlot(start, schedule, tz);
            if (now >= slot.LockUtc && now < slot.StartUtc)
            {
                using var scope = scopeFactory.CreateScope();
                var match = scope.ServiceProvider.GetRequiredService<BattlefieldMatchService>();
                match.ProcessSlotLock(slot.SlotKey);
            }
        }
    }
}
