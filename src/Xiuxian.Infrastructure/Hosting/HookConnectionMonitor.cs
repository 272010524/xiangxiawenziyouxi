using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

public sealed class HookConnectionMonitor(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    ConnectionState state,
    HookSessionCoordinator sessionCoordinator,
    HookInjectLauncher injectLauncher,
    ILogBroadcaster logBroadcaster,
    ILogger<HookConnectionMonitor> logger) : BackgroundService
{
    private bool _hookWasOnline;
    private DateTimeOffset? _hookOnlineSince;
    private DateTimeOffset _lastStaleRecoveryAt = DateTimeOffset.MinValue;
    private static readonly TimeSpan StaleRecoveryCooldown = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        state.SetStatus(HookConnectionStatus.CallbackReady);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var client = httpClientFactory.CreateClient("HookProbe");
                var baseUrl = options.Value.HookApiBaseUrl.TrimEnd('/');
                using var response = await client.GetAsync(baseUrl, stoppingToken);
                var online = response.IsSuccessStatusCode || (int)response.StatusCode < 500;

                if (online)
                {
                    if (!_hookWasOnline)
                        _hookOnlineSince = DateTimeOffset.UtcNow;

                    if (IsStaleConnection() && CanAttemptStaleRecovery())
                        await RecoverStaleConnectionAsync(stoppingToken);
                    else if (!_hookWasOnline)
                        await sessionCoordinator.TryWeChatInitAsync("Hook 刚上线", stoppingToken);
                }
                else
                {
                    _hookOnlineSince = null;
                }

                _hookWasOnline = online;
                state.NotifyHookProbed(online);
            }
            catch (Exception ex)
            {
                _hookWasOnline = false;
                _hookOnlineSince = null;
                state.NotifyHookProbed(false, ex.Message);
                logger.LogDebug(ex, "Hook API 探测失败");
            }

            await Task.Delay(TimeSpan.FromSeconds(options.Value.HealthCheckIntervalSeconds), stoppingToken);
        }
    }

    private bool CanAttemptStaleRecovery() =>
        DateTimeOffset.UtcNow - _lastStaleRecoveryAt >= StaleRecoveryCooldown;

    private bool IsStaleConnection()
    {
        var threshold = TimeSpan.FromSeconds(HookRecoveryConstants.StaleCallbackThresholdSeconds);
        var now = DateTimeOffset.UtcNow;

        var lastCallback = state.LastCallbackAt;
        if (lastCallback.HasValue)
            return now - lastCallback.Value > threshold;

        if (_hookOnlineSince.HasValue)
            return now - _hookOnlineSince.Value > threshold;

        return false;
    }

    private async Task RecoverStaleConnectionAsync(CancellationToken cancellationToken)
    {
        _lastStaleRecoveryAt = DateTimeOffset.UtcNow;
        var port = injectLauncher.ResolveActiveTcpPort();
        var idleSeconds = state.LastCallbackAt.HasValue
            ? (int)(DateTimeOffset.UtcNow - state.LastCallbackAt.Value).TotalSeconds
            : _hookOnlineSince.HasValue
                ? (int)(DateTimeOffset.UtcNow - _hookOnlineSince.Value).TotalSeconds
                : HookRecoveryConstants.StaleCallbackThresholdSeconds;

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "WARN",
            $"Hook 假死急救：API 在线但已 {idleSeconds}s 无回调，强制 re-inject（tcp_port={port}）",
            null));

        state.ResetForStaleRecovery("假死急救：等待 re-inject 后恢复回调");
        sessionCoordinator.ResetForStaleRecovery();
        _hookWasOnline = false;
        _hookOnlineSince = null;

        if (!HookInjectLauncher.IsWeChatRunning(options.Value.WeixinExePath))
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "WARN",
                "Hook 假死急救：微信未运行，跳过 inject",
                null));
            return;
        }

        if (injectLauncher.TryLaunch(out var error, bypassCooldown: true))
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                $"Hook 假死急救：已强制启动 inject（tcp_port={port}）",
                null));
            await sessionCoordinator.TryWeChatInitAsync("假死急救 re-inject", cancellationToken);
        }
        else
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "WARN",
                $"Hook 假死急救：inject 失败 — {error}",
                null));
        }
    }
}
