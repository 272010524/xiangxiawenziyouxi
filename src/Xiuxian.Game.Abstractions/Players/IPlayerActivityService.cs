namespace Xiuxian.Game.Abstractions.Players;

public interface IPlayerActivityService
{
    Task NoteActivityAsync(string wxId, string chatId, CancellationToken cancellationToken = default);
    Task<string?> GetLastChatIdAsync(string wxId, CancellationToken cancellationToken = default);
}
