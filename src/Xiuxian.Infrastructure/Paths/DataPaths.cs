namespace Xiuxian.Infrastructure.Paths;

public sealed class DataPaths
{
    public string ExeDirectory { get; }
    public string DataRoot { get; }
    public string AssetsRoot { get; }
    public string EphemeralRoot { get; }
    public string ConfigFile { get; }
    public string GameConfigDir { get; }
    public string LogsDir { get; }
    public string DatabaseFile { get; }
    public string SourceGousiDir { get; }

    public DataPaths(string? exeDirectory = null)
    {
        ExeDirectory = exeDirectory ?? AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        DataRoot = Path.Combine(ExeDirectory, "data");
        AssetsRoot = Path.Combine(DataRoot, "assets");
        EphemeralRoot = Path.Combine(DataRoot, "ephemeral");
        ConfigFile = Path.Combine(AssetsRoot, "config", "appsettings.json");
        GameConfigDir = Path.Combine(AssetsRoot, "game");
        LogsDir = Path.Combine(EphemeralRoot, "logs");
        DatabaseFile = Path.Combine(AssetsRoot, "db", "xiuxian.db");
        SourceGousiDir = Path.Combine(AssetsRoot, "source", "构思");
    }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(Path.Combine(AssetsRoot, "config"));
        Directory.CreateDirectory(GameConfigDir);
        Directory.CreateDirectory(Path.Combine(AssetsRoot, "db"));
        Directory.CreateDirectory(LogsDir);
        Directory.CreateDirectory(SourceGousiDir);
        WriteLogsReadme();
    }

    public string GetTodayAppLogPath() =>
        Path.Combine(LogsDir, $"xiuxian-{DateTime.Now:yyyyMMdd}.log");

    public void WriteLogsReadme()
    {
        try
        {
            var readme = Path.Combine(LogsDir, "README.txt");
            File.WriteAllText(readme, $"""
                仙途修真 — 日志目录
                ==================
                路径：{LogsDir}

                文件说明（按天滚动，与 exe 同目录下的 data 文件夹）：
                  xiuxian-YYYYMMDD.log  总日志（含异常栈）
                  hook-YYYYMMDD.log     Hook 全部入站/出站微信报文（完整 JSON）

                界面「日志」页只显示摘要以保持流畅；查完整内容请打开本目录。
                生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}
                """);
        }
        catch
        {
            // non-fatal
        }
    }
}
