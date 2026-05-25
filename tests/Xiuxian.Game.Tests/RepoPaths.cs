namespace Xiuxian.Game.Tests;

internal static class RepoPaths
{
    public static string FindGameConfigDir()
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 10; i++)
        {
            var candidate = Path.Combine(dir, "data", "assets", "game");
            if (Directory.Exists(candidate))
                return Path.GetFullPath(candidate);
            var parent = Directory.GetParent(dir);
            if (parent is null) break;
            dir = parent.FullName;
        }

        throw new DirectoryNotFoundException("未找到 data/assets/game 目录");
    }

    public static string FindRepoRoot()
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 10; i++)
        {
            if (File.Exists(Path.Combine(dir, "Xiuxian.sln")))
                return Path.GetFullPath(dir);
            var parent = Directory.GetParent(dir);
            if (parent is null) break;
            dir = parent.FullName;
        }
        throw new DirectoryNotFoundException("未找到 Xiuxian.sln");
    }
}
