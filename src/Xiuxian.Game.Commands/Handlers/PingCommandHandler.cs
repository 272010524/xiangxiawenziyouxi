using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Infrastructure.Bot;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class PingCommandHandler(BotSettingsStore botSettings) : ICommandHandler
{
    public string Name => "ping";
    public IEnumerable<string> Aliases => ["测试", "连通", "PING"];

    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var nick = context.Message.SenderNick ?? context.Message.SenderWxId ?? "道友";
        var bindTag = context.Message.IsGroup && botSettings.IsChatRoomBound(context.Message.ChatId)
            ? "[绑定]"
            : "[非绑定]";
        return Task.FromResult(CommandResult.Reply($"@{nick}\n🍀我在线 {bindTag}"));
    }
}
