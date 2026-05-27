using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Content;

/// <summary>玩法 JSON 配置加载入口。</summary>
public sealed class GameContentCatalog
{
    private readonly DataPaths _paths;

    public GameContentCatalog(DataPaths paths) => _paths = paths;

    public string CommandsConfigPath => Path.Combine(_paths.GameConfigDir, "commands.json");
    public string TextTemplatesConfigPath => Path.Combine(_paths.GameConfigDir, "text_templates.json");

    public async Task EnsureDefaultFilesAsync(CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        if (!File.Exists(CommandsConfigPath))
        {
            var defaultCommands = new
            {
                version = 1,
                note = "指令注册表由程序同步生成，后台 UI 可查看",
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

        if (!File.Exists(TextTemplatesConfigPath))
        {
            var defaultTexts = new
            {
                version = 1,
                errorPrefix = "❌",
                errors = new Dictionary<string, string>
                {
                    ["areaNotFound"] = "该区域不存在",
                    ["energyLow"] = "精力不足"
                },
                common = new Dictionary<string, string>()
            };
            await File.WriteAllTextAsync(
                TextTemplatesConfigPath,
                JsonSerializer.Serialize(defaultTexts, new JsonSerializerOptions { WriteIndented = true }),
                cancellationToken);
        }
    }
}
