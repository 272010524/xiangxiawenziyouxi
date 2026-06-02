using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// Hook API 在线但 TCP 从未连入本程序时，以短周期触发 config 脉冲 + wechat_init；必要时刷新 inject。
/// </summary>
public sealed class HookOrphanTcpRecoveryHostedService(
    IOptions<HookOptions> options,
    ConnectionState state,
    HookSessionCoordinator sessionCoordinator,
    HookWechatToolsConfigSync configSync,
    HookInjectLauncher injectLauncher,
    ILogBroadcaster logBroadcaster,
    ILogger<HookOrphanTcpRecoveryHostedService> logger) : BackgroundService
{
    private DateTimeOffset? _orphanSince;
    private DateTimeOffset _lastRecoveryAt = DateTimeOffset.MinValue;
    private int _recoveryAttempts;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.EnableStaleRecovery)
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Orphan TCP recovery tick failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task TickAsync(CancellationToken stoppingToken)
    {
        if (!IsOrphan())
        {
            _orphanSince = null;
            return;
        }

        _orphanSince ??= DateTimeOffset.UtcNow;
        var idle = DateTimeOffset.UtcNow - _orphanSince.Value;
        if (idle < TimeSpan.FromSeconds(HookRecoveryConstants.OrphanTcpThresholdSeconds))
            return;

        if (DateTimeOffset.UtcNow - _lastRecoveryAt < TimeSpan.FromSeconds(45))
            return;

        if (_recoveryAttempts >= Math.Max(1, options.Value.AutoInjectMaxAttempts))
            return;

        _lastRecoveryAt = DateTimeOffset.UtcNow;
        _recoveryAttempts++;
        var port = injectLauncher.ResolveActiveTcpPort();

        var reconnect = HookInjectRefreshPolicy.ShouldReconnectSession(options.Value);
        var launchInject = HookInjectRefreshPolicy.ShouldLaunchInjectExe(options.Value);
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "WARN",
            reconnect
                ? $"Hook 入站孤儿连接（{_recoveryAttempts}）：Hook API 在线但 TCP 未连入已 {(int)idle.TotalSeconds}s，刷新 config（tcp_port={port}）"
                : $"Hook 入站孤儿连接（{_recoveryAttempts}）：Hook API 在线但 TCP 未连入已 {(int)idle.TotalSeconds}s（完全手动）",
            null));

        await configSync.TryApplyAsync(stoppingToken);
        await configSync.TryForceTcpReconnectAsync(stoppingToken);

        if (launchInject && HookInjectLauncher.IsWeChatRunning(options.Value.WeixinExePath))
        {
            if (injectLauncher.TryLaunch(out var error, bypassCooldown: _recoveryAttempts == 1))
            {
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.System,
                    "INFO",
                    $"Hook 孤儿恢复：已启动 inject.exe（tcp_port={port}）",
                    null));
            }
            else
            {
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.System,
                    "WARN",
                    $"Hook 孤儿恢复：inject 不可用 — {error}。请用「复制 Inject 命令」手动执行。",
                    null));
            }
        }

        await sessionCoordinator.TryWeChatInitAsync("孤儿 TCP 恢复", stoppingToken, bypassCooldown: true);
    }

    private bool IsOrphan()
    {
        if (!state.TcpListening || !string.IsNullOrEmpty(state.LastTcpClient))
            return false;

        if (state.TotalCallbacks > 0)
            return false;

        if (state.LastHookProbeAt is null)
            return false;

        return state.Status is HookConnectionStatus.HookApiOnline or HookConnectionStatus.CallbackReady;
    }
}
