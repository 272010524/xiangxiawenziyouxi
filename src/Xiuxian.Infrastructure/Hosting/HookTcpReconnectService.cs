using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>供 UI 触发的手动 TCP 重连（不启动 inject）。</summary>
public sealed class HookTcpReconnectService(
    HookWechatToolsConfigSync configSync,
    HookSessionCoordinator sessionCoordinator,
    ConnectionState connectionState,
    ILogBroadcaster logBroadcaster,
    IOptions<HookOptions> options)
{
    public async Task<bool> TryReconnectAsync(CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableTcpListener)
            return false;

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "INFO",
            "手动刷新 TCP：同步 config + 脉冲重连…",
            null));

        await configSync.TryApplyAsync(cancellationToken);
        await configSync.TryForceTcpReconnectAsync(cancellationToken);
        await sessionCoordinator.TryWeChatInitAsync("手动刷新 TCP", cancellationToken, bypassCooldown: true);

        var ok = !string.IsNullOrEmpty(connectionState.LastTcpClient) || connectionState.TotalCallbacks > 0;
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            ok ? "INFO" : "WARN",
            ok ? "TCP 已连入或已有回调。" : "仍未连入：请确认微信已手动 inject，且 tcp_port 与界面 TCP 端口一致。",
            null));
        return ok;
    }
}
