using System.Text.Json;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Infrastructure.Admin;

public sealed class GameConfigEditorService(DataPaths paths) : IGameConfigEditorService
{
    private static readonly HashSet<string> AllowedExtensions = [".json"];

    public IReadOnlyList<string> ListEditableJsonFiles()
    {
        if (!Directory.Exists(paths.GameConfigDir))
            return [];
        return Directory.GetFiles(paths.GameConfigDir, "*.json")
            .Select(Path.GetFileName)
            .Where(n => n is not null)
            .Cast<string>()
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Task<(bool Ok, string? Content, string Message)> ReadJsonAsync(string fileName, CancellationToken ct = default)
    {
        if (!TryResolve(fileName, out var full, out var err))
            return Task.FromResult<(bool, string?, string)>((false, null, err!));
        if (!File.Exists(full))
            return Task.FromResult<(bool, string?, string)>((false, null, "文件不存在"));
        var text = File.ReadAllText(full);
        return Task.FromResult<(bool, string?, string)>((true, text, "ok"));
    }

    public async Task<(bool Ok, string Message)> SaveJsonAsync(string fileName, string content, CancellationToken ct = default)
    {
        if (!TryResolve(fileName, out var full, out var err))
            return (false, err!);
        try
        {
            using var _ = JsonDocument.Parse(content);
        }
        catch (Exception ex)
        {
            return (false, $"JSON 格式无效：{ex.Message}");
        }

        var dir = Path.GetDirectoryName(full)!;
        Directory.CreateDirectory(dir);
        var tmp = full + ".tmp";
        await File.WriteAllTextAsync(tmp, content, ct);
        File.Move(tmp, full, overwrite: true);
        return (true, $"已保存 {fileName}");
    }

    private bool TryResolve(string fileName, out string fullPath, out string? error)
    {
        fullPath = "";
        error = null;
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..") || fileName.Contains('/') || fileName.Contains('\\'))
        {
            error = "非法文件名";
            return false;
        }

        var ext = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            error = "仅允许编辑 .json";
            return false;
        }

        if (!PathGuard.TryResolveUnder(paths.GameConfigDir, fileName, out fullPath, out error))
            return false;
        return true;
    }
}
