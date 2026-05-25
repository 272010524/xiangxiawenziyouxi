using System.Net;

namespace Xiuxian.Infrastructure.Security;

/// <summary>强制 HTTP 监听仅绑定本机回环地址，拒绝 0.0.0.0 / * / + 等裸奔配置。</summary>
public static class LoopbackUrlEnforcer
{
    public const string LoopbackHost = "127.0.0.1";
    public const long DefaultMaxRequestBodyBytes = 5 * 1024 * 1024;

    public static string EnforceListenUrl(string? configuredUrl)
    {
        if (string.IsNullOrWhiteSpace(configuredUrl))
            return $"http://{LoopbackHost}:5000";

        if (!Uri.TryCreate(configuredUrl.Trim(), UriKind.Absolute, out var uri))
            return $"http://{LoopbackHost}:5000";

        if (!IsDangerousOrNonLoopbackHost(uri.Host))
            return configuredUrl.Trim();

        var port = uri.Port > 0 ? uri.Port : 5000;
        return $"{uri.Scheme}://{LoopbackHost}:{port}";
    }

    public static bool IsDangerousOrNonLoopbackHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
            return true;

        var h = host.Trim();
        if (h.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return false;

        if (h is "0.0.0.0" or "*" or "+" or "::" or "[::]")
            return true;

        if (h.StartsWith("[::]", StringComparison.Ordinal))
            return true;

        if (IPAddress.TryParse(h, out var ip))
            return !IPAddress.IsLoopback(ip);

        return !h.Equals(LoopbackHost, StringComparison.Ordinal);
    }
}
