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
    }
}
