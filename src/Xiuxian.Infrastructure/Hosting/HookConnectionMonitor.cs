using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 维护 Hook 连接状态 UI。不启动 inject、不自动刷新 inject；可选周期探测 19088。
/// </summary>
public sealed class HookConnectionMonitor(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    ConnectionState state,
    HookSessionCoordinator sessionCoordinator,
    HookWechatToolsConfigSync configSync,
    ILogBroadcaster logBroadcaster,
    ILogger<HookConnectionMonitor> logger) : BackgroundService
{
    private bool _hookWasOnline;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        state.SetStatus(HookConnectionStatus.CallbackReady);

        if (!options.Value.EnableHookApiProbe)
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                "Hook：手动注入模式 — 本程序仅监听回调/TCP，不启动 inject；依据 TCP 连入与消息判断状态",
                null));
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (options.Value.EnableHookApiProbe)
                    await ProbeHookApiAsync(stoppingToken);
                else
                    state.RefreshPassiveStatus();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Hook connection monitor tick failed");
            }

            var delaySeconds = options.Value.EnableHookApiProbe
                ? Math.Max(10, options.Value.HealthCheckIntervalSeconds)
                : Math.Max(10, options.Value.PassiveStatusIntervalSeconds);
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
        }
    }

    private async Task ProbeHookApiAsync(CancellationToken stoppingToken)
    {
        var client = httpClientFactory.CreateClient("HookProbe");
        var baseUrl = options.Value.HookApiBaseUrl.TrimEnd('/');
        using var response = await client.GetAsync(baseUrl, stoppingToken);
        var online = response.IsSuccessStatusCode || (int)response.StatusCode < 500;

        if (online && !_hookWasOnline)
        {
            await configSync.TryApplyAsync(stoppingToken);
            await sessionCoordinator.TryWeChatInitAsync("Hook API 刚上线", stoppingToken);
        }

        _hookWasOnline = online;
        state.NotifyHookProbed(online);
    }
}
