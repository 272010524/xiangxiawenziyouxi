namespace Xiuxian.Infrastructure.Configuration;

public static class HookReceiveModes
{
    /// <summary>inject recivemode=tcp，本机监听 61108。</summary>
    public const string Tcp = "tcp";
    /// <summary>inject recivemode=http，Hook PUT 到 5000 根路径下各回调路径。</summary>
    public const string Http = "http";
    /// <summary>默认：TCP 61108 + HTTP 5000 同时开启（推荐）。</summary>
    public const string Both = "both";

    public static bool EnablesTcpInbound(string? mode)
    {
        var m = (mode ?? Both).Trim().ToLowerInvariant();
        return m is Tcp or Both;
    }
}

