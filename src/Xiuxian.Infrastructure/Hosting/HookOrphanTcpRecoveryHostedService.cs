using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// Hook API 在线但 TCP 未连入时，短周期触发 config 脉冲 + wechat_init（不启动 inject）。
/// </summary>
public sealed class HookOrphanTcpRecoveryHostedService(
    IOptions<HookOptions> options,
    ConnectionState state,
    HookSessionCoordinator sessionCoordinator,
    HookWechatToolsConfigSync configSync,
    ILogBroadcaster logBroadcaster,
    ILogger<HookOrphanTcpRecoveryHostedService> logger) : BackgroundService
{
    private DateTimeOffset? _orphanSince;
    private DateTimeOffset _lastRecoveryAt = DateTimeOffset.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.EnableStaleRecovery || !options.Value.EnableTcpSessionRecovery)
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

            await Task.Delay(TimeSpan.FromSeconds(8), stoppingToken);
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

        if (DateTimeOffset.UtcNow - _lastRecoveryAt < TimeSpan.FromSeconds(20))
            return;

        _lastRecoveryAt = DateTimeOffset.UtcNow;
        var port = options.Value.TcpPort;
        if (state.TcpEndpoint?.Contains(':') == true)
            port = int.TryParse(state.TcpEndpoint.Split(':').Last(), out var p) ? p : port;

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "WARN",
            $"Hook TCP 未连入已 {(int)idle.TotalSeconds}s，刷新 config（tcp_port={port}）",
            null));

        await configSync.TryApplyAsync(stoppingToken);
        await configSync.TryForceTcpReconnectAsync(stoppingToken);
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
