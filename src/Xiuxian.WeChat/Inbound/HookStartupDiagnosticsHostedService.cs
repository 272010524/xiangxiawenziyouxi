using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// Emits startup diagnostics for Hook receive/send paths without touching the
/// TCP listener. A synthetic TCP probe can create a fake Hook connection.
/// </summary>
public sealed class HookStartupDiagnosticsHostedService(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    HookTcpListenState tcpListenState,
    ILogBroadcaster logBroadcaster,
    ILogger<HookStartupDiagnosticsHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        var opts = options.Value;
        var httpBase = opts.CallbackListenUrl.TrimEnd('/');
        var tcpPort = opts.TcpPort;

        Publish($"Diagnostic: receive HTTP={httpBase} (PUT /active group push etc.) | TCP={opts.TcpListenAddress}:{tcpPort} | send HookAPI={opts.HookApiBaseUrl}");

        var activeTcpPort = tcpListenState.ActivePort;
        if (activeTcpPort > 0)
            Publish($"Diagnostic: TCP listener is active on {opts.TcpListenAddress}:{activeTcpPort}; waiting for real Hook data.");
        else
            Publish($"Diagnostic: TCP listener is not active yet on {opts.TcpListenAddress}:{tcpPort}; startup listener will keep retrying.", "WARN");

        try
        {
            var client = httpClientFactory.CreateClient("HookProbe");
            using var resp = await client.GetAsync($"{httpBase}/api/recvMsg", stoppingToken);
            Publish($"Diagnostic: HTTP self-check GET /api/recvMsg => {(int)resp.StatusCode}");
        }
        catch (Exception ex)
        {
            Publish($"Diagnostic: HTTP self-check failed - {ex.Message}", "WARN");
        }

        await TryReadHookConfigPathAsync(stoppingToken);
    }

    private async Task TryReadHookConfigPathAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("HookApi");
            using var content = new StringContent("{}", Encoding.UTF8, "application/json");
            using var resp = await client.PostAsync("api/get_config_path", content, cancellationToken);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            if (!resp.IsSuccessStatusCode)
                return;

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("configPath", out var cp))
            {
                var path = cp.GetString();
                if (!string.IsNullOrWhiteSpace(path))
                    Publish($"Diagnostic: Hook config path {path}");
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "get_config_path failed");
        }
    }

    private void Publish(string message, string level = "INFO") =>
        logBroadcaster.Publish(new LogEntry(DateTimeOffset.UtcNow, LogCategory.System, level, message, null));
}
