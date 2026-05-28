using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// inject recivemode=tcp 时经 TCP 61108 推送；默认只启用 TCP 入站以避免双通道重复消息。
/// </summary>
public sealed class HookTcpInboundHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<HookOptions> options,
    HookTcpListenState tcpListenState,
    HookWechatToolsConfigSync configSync,
    ConnectionState connectionState,
    HookTrafficLogger trafficLogger,
    HookSessionCoordinator sessionCoordinator,
    ILogBroadcaster logBroadcaster,
    ILogger<HookTcpInboundHostedService> logger) : BackgroundService
{
    private TcpListener? _listener;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        if (!opts.EnableTcpListener || !HookReceiveModes.EnablesTcpInbound(opts.ReceiveMode))
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                "TCP 61108 未启用（ReceiveMode=http 时仅走 HTTP 5000）",
                null));
            return;
        }

        var role = HookTcpInboundRoleResolver.Resolve(
            opts.TcpListenAddress, opts.TcpPort, opts.TcpConnectWhenPortBusy);
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "INFO",
            role == HookTcpInboundRole.Listen
                ? $"TCP 入站：监听 {opts.TcpListenAddress}:{opts.TcpPort}（inject 将连入）"
                : $"TCP 入站：主动连接 {opts.TcpListenAddress}:{opts.TcpPort}（TcpConnectWhenPortBusy=true）",
            null));

        if (role == HookTcpInboundRole.Listen)
            await RunListenLoopAsync(opts, stoppingToken);
        else
            await RunConnectLoopAsync(opts, stoppingToken);
    }

    private async Task RunListenLoopAsync(HookOptions opts, CancellationToken stoppingToken)
    {
        var address = IPAddress.Parse(opts.TcpListenAddress);
        var listenPort = opts.TcpPort;
        var bindFailStreak = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            _listener = new TcpListener(address, listenPort);
            try
            {
                _listener.Start();
                bindFailStreak = 0;
                if (listenPort == opts.TcpPort)
                    tcpListenState.SetPrimary(listenPort);
            }
            catch (Exception ex)
            {
                bindFailStreak++;
                connectionState.SetTcpListening(false, ex.Message);
                if (bindFailStreak >= 3 && listenPort == opts.TcpPort &&
                    opts.TcpFallbackPort > 0 && opts.TcpFallbackPort != opts.TcpPort)
                {
                    listenPort = opts.TcpFallbackPort;
                    if (tcpListenState.TrySetFallback(listenPort))
                    {
                        await configSync.TryApplyAsync(stoppingToken);
                        logBroadcaster.Publish(new LogEntry(
                            DateTimeOffset.UtcNow,
                            LogCategory.System,
                            "WARN",
                            $"TCP {opts.TcpPort} 被微信占用，已改听 {listenPort}。请完全退出微信后，用「复制 Inject」中的 tcp_port={listenPort} 重新 inject。",
                            null));
                    }
                    continue;
                }

                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.System,
                    "WARN",
                    $"TCP {listenPort} 监听失败（{ex.Message}）。5 秒后重试。正确顺序：①完全退出微信 ②启动本程序 ③再 inject",
                    null));
                logger.LogWarning(ex, "TCP listen failed on {Port}, retry", listenPort);
                _listener = null;
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                continue;
            }

            connectionState.SetTcpListening(true, $"listen {opts.TcpListenAddress}:{listenPort}");
            logger.LogInformation("TCP listening on {Address}:{Port}", opts.TcpListenAddress, listenPort);
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                $"TCP 已监听 {opts.TcpListenAddress}:{listenPort}，等待 inject 连入",
                null));

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync(stoppingToken);
                    _ = HandleClientAsync(client, $"listen:{client.Client.RemoteEndPoint}", stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            finally
            {
                connectionState.SetTcpListening(false);
                _listener.Stop();
                _listener = null;
            }
        }
    }

    private async Task RunConnectLoopAsync(HookOptions opts, CancellationToken stoppingToken)
    {
        var endpoint = $"{opts.TcpListenAddress}:{opts.TcpPort}";
        connectionState.SetTcpListening(true, $"connect {endpoint}");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(opts.TcpListenAddress, opts.TcpPort, stoppingToken);
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.System,
                    "INFO",
                    $"TCP 已连接 Hook {endpoint}",
                    null));
                await HandleClientAsync(client, $"connect:{endpoint}", stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "TCP connect to Hook failed, retry");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }

        connectionState.SetTcpListening(false);
    }

    private async Task HandleClientAsync(TcpClient client, string remote, CancellationToken stoppingToken)
    {
        connectionState.NotifyTcpClientConnected(remote);
        _ = sessionCoordinator.OnTcpSessionConnectedAsync(stoppingToken);
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            "INFO",
            $"TCP 客户端已连接 {remote}",
            null));
        var buffer = new List<byte>();
        var loggedFirstChunk = false;
        try
        {
            await using var stream = client.GetStream();
            var chunk = new byte[64 * 1024];
            while (!stoppingToken.IsCancellationRequested && client.Connected)
            {
                var read = await stream.ReadAsync(chunk, stoppingToken);
                if (read <= 0) break;

                if (!loggedFirstChunk)
                {
                    loggedFirstChunk = true;
                    var preview = Convert.ToHexString(chunk.AsSpan(0, Math.Min(read, 48)));
                    logBroadcaster.Publish(new LogEntry(
                        DateTimeOffset.UtcNow,
                        LogCategory.System,
                        "INFO",
                        $"TCP 首包 {read}B hex={preview}",
                        null));
                }

                var rawText = Encoding.UTF8.GetString(chunk, 0, read);
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookRecv,
                    "INFO",
                    $"TCP 原始入站分片 {read}B @{remote}",
                    rawText));

                HookJsonFrameExtractor.Append(buffer, chunk.AsSpan(0, read));
                var frames = HookJsonFrameExtractor.ExtractFrames(buffer);
                if (frames.Count == 0 && buffer.Count > 0)
                    HookJsonFrameExtractor.TryDispatchRawJson(buffer, out frames);

                foreach (var frame in frames)
                    await DispatchFrameAsync(frame, remote, stoppingToken);

                if (frames.Count == 0 && buffer.Count > 256)
                {
                    var preview = Convert.ToHexString(buffer.Take(64).ToArray());
                    logBroadcaster.Publish(new LogEntry(
                        DateTimeOffset.UtcNow,
                        LogCategory.System,
                        "WARN",
                        $"TCP 收到 {buffer.Count}B 未能解析 JSON，hex={preview}…",
                        null));
                }
            }

            if (buffer.Count > 0)
            {
                HookJsonFrameExtractor.TryNormalizeBuffer(buffer);
                foreach (var frame in HookJsonFrameExtractor.ExtractFrames(buffer))
                    await DispatchFrameAsync(frame, remote, stoppingToken);

                if (buffer.Count > 0)
                {
                    var tail = Encoding.UTF8.GetString(buffer.ToArray()).Trim();
                    if (tail.StartsWith('{') || tail.StartsWith('['))
                        await DispatchFrameAsync(tail, remote, stoppingToken);
                    else if (tail.Length > 0)
                        trafficLogger.LogInbound(tail, "TCP", $"{remote} (tail)");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutdown
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "TCP session {Remote} ended", remote);
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "WARN",
                $"TCP 会话结束 {remote}: {ex.Message}",
                null));
        }
        finally
        {
            client.Dispose();
        }
    }

    private async Task DispatchFrameAsync(string raw, string remote, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetRequiredService<HookInboundProcessor>();
        await processor.ProcessAsync(raw, "TCP", remote, cancellationToken);
    }

    public override void Dispose()
    {
        _listener?.Stop();
        base.Dispose();
    }
}
