using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// Receives Hook messages through TCP. The normal mode is: this process listens,
/// and the injected Hook connects to the configured tcp_ip/tcp_port.
/// </summary>
public sealed class HookTcpInboundHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<HookOptions> options,
    HookTcpListenState tcpListenState,
    HookWechatToolsConfigSync configSync,
    HookInjectLauncher injectLauncher,
    ConnectionState connectionState,
    HookTrafficLogger trafficLogger,
    HookSessionCoordinator sessionCoordinator,
    IHookPipelineDiagnostics diagnostics,
    ILogBroadcaster logBroadcaster,
    ILogger<HookTcpInboundHostedService> logger) : BackgroundService
{
    private TcpListener? _listener;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        if (!opts.EnableTcpListener)
        {
            Publish("TCP inbound is disabled because EnableTcpListener=false.");
            return;
        }

        var role = HookTcpInboundRoleResolver.Resolve(
            opts.TcpListenAddress,
            opts.TcpPort,
            opts.TcpConnectWhenPortBusy);

        Publish(role == HookTcpInboundRole.Listen
            ? $"TCP inbound will listen on {opts.TcpListenAddress}:{opts.TcpPort}."
            : $"TCP inbound will connect to {opts.TcpListenAddress}:{opts.TcpPort} because TcpConnectWhenPortBusy=true.");

        if (role == HookTcpInboundRole.Listen)
            await RunListenLoopAsync(opts, stoppingToken);
        else
            await RunConnectLoopAsync(opts, stoppingToken);
    }

    private async Task RunListenLoopAsync(HookOptions opts, CancellationToken stoppingToken)
    {
        var address = IPAddress.Parse(opts.TcpListenAddress);
        var listenPort = opts.TcpPort;

        while (!stoppingToken.IsCancellationRequested)
        {
            _listener = new TcpListener(address, listenPort);
            try
            {
                _listener.Start();
                if (listenPort == opts.TcpPort)
                    tcpListenState.SetPrimary(listenPort);
            }
            catch (Exception ex)
            {
                connectionState.SetTcpListening(false, ex.Message);
                _listener.Stop();
                _listener = null;

                if (listenPort == opts.TcpPort &&
                    opts.TcpFallbackPort > 0 &&
                    opts.TcpFallbackPort != opts.TcpPort)
                {
                    listenPort = opts.TcpFallbackPort;
                    logger.LogWarning(ex,
                        "TCP primary port {PrimaryPort} cannot listen; switching to fallback {FallbackPort}",
                        opts.TcpPort,
                        listenPort);

                    if (tcpListenState.TrySetFallback(listenPort))
                    {
                        await configSync.TryApplyAsync(stoppingToken);
                        Publish(
                            $"TCP primary port {opts.TcpPort} is busy; switched inbound listener to fallback port {listenPort}. Re-inject with tcp_port={listenPort}.",
                            "WARN",
                            ex.Message);
                        await TryAutoReInjectAfterFallbackAsync(stoppingToken);
                    }

                    continue;
                }

                Publish(
                    $"TCP listen failed on {opts.TcpListenAddress}:{listenPort}; retrying in 5 seconds.",
                    "WARN",
                    ex.Message);
                logger.LogWarning(ex, "TCP listen failed on {Address}:{Port}, retry", opts.TcpListenAddress, listenPort);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                continue;
            }

            connectionState.SetTcpListening(true, $"listen {opts.TcpListenAddress}:{listenPort}");
            logger.LogInformation("TCP listening on {Address}:{Port}", opts.TcpListenAddress, listenPort);
            await configSync.TryApplyAsync(stoppingToken);
            Publish($"TCP listening on {opts.TcpListenAddress}:{listenPort}; waiting for Hook to connect.");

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
                Publish($"TCP connected to Hook {endpoint}.");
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
        Publish($"TCP client connected: {remote}");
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
                    connectionState.NotifyTcpClientConnected(remote);
                    _ = sessionCoordinator.OnTcpSessionConnectedAsync(stoppingToken);
                    var preview = Convert.ToHexString(chunk.AsSpan(0, Math.Min(read, 48)));
                    Publish($"TCP first packet {read}B hex={preview}");
                }

                logger.LogDebug("TCP raw inbound fragment {Bytes}B @{Remote}", read, remote);
                diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "tcp", "in", "received", remote, $"{read}B"));

                HookJsonFrameExtractor.Append(buffer, chunk.AsSpan(0, read));
                var frames = HookJsonFrameExtractor.ExtractFrames(buffer);
                if (frames.Count == 0 && buffer.Count > 0)
                    HookJsonFrameExtractor.TryDispatchRawJson(buffer, out frames);

                foreach (var frame in frames)
                    await DispatchFrameAsync(frame, remote, stoppingToken);

                if (frames.Count == 0 && buffer.Count > 256)
                {
                    var preview = Convert.ToHexString(buffer.Take(64).ToArray());
                    Publish($"TCP received {buffer.Count}B but could not parse JSON; hex={preview}...", "WARN");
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
            Publish($"TCP session ended: {remote}", "WARN", ex.Message);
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

    private async Task TryAutoReInjectAfterFallbackAsync(CancellationToken stoppingToken)
    {
        if (!HookInjectRefreshPolicy.ShouldLaunchInjectExe(options.Value))
            return;

        if (!HookInjectLauncher.IsWeChatRunning(options.Value.WeixinExePath))
        {
            Publish("TCP fallback: WeChat not running; manual re-inject required.", "WARN");
            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        var port = tcpListenState.ActivePort;
        if (injectLauncher.TryLaunch(out var error, bypassCooldown: true))
        {
            Publish($"Auto re-inject after TCP fallback (tcp_port={port}).");
            await sessionCoordinator.TryWeChatInitAsync("TCP fallback re-inject", stoppingToken);
        }
        else
            Publish($"Auto re-inject after TCP fallback failed: {error}", "WARN");
    }

    private void Publish(string message, string level = "INFO", string? detail = null)
    {
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            level,
            message,
            null));

        if (level.Equals("WARN", StringComparison.OrdinalIgnoreCase))
            logger.LogWarning("{Message} {Detail}", message, detail);
        else
            logger.LogInformation("{Message} {Detail}", message, detail);
    }

    public override void Dispose()
    {
        _listener?.Stop();
        base.Dispose();
    }
}
