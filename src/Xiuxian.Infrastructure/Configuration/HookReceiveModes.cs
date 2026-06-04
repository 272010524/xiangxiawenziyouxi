namespace Xiuxian.Infrastructure.Configuration;

public static class HookReceiveModes
{
    /// <summary>Hook 以 TCP 连入本机监听端口（如 61108）。</summary>
    public const string Tcp = "tcp";

    /// <summary>Hook HTTP 推送到 CallbackListenUrl。</summary>
    public const string Http = "http";

    /// <summary>TCP + HTTP 同时开启（推荐）。</summary>
    public const string Both = "both";

    public static bool EnablesTcpInbound(string? mode)
    {
        var m = (mode ?? Both).Trim().ToLowerInvariant();
        return m is Tcp or Both;
    }

    /// <summary>写入 WechatTools config.ini 的 RecvMessageMode（both 时按 tcp）。</summary>
    public static string ResolveConfigRecvMessageMode(string? receiveMode)
    {
        var m = (receiveMode ?? Both).Trim().ToLowerInvariant();
        if (m == Both) return Tcp;
        return m == Http ? Http : Tcp;
    }
}
