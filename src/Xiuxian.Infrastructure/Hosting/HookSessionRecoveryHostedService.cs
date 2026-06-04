using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// exe 启动或重编后自动恢复已手动 inject 的微信会话：同步 config.ini、TCP 脉冲重连、wechat_init。
/// 不启动 inject.exe、不弹出微信登录窗。
/// </summary>
public sealed class HookSessionRecoveryHostedService(
    IOptions<HookOptions> options,
    HookTcpListenState tcpListenState,
    ConnectionState connectionState,
    HookWechatToolsConfigSync configSync,
    HookSessionCoordinator sessionCoordinator,
    IHttpClientFactory httpClientFactory,
    ILogBroadcaster logBroadcaster,
    ILogger<HookSessionRecoveryHostedService> logger) : BackgroundService
{
    private const int StartupDelaySeconds = 1;
    private const int TcpListenerWaitSeconds = 45;
    private const int InboundVerifySeconds = 12;
    private const int OrphanTickSeconds = 10;

    private DateTimeOffset? _orphanSince;
    private DateTimeOffset _lastOrphanRecoveryAt = DateTimeOffset.MinValue;
    private int _orphanRecoveryAttempts;
    private bool _startupDone;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.EnableSessionRecovery)
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                "Hook 会话恢复已关闭（EnableSessionRecovery=false）",
                null));
            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(StartupDelaySeconds), stoppingToken);
        await RunStartupRecoveryAsync(stoppingToken);
        _startupDone = true;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickOrphanRecoveryAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Hook orphan recovery tick failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(OrphanTickSeconds), stoppingToken);
        }
    }

    private async Task RunStartupRecoveryAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        var maxAttempts = Math.Max(1, opts.SessionRecoveryMaxAttempts);
        var needsTcp = HookReceiveModes.EnablesTcpInbound(opts.ReceiveMode);

        Publish($"Hook 启动恢复：等待 TCP 监听并同步 config（最多 {maxAttempts} 次，不启动 inject）");

        if (needsTcp && opts.EnableTcpListener)
            await WaitForTcpListenerReadyAsync(stoppingToken);

        await configSync.TryApplyAsync(stoppingToken);

        var hookOnline = await IsHookApiOnlineAsync(stoppingToken);
        connectionState.NotifyHookProbed(hookOnline);
        Publish(hookOnline
            ? "Hook API 在线，正在恢复入站（config + wechat_init + TCP 脉冲）"
            : "Hook API 未响应：请先在外部 inject 并登录微信，本程序将周期重试连接",
            hookOnline ? "INFO" : "WARN");

        if (hookOnline)
            await sessionCoordinator.TryWeChatInitAsync("启动恢复", stoppingToken, bypassCooldown: true);

        for (var attempt = 1; attempt <= maxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            if (HookSessionRecoveryGate.IsInboundReady(connectionState))
            {
                Publish("Hook 入站已就绪（TCP 已连入或已收到回调）");
                return;
            }

            hookOnline = await IsHookApiOnlineAsync(stoppingToken);
            connectionState.NotifyHookProbed(hookOnline);
            if (!hookOnline)
            {
                if (attempt < maxAttempts)
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                continue;
            }

            Publish($"Hook 入站未就绪（{attempt}/{maxAttempts}），刷新 config 并促使 TCP 重连", "WARN");
            sessionCoordinator.ResetForSessionRecovery();
            await configSync.TryApplyAsync(stoppingToken);

            if (needsTcp && opts.EnableTcpListener)
                await configSync.TryForceTcpReconnectAsync(stoppingToken);

            await sessionCoordinator.TryWeChatInitAsync("启动恢复", stoppingToken, bypassCooldown: true);

            if (await WaitForInboundReadyAsync(stoppingToken))
            {
                Publish("Hook 入站已就绪");
                return;
            }

            if (attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromSeconds(12), stoppingToken);
        }

        if (!HookSessionRecoveryGate.IsInboundReady(connectionState))
            PublishRecoveryHint(await IsHookApiOnlineAsync(stoppingToken), tcpListenState.ActivePort > 0 ? tcpListenState.ActivePort : opts.TcpPort);
    }

    private async Task TickOrphanRecoveryAsync(CancellationToken stoppingToken)
    {
        if (!_startupDone)
            return;

        if (HookSessionRecoveryGate.IsInboundReady(connectionState))
        {
            _orphanSince = null;
            _orphanRecoveryAttempts = 0;
            return;
        }

        var opts = options.Value;
        var hookOnline = await IsHookApiOnlineAsync(stoppingToken);
        connectionState.NotifyHookProbed(hookOnline);

        var needsTcp = HookReceiveModes.EnablesTcpInbound(opts.ReceiveMode);
        if (!HookSessionRecoveryGate.IsOrphanInbound(connectionState, hookOnline, needsTcp))
        {
            _orphanSince = null;
            return;
        }

        _orphanSince ??= DateTimeOffset.UtcNow;
        var idle = DateTimeOffset.UtcNow - _orphanSince.Value;
        if (idle < TimeSpan.FromSeconds(Math.Max(5, opts.OrphanTcpRecoverySeconds)))
            return;

        if (DateTimeOffset.UtcNow - _lastOrphanRecoveryAt < TimeSpan.FromSeconds(40))
            return;

        var maxOrphan = Math.Max(3, opts.SessionRecoveryMaxAttempts);
        if (_orphanRecoveryAttempts >= maxOrphan)
            return;

        _lastOrphanRecoveryAt = DateTimeOffset.UtcNow;
        _orphanRecoveryAttempts++;

        var port = tcpListenState.ActivePort > 0 ? tcpListenState.ActivePort : opts.TcpPort;
        Publish(
            $"Hook 孤儿入站恢复（{_orphanRecoveryAttempts}/{maxOrphan}）：API 在线但 {(int)idle.TotalSeconds}s 无 TCP/回调，tcp={port}",
            "WARN");

        sessionCoordinator.ResetForSessionRecovery();
        await configSync.TryApplyAsync(stoppingToken);
        if (needsTcp && opts.EnableTcpListener)
            await configSync.TryForceTcpReconnectAsync(stoppingToken);
        await sessionCoordinator.TryWeChatInitAsync("孤儿入站恢复", stoppingToken, bypassCooldown: true);
    }

    private async Task<bool> WaitForInboundReadyAsync(CancellationToken stoppingToken)
    {
        for (var i = 0; i < InboundVerifySeconds && !stoppingToken.IsCancellationRequested; i++)
        {
            if (HookSessionRecoveryGate.IsInboundReady(connectionState))
                return true;
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }

        return HookSessionRecoveryGate.IsInboundReady(connectionState);
    }

    private async Task<bool> WaitForTcpListenerReadyAsync(CancellationToken stoppingToken)
    {
        for (var i = 0; i < TcpListenerWaitSeconds && !stoppingToken.IsCancellationRequested; i++)
        {
            if (tcpListenState.ActivePort > 0)
            {
                var note = tcpListenState.UsingFallback ? "（备用端口）" : "";
                Publish($"TCP 监听就绪：{tcpListenState.ActivePort}{note}");
                return true;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }

        return tcpListenState.ActivePort > 0;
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
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Hook API probe failed");
            return false;
        }
    }

    private void PublishRecoveryHint(bool hookApiOnline, int tcpPort)
    {
        if (hookApiOnline)
            Publish($"仍未收到消息：请确认外部 inject 的 tcp_port={tcpPort}、回调 http://127.0.0.1:5000；或重新 inject 一次", "WARN");
        else
            Publish("Hook API 离线：请在外部 inject 并登录微信后，本程序将自动重连入站", "WARN");
    }

    private void Publish(string message, string level = "INFO") =>
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            level,
            message,
            null));
}
