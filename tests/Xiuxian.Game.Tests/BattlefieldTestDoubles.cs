using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.WeChat;

namespace Xiuxian.Game.Tests;

internal sealed class FakePlayerActivityService : IPlayerActivityService
{
    private readonly Dictionary<string, string> _chat = new(StringComparer.Ordinal);
    public void SetChatId(string wxId, string chatId) => _chat[wxId] = chatId;
    public Task NoteActivityAsync(string wxId, string chatId, CancellationToken cancellationToken = default)
    {
        _chat[wxId] = chatId;
        return Task.CompletedTask;
    }
    public Task<string?> GetLastChatIdAsync(string wxId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_chat.TryGetValue(wxId, out var c) ? c : null);
}

internal sealed class FakeWeChatSender : IWeChatSender
{
    public List<(OutboundMessage Message, string SendPath)> Sent { get; } = [];

    public Task SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message.Text))
            return Task.CompletedTask;

        Sent.Add((message, OutboundSendMode.ResolvePath(message)));
        return Task.CompletedTask;
    }
}
