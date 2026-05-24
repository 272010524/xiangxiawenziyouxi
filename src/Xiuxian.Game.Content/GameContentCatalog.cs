using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Content;

/// <summary>构思 JSON 配置加载入口（S1 扩展热重载）。</summary>
public sealed class GameContentCatalog
{
    private readonly DataPaths _paths;

    public GameContentCatalog(DataPaths paths) => _paths = paths;

    public string CommandsConfigPath => Path.Combine(_paths.GameConfigDir, "commands.json");

    public async Task EnsureDefaultFilesAsync(CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        if (!File.Exists(CommandsConfigPath))
        {
            var defaultCommands = new
            {
                version = 1,
                note = "从 构思/ 目录导入后在此维护；后台 UI 可编辑",
                commands = new[]
                {
                    new { name = "注册", handler = "Register", help = "开启修仙" },
                    new { name = "菜单", handler = "Help", help = "指令列表" }
                }
            };
            await File.WriteAllTextAsync(
                CommandsConfigPath,
                JsonSerializer.Serialize(defaultCommands, new JsonSerializerOptions { WriteIndented = true }),
                cancellationToken);
        }
    }
}
