namespace Xiuxian.Game.Core.Battlefield;

public static class BattlefieldPendingReportStatus
{
    public const string Pending = "pending";
    public const string Sent = "sent";
    public const string Failed = "failed";
}

public sealed class BattlefieldPendingReport
{
    public string Id { get; set; } = "";
    public string WxId { get; set; } = "";
    public string? ChatId { get; set; }
    public string Text { get; set; } = "";
    public string Status { get; set; } = BattlefieldPendingReportStatus.Pending;
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? NextRetryAt { get; set; }
}

public sealed class BattlefieldPendingReportFile
{
    public List<BattlefieldPendingReport> Reports { get; set; } = [];
}
