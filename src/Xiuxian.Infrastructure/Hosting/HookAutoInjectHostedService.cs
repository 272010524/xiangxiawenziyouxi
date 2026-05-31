using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// Refreshes the Hook session when the desktop app starts. Hook API being online
/// only proves outbound sending is available; inbound callbacks can still be stale.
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
        if (!options.Value.AutoStartInject)
            return;

        var maxAttempts = Math.Max(1, options.Value.AutoInjectMaxAttempts);
        Publish($"Hook startup recovery enabled: refresh inject up to {maxAttempts} time(s).");
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        var listenerReady = await WaitForTcpListenerReadyAsync(stoppingToken);
        if (!listenerReady)
            Publish($"Auto inject: TCP listener not ready after {TcpListenerWaitSeconds}s; using configured TcpPort.", "WARN");

        await configSync.TryApplyAsync(stoppingToken);
        await sessionCoordinator.TryWeChatInitAsync("startup recovery", stoppingToken);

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
                    break;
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
                Publish($"TCP listener ready on port {tcpListenState.ActivePort}{portNote}; proceeding with inject.");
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
