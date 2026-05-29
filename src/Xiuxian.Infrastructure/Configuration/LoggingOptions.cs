namespace Xiuxian.Infrastructure.Configuration;

public sealed class LoggingOptions
{
    public const string SectionName = "Logging";

    /// <summary>运行日志页环形缓冲最大行数（仅 UI，不影响文件日志）。</summary>
    public int UiMaxEntries { get; set; } = 500;
}
