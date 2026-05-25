using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Bot;

namespace Xiuxian.Game.Core.Hosted;

/// <summary>
/// 统一游戏日历：广播、日常提醒、后台玩法 Tick（天庭战/世界BOSS/仙盟战/魅力周榜）。
/// </summary>
public sealed class GameScheduleHostedService(
    IServiceScopeFactory scopeFactory,
    BotSettingsStore botSettings,
    ActivityBroadcastStateStore stateStore,
    ILogger<GameScheduleHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "游戏日历 tick 异常");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var config = scope.ServiceProvider.GetRequiredService<GameConfigStore>();
        var schedule = config.ActivitySchedule;
        if (!schedule.Enabled) return;

        var cn = DateTime.UtcNow.AddHours(8);
        var today = cn.ToString("yyyy-MM-dd");
        var state = stateStore.Load();
        var fired = false;

        var chatId = botSettings.BoundChatRoomId
            ?? botSettings.GetBoundChatRooms().FirstOrDefault()?.Id;
        var sender = scope.ServiceProvider.GetService<IWeChatSender>();
        if (!string.IsNullOrEmpty(chatId) && sender is not null)
        {
        foreach (var b in schedule.Broadcasts)
        {
            if (string.IsNullOrWhiteSpace(b.Message)) continue;
            var key = ScheduleTickEvaluator.ResolveKey(b);
            if (!ScheduleTickEvaluator.ShouldFire(b.DayOfWeek, b.Hour, b.Minute, b.OncePerDay, key, cn, today, state.LastFiredDateByKey))
                continue;

            await sender.SendAsync(new OutboundMessage { ChatId = chatId, Text = b.Message.Trim() }, ct);
            state.LastFiredDateByKey[key] = today;
            fired = true;
            logger.LogInformation("游戏日历广播：{Key}", key);
        }

        var dr = schedule.DailyReminder;
        if (dr is { Enabled: true })
        {
            var drKey = ScheduleTickEvaluator.ResolveDailyReminderKey(dr);
            if (ScheduleTickEvaluator.ShouldFire(dr.DayOfWeek, dr.Hour, dr.Minute, dr.OncePerDay, drKey, cn, today, state.LastFiredDateByKey))
            {
                var daily = scope.ServiceProvider.GetRequiredService<IDailyService>();
                var msg = await daily.BuildReminderBroadcastAsync(ct);
                if (!string.IsNullOrWhiteSpace(msg))
                {
                    await sender.SendAsync(new OutboundMessage { ChatId = chatId, Text = msg.Trim() }, ct);
                    state.LastFiredDateByKey[drKey] = today;
                    fired = true;
                    logger.LogInformation("游戏日历：日常提醒已推送");
                }
            }
        }
        }

        var tickDirty = await GameScheduleBackgroundTickRunner.RunAsync(
            scope, schedule.BackgroundTicks, state, logger, ct);

        if (fired || tickDirty)
            stateStore.Save(state);
    }
}
