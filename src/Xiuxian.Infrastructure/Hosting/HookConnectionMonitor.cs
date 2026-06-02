using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 连接状态维护。默认不轮询 Hook API，仅被动根据 TCP/回调更新 UI；可选开启探测与假死急救。
/// </summary>
public sealed class HookConnectionMonitor(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    ConnectionState state,
    HookSessionCoordinator sessionCoordinator,
    HookWechatToolsConfigSync configSync,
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

        if (!options.Value.EnableHookApiProbe)
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                "Hook API 周期探测已关闭（依据 TCP 连入与消息回调判断状态）",
                null));
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (options.Value.EnableHookApiProbe)
                    await ProbeHookApiAsync(stoppingToken);
                else
                {
                    state.RefreshPassiveStatus();
                    if (options.Value.EnableStaleRecovery && CanAttemptStaleRecovery())
                        await TryPassiveStaleRecoveryAsync(stoppingToken);
                }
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

        if (online)
        {
            if (!_hookWasOnline)
                _hookOnlineSince = DateTimeOffset.UtcNow;

            if (options.Value.EnableStaleRecovery &&
                IsStaleConnection() &&
                CanAttemptStaleRecovery())
                await RecoverStaleConnectionAsync(stoppingToken);
            else if (!_hookWasOnline)
            {
                await configSync.TryApplyAsync(stoppingToken);
                await sessionCoordinator.TryWeChatInitAsync("Hook 刚上线", stoppingToken);
            }
        }
        else
        {
            _hookOnlineSince = null;
        }

        _hookWasOnline = online;
        state.NotifyHookProbed(online);
    }

    private async Task TryPassiveStaleRecoveryAsync(CancellationToken stoppingToken)
    {
        if (!IsPassiveStaleConnection())
            return;

        await RecoverStaleConnectionAsync(stoppingToken);
    }

    private bool IsPassiveStaleConnection()
    {
        if (!state.TcpListening || string.IsNullOrEmpty(state.LastTcpClient))
            return false;

        var threshold = TimeSpan.FromSeconds(HookRecoveryConstants.StaleCallbackThresholdSeconds);
        var now = DateTimeOffset.UtcNow;
        var lastCallback = state.LastCallbackAt;
        if (lastCallback.HasValue)
            return now - lastCallback.Value > threshold;

        return false;
    }

    private bool CanAttemptStaleRecovery() =>
        DateTimeOffset.UtcNow - _lastStaleRecoveryAt >= StaleRecoveryCooldown;

    private bool IsStaleConnection()
    {
        var staleThreshold = TimeSpan.FromSeconds(HookRecoveryConstants.StaleCallbackThresholdSeconds);
        var orphanThreshold = TimeSpan.FromSeconds(HookRecoveryConstants.OrphanTcpThresholdSeconds);
        var now = DateTimeOffset.UtcNow;

        var lastCallback = state.LastCallbackAt;
        if (lastCallback.HasValue)
            return now - lastCallback.Value > staleThreshold;

        if (IsOrphanTcpSession() && _hookOnlineSince.HasValue)
            return now - _hookOnlineSince.Value > orphanThreshold;

        if (_hookOnlineSince.HasValue)
            return now - _hookOnlineSince.Value > staleThreshold;

        return false;
    }

    private bool IsOrphanTcpSession() =>
        state.TcpListening &&
        string.IsNullOrEmpty(state.LastTcpClient) &&
        state.TotalCallbacks == 0;

    private async Task RecoverStaleConnectionAsync(CancellationToken cancellationToken)
    {
        _lastStaleRecoveryAt = DateTimeOffset.UtcNow;
        var port = injectLauncher.ResolveActiveTcpPort();
        var orphan = IsOrphanTcpSession();
        var idleSeconds = state.LastCallbackAt.HasValue
            ? (int)(DateTimeOffset.UtcNow - state.LastCallbackAt.Value).TotalSeconds
            : _hookOnlineSince.HasValue
                ? (int)(DateTimeOffset.UtcNow - _hookOnlineSince.Value).TotalSeconds
                : HookRecoveryConstants.StaleCallbackThresholdSeconds;

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "WARN",
            orphan
                ? HookInjectRefreshPolicy.ShouldReconnectSession(options.Value)
                    ? $"Hook 入站孤儿连接：Hook API 在线但 TCP 未连入本程序已 {idleSeconds}s，刷新 config（tcp_port={port}）"
                    : $"Hook 入站孤儿连接：Hook API 在线但 TCP 未连入已 {idleSeconds}s（完全手动）"
                : HookInjectRefreshPolicy.ShouldLaunchInjectExe(options.Value)
                    ? $"Hook 假死急救：已 {idleSeconds}s 无回调，刷新 config + inject.exe（tcp_port={port}）"
                    : HookInjectRefreshPolicy.ShouldReconnectSession(options.Value)
                        ? $"Hook 假死急救：已 {idleSeconds}s 无回调，刷新 config + wechat_init"
                        : $"Hook 假死急救：已 {idleSeconds}s 无回调（完全手动）",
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

        await configSync.TryApplyAsync(cancellationToken);
        if (orphan)
            await configSync.TryForceTcpReconnectAsync(cancellationToken);

        if (HookInjectRefreshPolicy.ShouldLaunchInjectExe(options.Value) &&
            HookInjectLauncher.IsWeChatRunning(options.Value.WeixinExePath))
        {
            if (injectLauncher.TryLaunch(out var error, bypassCooldown: true))
            {
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.System,
                    "INFO",
                    $"Hook 假死急救：已刷新 inject（tcp_port={port}）",
                    null));
            }
            else
            {
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.System,
                    "WARN",
                    $"Hook 假死急救：inject 失败 — {error}。请用界面「复制 Inject 命令」手动执行，或配置 Hook:InjectExePath。",
                    null));
            }
        }
        else
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "WARN",
                "完全手动 inject：未自动刷新。若仍无回调，请用「复制 Inject 命令」重新 inject。",
                null));
        }

        await sessionCoordinator.TryWeChatInitAsync("假死急救", cancellationToken, bypassCooldown: true);
    }
}
