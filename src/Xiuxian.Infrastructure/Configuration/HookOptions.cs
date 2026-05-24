namespace Xiuxian.Infrastructure.Configuration;

public sealed class HookOptions
{
    public const string SectionName = "Hook";

    public string CallbackListenUrl { get; set; } = "http://127.0.0.1:5000";
    public string RecvMsgPath { get; set; } = "/api/recvMsg";
    public string HookApiBaseUrl { get; set; } = "http://127.0.0.1:19088";
    public int TcpPort { get; set; } = 61108;
    public int HealthCheckIntervalSeconds { get; set; } = 2;
    public int SendDelayMs { get; set; } = 50;
    public int MaxMessageLength { get; set; } = 4000;
    public bool FilterSelfMessages { get; set; } = true;
    public string? SelfWxId { get; set; }
    public bool AutoStartInject { get; set; }
    public string? InjectExePath { get; set; }
    public string? WeixinExePath { get; set; }
    public string? InjectDllPath { get; set; }
    public string? InjectJsonArgs { get; set; }
}
