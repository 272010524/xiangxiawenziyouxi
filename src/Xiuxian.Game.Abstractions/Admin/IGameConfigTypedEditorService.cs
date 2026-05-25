namespace Xiuxian.Game.Abstractions.Admin;

public interface IGameConfigTypedEditorService
{
    IReadOnlyList<ConfigFileListItem> ListConfigFiles();
    bool TryGetModelType(string fileName, out Type? modelType);
    Task<(bool Ok, object? Model, string Message)> LoadModelAsync(string fileName, CancellationToken ct = default);
    Task<(bool Ok, string Message)> SaveModelAsync(string fileName, object model, CancellationToken ct = default);
}
