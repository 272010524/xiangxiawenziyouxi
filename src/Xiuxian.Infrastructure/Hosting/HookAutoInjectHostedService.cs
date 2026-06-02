using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 启动时恢复 Hook 入站：同步 config.ini、探测 Hook API、wechat_init、TCP 重连。
/// 仅 AutoStartInject 时才会启动 inject.exe；AutoRefreshInject 绝不弹微信登录。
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
        var reconnect = HookInjectRefreshPolicy.ShouldReconnectSession(options.Value);
        var maxAttempts = Math.Max(1, options.Value.AutoInjectMaxAttempts);

        Publish(reconnect
            ? $"Hook startup: {HookInjectRefreshPolicy.ModeDescription(options.Value)}（最多 {maxAttempts} 次重连）."
            : "Hook startup: fully manual — will NOT modify Hook session.");

        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        var listenerReady = await WaitForTcpListenerReadyAsync(stoppingToken);
        if (!listenerReady)
            Publish($"TCP listener not ready after {TcpListenerWaitSeconds}s; using configured TcpPort.", "WARN");

        await configSync.TryApplyAsync(stoppingToken);

        var hookOnline = await IsHookApiOnlineAsync(stoppingToken);
        Publish(hookOnline
            ? "Hook API detected online."
            : "Hook API not detected — please inject WeChat once manually, then reopen this app.", hookOnline ? "INFO" : "WARN");

        await sessionCoordinator.TryWeChatInitAsync("startup recovery", stoppingToken);

        if (reconnect)
            await RunSessionRecoveryLoopAsync(maxAttempts, stoppingToken);
    }

    private async Task RunSessionRecoveryLoopAsync(int maxAttempts, CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= maxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            if (await WaitForInboundReadyAsync(stoppingToken))
            {
                Publish("Hook inbound verified: receiving messages.");
                return;
            }

            var hookOnline = await IsHookApiOnlineAsync(stoppingToken);
            Publish($"Hook inbound not ready ({attempt}/{maxAttempts}); refreshing TCP config.", "WARN");
            await configSync.TryForceTcpReconnectAsync(stoppingToken);

            if (HookInjectRefreshPolicy.ShouldLaunchInjectExe(options.Value) &&
                hookOnline &&
                HookInjectLauncher.IsWeChatRunning(options.Value.WeixinExePath))
            {
                var port = launcher.ResolveActiveTcpPort();
                if (launcher.TryLaunch(out var error, bypassCooldown: attempt == 1))
                    Publish($"Auto inject.exe ({attempt}/{maxAttempts}); tcp_port={port}.");
                else
                    Publish($"Auto inject.exe skipped ({attempt}/{maxAttempts}): {error}", "WARN");
            }

            await sessionCoordinator.TryWeChatInitAsync("session recovery", stoppingToken, bypassCooldown: true);

            if (attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }

        if (!await WaitForInboundReadyAsync(stoppingToken))
            PublishRecoveryHint(await IsHookApiOnlineAsync(stoppingToken));
    }

    private void PublishRecoveryHint(bool hookApiOnline)
    {
        if (hookApiOnline)
            Publish("仍未收到回调。请确认 tcp_port 与界面一致；若曾换端口请手动 inject 一次。", "WARN");
        else
            Publish("Hook API 离线：请先手动 inject 并登录微信，再启动本程序（本程序不会自动打开微信登录）。", "WARN");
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
