using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 启动时恢复 Hook 入站会话：同步 config.ini、探测 Hook API、wechat_init。
/// AutoRefreshInject / AutoStartInject 时若微信已在运行则刷新 inject（不启动微信）。
/// </summary>
public sealed class HookAutoInjectHostedService(
    IOptions<HookOptions> options,
    HookInjectLauncher launcher,
    HookTcpListenState tcpListenState,
    ConnectionState connectionState,
    IHttpClientFactory httpClientFactory,
    HookWechatToolsConfigSync configSync,
    HookSessionCoordinator sessionCoordinator,
    ILogBroadcaster logBroadcaster,
    ILogger<HookAutoInjectHostedService> logger) : BackgroundService
{
    private const int TcpListenerWaitSeconds = 60;
    private const int InboundVerifySeconds = 15;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var refreshInject = HookInjectRefreshPolicy.ShouldRefreshInject(options.Value);
        var maxAttempts = Math.Max(1, options.Value.AutoInjectMaxAttempts);

        Publish(refreshInject
            ? $"Hook startup: {HookInjectRefreshPolicy.ModeDescription(options.Value)}（最多 {maxAttempts} 次刷新）."
            : "Hook startup: fully manual inject — will NOT launch inject.exe.");

        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        var listenerReady = await WaitForTcpListenerReadyAsync(stoppingToken);
        if (!listenerReady)
            Publish($"TCP listener not ready after {TcpListenerWaitSeconds}s; using configured TcpPort.", "WARN");

        await configSync.TryApplyAsync(stoppingToken);

        var hookOnline = await IsHookApiOnlineAsync(stoppingToken);
        Publish(hookOnline
            ? "Hook API detected online."
            : "Hook API not detected yet; complete manual inject when ready.", hookOnline ? "INFO" : "WARN");

        await sessionCoordinator.TryWeChatInitAsync("startup recovery", stoppingToken);

        if (refreshInject)
            await RunAutoInjectLoopAsync(maxAttempts, stoppingToken);
        else
            await RunManualSessionRecoveryAsync(maxAttempts, stoppingToken);
    }

    private async Task RunManualSessionRecoveryAsync(int maxAttempts, CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= maxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            if (await WaitForInboundReadyAsync(stoppingToken))
            {
                Publish("Hook inbound verified: receiving messages.");
                return;
            }

            Publish($"Hook inbound not ready ({attempt}/{maxAttempts}); refreshing TCP config (manual inject, no auto launch).", "WARN");
            await configSync.TryForceTcpReconnectAsync(stoppingToken);
            await sessionCoordinator.TryWeChatInitAsync("manual session recovery", stoppingToken, bypassCooldown: true);

            if (attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }

        if (!await WaitForInboundReadyAsync(stoppingToken))
            Publish("仍未收到回调。请确认已手动 inject 且 tcp_port 与界面「复制 Inject」一致。", "WARN");
    }

    private async Task RunAutoInjectLoopAsync(int maxAttempts, CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= maxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                var opts = options.Value;
                if (!HookInjectLauncher.IsWeChatRunning(opts.WeixinExePath))
                {
                    Publish($"Auto inject skipped ({attempt}/{maxAttempts}): WeChat is not running.", "WARN");
                    break;
                }

                var port = launcher.ResolveActiveTcpPort();
                var hookOnline = await IsHookApiOnlineAsync(stoppingToken);
                await configSync.TryForceTcpReconnectAsync(stoppingToken);
                if (launcher.TryLaunch(out var error, bypassCooldown: attempt == 1))
                {
                    Publish($"Auto refreshed inject ({attempt}/{maxAttempts}); HookAPI={(hookOnline ? "online" : "not detected")}; tcp_port={port}.");
                    await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
                    await sessionCoordinator.TryWeChatInitAsync("auto refresh inject", stoppingToken, bypassCooldown: true);
                }
                else
                {
                    Publish($"Auto refresh inject failed ({attempt}/{maxAttempts}): {error}", "WARN");
                    await configSync.TryForceTcpReconnectAsync(stoppingToken);
                    await sessionCoordinator.TryWeChatInitAsync("startup recovery without inject", stoppingToken, bypassCooldown: true);
                }

                if (await WaitForInboundReadyAsync(stoppingToken))
                {
                    Publish("Hook inbound verified: TCP connected or callback received.");
                    return;
                }

                Publish($"Hook inbound not ready after attempt {attempt}/{maxAttempts}; TCP client not connected.", "WARN");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Auto inject attempt failed");
                Publish($"Auto refresh inject error: {ex.Message}", "WARN");
            }

            if (attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }

    private async Task<bool> WaitForInboundReadyAsync(CancellationToken stoppingToken)
    {
        for (var i = 0; i < InboundVerifySeconds && !stoppingToken.IsCancellationRequested; i++)
        {
            if (!string.IsNullOrEmpty(connectionState.LastTcpClient) || connectionState.TotalCallbacks > 0)
                return true;

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }

        return !string.IsNullOrEmpty(connectionState.LastTcpClient) || connectionState.TotalCallbacks > 0;
    }

    private async Task<bool> IsHookApiOnlineAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("HookProbe");
            var baseUrl = options.Value.HookApiBaseUrl.TrimEnd('/');
            using var response = await client.GetAsync(baseUrl, cancellationToken);
            return response.IsSuccessStatusCode || (int)response.StatusCode < 500;
        }
        catch
        {
            return false;
        }
    }

    private async Task<bool> WaitForTcpListenerReadyAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.EnableTcpListener)
            return true;

        for (var i = 0; i < TcpListenerWaitSeconds && !stoppingToken.IsCancellationRequested; i++)
        {
            if (tcpListenState.ActivePort > 0)
            {
                var portNote = tcpListenState.UsingFallback ? " (fallback)" : "";
                Publish($"TCP listener ready on port {tcpListenState.ActivePort}{portNote}.");
                return true;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }

        return tcpListenState.ActivePort > 0;
    }

    private void Publish(string message, string level = "INFO") =>
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            level,
            message,
            null));
}
