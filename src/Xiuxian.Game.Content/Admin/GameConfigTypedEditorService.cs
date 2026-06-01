using System.Text.Json;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Content.Admin;

public sealed class GameConfigTypedEditorService(IGameConfigEditorService rawEditor)
    : IGameConfigTypedEditorService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public IReadOnlyList<ConfigFileListItem> ListConfigFiles()
    {
        var files = rawEditor.ListEditableJsonFiles();
        return files
            .Select(f =>
            {
                var visual = GameConfigTypeRegistry.TryGet(f, out _, out var t) && t != typeof(object);
                var dn = GameConfigTypeRegistry.GetDisplayName(f);
                return new ConfigFileListItem(f, dn, visual);
            })
            .Where(x => x.SupportsVisualEditor)
            .OrderBy(x => x.DisplayName, StringComparer.Create(new System.Globalization.CultureInfo("zh-CN"), false))
            .ThenBy(x => x.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public bool TryGetModelType(string fileName, out Type? modelType)
    {
        if (GameConfigTypeRegistry.TryGet(fileName, out _, out var t))
        {
            modelType = t;
            return true;
        }

        modelType = null;
        return false;
    }

    public async Task<(bool Ok, object? Model, string Message)> LoadModelAsync(string fileName, CancellationToken ct = default)
    {
        if (!TryGetModelType(fileName, out var type) || type is null)
            return (false, null, "该文件尚未注册可视化类型");

        var (ok, content, msg) = await rawEditor.ReadJsonAsync(fileName, ct);
        if (!ok || content is null)
            return (false, null, msg);

        try
        {
            var model = JsonSerializer.Deserialize(content, type, JsonOptions);
            if (model is null)
                return (false, null, "反序列化结果为空");
            return (true, model, $"已加载 {fileName}");
        }
        catch (Exception ex)
        {
            return (false, null, $"解析失败：{ex.Message}");
        }
    }

    public async Task<(bool Ok, string Message)> SaveModelAsync(string fileName, object model, CancellationToken ct = default)
    {
        if (!TryGetModelType(fileName, out var type) || type is null)
            return (false, "该文件尚未注册可视化类型");
        if (!type.IsInstanceOfType(model))
            return (false, "模型类型与文件不匹配");

        try
        {
            var json = JsonSerializer.Serialize(model, type, JsonOptions);
            using var _ = JsonDocument.Parse(json);
            return await rawEditor.SaveJsonAsync(fileName, json, ct);
        }
        catch (Exception ex)
        {
            return (false, $"序列化失败：{ex.Message}");
        }
    }
}
