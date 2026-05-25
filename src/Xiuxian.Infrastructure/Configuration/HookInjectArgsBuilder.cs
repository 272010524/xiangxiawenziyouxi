using System.Text.Json;

namespace Xiuxian.Infrastructure.Configuration;

/// <summary>
/// 与 inject 启动 JSON 对齐；http_callback_url 含 RecvMsgPath（如 /api/recvMsg），与常用 inject 命令一致。
/// </summary>
public static class HookInjectArgsBuilder
{
    public static string Build(HookOptions options)
    {
        var injectRecv = ToInjectReciveMode(options.ReceiveMode);
        var callbackBase = options.CallbackListenUrl.TrimEnd('/');
        var recvPath = options.RecvMsgPath.StartsWith('/') ? options.RecvMsgPath : "/" + options.RecvMsgPath;
        var callbackUrl = options.HttpCallbackIncludeRecvPath
            ? $"{callbackBase}{recvPath}"
            : callbackBase;
        var hookPort = TryParsePort(options.HookApiBaseUrl) ?? 19088;

        var payload = new Dictionary<string, object>
        {
            ["recivemode"] = injectRecv,
            ["tcp_ip"] = options.TcpListenAddress,
            ["tcp_port"] = options.TcpPort,
            ["http_server_port"] = hookPort,
            ["http_callback_url"] = callbackUrl,
            ["usedefault"] = false,
            ["start_server_while_login"] = true
        };

        return JsonSerializer.Serialize(payload);
    }

    public static string ToInjectReciveMode(string? mode)
    {
        var m = (mode ?? HookReceiveModes.Both).Trim().ToLowerInvariant();
        return m == HookReceiveModes.Http ? HookReceiveModes.Http : HookReceiveModes.Tcp;
    }

    public static string? ReadInjectReciveMode(string? injectJsonArgs)
    {
        if (string.IsNullOrWhiteSpace(injectJsonArgs)) return null;
        try
        {
            using var doc = JsonDocument.Parse(injectJsonArgs);
            if (doc.RootElement.TryGetProperty("recivemode", out var p))
                return p.GetString();
        }
        catch
        {
            if (injectJsonArgs.Contains("\"recivemode\":\"tcp\"", StringComparison.OrdinalIgnoreCase))
                return HookReceiveModes.Tcp;
            if (injectJsonArgs.Contains("\"recivemode\":\"http\"", StringComparison.OrdinalIgnoreCase))
                return HookReceiveModes.Http;
        }

        return null;
    }

    public static void AlignReceiveModeWithInjectArgs(HookOptions options)
    {
        var fromInject = ReadInjectReciveMode(options.InjectJsonArgs);
        if (fromInject is null) return;

        var inject = fromInject.Trim().ToLowerInvariant();
        if (inject == HookReceiveModes.Tcp &&
            string.Equals(options.ReceiveMode, HookReceiveModes.Http, StringComparison.OrdinalIgnoreCase))
            options.ReceiveMode = HookReceiveModes.Both;

        options.InjectJsonArgs = Build(options);
    }

    private static int? TryParsePort(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out var uri))
            return null;
        return uri.Port > 0 ? uri.Port : null;
    }
}
