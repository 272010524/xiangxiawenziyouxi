using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 同步 WechatTools config.ini。inject JSON 不等于运行时配置；若 TcpOpen=0 / RunHttp=0 则永远收不到消息。
/// </summary>
public sealed class HookWechatToolsConfigSync(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    HookTcpListenState tcpListenState,
    ILogBroadcaster logBroadcaster,
    ILogger<HookWechatToolsConfigSync> logger)
{
    private bool _loggedConfigOk;

    /// <summary>短暂关闭再开启 TcpOpen，促使已 inject 的 Hook 按最新 RecvTcp 重连。</summary>
    public async Task<bool> TryForceTcpReconnectAsync(CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        var configPath = await ResolveConfigPathAsync(cancellationToken) ?? WechatToolsIniFile.GetDefaultPath();
        if (!IsUnderWechatToolsFolder(configPath))
            return false;

        try
        {
            var current = WechatToolsIniFile.Read(configPath);
            current["TcpOpen"] = "0";
            WechatToolsIniFile.Write(configPath, current);
            var desired = BuildDesiredSettings(opts, tcpListenState);
            for (var pulse = 0; pulse < 2; pulse++)
            {
                foreach (var (key, value) in desired)
                    current[key] = value;
                WechatToolsIniFile.Write(configPath, current);
                await Task.Delay(TimeSpan.FromMilliseconds(pulse == 0 ? 900 : 400), cancellationToken);
                current["TcpOpen"] = "0";
                WechatToolsIniFile.Write(configPath, current);
                await Task.Delay(TimeSpan.FromMilliseconds(600), cancellationToken);
                current["TcpOpen"] = "1";
            }

            WechatToolsIniFile.Write(configPath, current);

            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                $"已脉冲刷新 Hook TCP（RecvTcp={desired["RecvTcp"]}）。请确认微信已手动 inject。",
                null));
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Force TCP reconnect failed");
            return false;
        }
    }

    public async Task<bool> TryApplyAsync(CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        var configPath = await ResolveConfigPathAsync(cancellationToken) ?? WechatToolsIniFile.GetDefaultPath();

        if (!IsUnderWechatToolsFolder(configPath))
        {
            logger.LogWarning("拒绝写入非 WechatTools 路径: {Path}", configPath);
            return false;
        }

        var current = WechatToolsIniFile.Read(configPath);
        var desired = BuildDesiredSettings(opts, tcpListenState);
        var changed = new List<string>();

        foreach (var (key, value) in desired)
        {
            if (!current.TryGetValue(key, out var old) ||
                !string.Equals(old, value, StringComparison.OrdinalIgnoreCase))
            {
                changed.Add($"{key}: {old ?? "(无)"} -> {value}");
                current[key] = value;
            }
        }

        if (changed.Count == 0)
        {
            if (!_loggedConfigOk)
            {
                _loggedConfigOk = true;
                logger.LogInformation("Hook config.ini OK at {Path}", configPath);
            }
            return true;
        }

        try
        {
            WechatToolsIniFile.Write(configPath, current);
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "INFO",
                $"已修正 Hook config.ini（{changed.Count} 项）→ {configPath}。若仍收不到消息请完全退出微信后重新 inject。",
                string.Join(Environment.NewLine, changed)));
            logger.LogInformation("Updated WechatTools config: {Path}", configPath);
            return true;
        }
        catch (Exception ex)
        {
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "ERROR",
                $"写入 config.ini 失败：{ex.Message}",
                configPath));
            return false;
        }
    }

    private static Dictionary<string, string> BuildDesiredSettings(HookOptions opts, HookTcpListenState tcpListenState)
    {
        var injectMode = HookInjectArgsBuilder.ReadInjectReciveMode(opts.InjectJsonArgs)
                           ?? HookInjectArgsBuilder.ToInjectReciveMode(opts.ReceiveMode);
        var callbackBase = opts.CallbackListenUrl.TrimEnd('/');
        var tcpPort = tcpListenState.ActivePort > 0 ? tcpListenState.ActivePort : opts.TcpPort;
        var tcpTarget = $"{opts.TcpListenAddress}:{tcpPort}";

        var wsPath = string.IsNullOrWhiteSpace(opts.WebSocketPath) ? "/ws" : opts.WebSocketPath;
        if (!wsPath.StartsWith('/')) wsPath = "/" + wsPath;
        var wsUrl = Uri.TryCreate(callbackBase, UriKind.Absolute, out var httpUri)
            ? $"ws://{httpUri.Host}:{httpUri.Port}{wsPath}"
            : $"ws://127.0.0.1:5000{wsPath}";

        var recvMode = HookInjectArgsBuilder.ReadInjectReciveMode(opts.InjectJsonArgs)
                         ?? HookInjectArgsBuilder.ToInjectReciveMode(opts.ReceiveMode);
        var tcpOnly = string.Equals(opts.ReceiveMode, HookReceiveModes.Tcp, StringComparison.OrdinalIgnoreCase);
        if (tcpOnly)
            recvMode = HookReceiveModes.Tcp;

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["RecvHttpUrl"] = callbackBase,
            ["RecvMessageMode"] = recvMode,
            ["TcpOpen"] = "1",
            ["RunHttp"] = tcpOnly ? "0" : "1",
            ["RecvTcp"] = tcpTarget,
            ["RecvWSUrl"] = wsUrl,
            ["befor_login_tcp"] = "0"
        };
    }

    private async Task<string?> ResolveConfigPathAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("HookApi");
            using var content = new StringContent("{}", Encoding.UTF8, "application/json");
            using var resp = await client.PostAsync("api/get_config_path", content, cancellationToken);
            if (!resp.IsSuccessStatusCode) return null;

            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("configPath", out var cp))
                return cp.GetString();
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "get_config_path failed");
        }

        return null;
    }

    private static bool IsUnderWechatToolsFolder(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            var folder = Path.GetFileName(Path.GetDirectoryName(full) ?? "");
            var file = Path.GetFileName(full);
            return folder.Equals("WechatTools", StringComparison.OrdinalIgnoreCase) &&
                   file.Equals("config.ini", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
