using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class PingCommandHandler : ICommandHandler
{
    public string Name => "ping";
    public IEnumerable<string> Aliases => ["测试", "连通"];

    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var nick = context.Message.SenderNick ?? context.Message.SenderWxId;
        return Task.FromResult(CommandResult.Reply(
            $"🆗【仙途修真】机器人在线\n👤{nick}\n🕐{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n💬你发送了：{context.Message.Text}"));
    }
}
