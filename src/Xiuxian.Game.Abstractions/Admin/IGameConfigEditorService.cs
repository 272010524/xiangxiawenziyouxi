namespace Xiuxian.Game.Abstractions.Admin;

public interface IGameConfigEditorService
{
    IReadOnlyList<string> ListEditableJsonFiles();
    Task<(bool Ok, string? Content, string Message)> ReadJsonAsync(string fileName, CancellationToken ct = default);
    Task<(bool Ok, string Message)> SaveJsonAsync(string fileName, string content, CancellationToken ct = default);
}
