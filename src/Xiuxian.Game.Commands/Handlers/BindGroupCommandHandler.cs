using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Infrastructure.Bot;

namespace Xiuxian.Game.Commands.Handlers;

/// <summary>在群内发送【绑定本群】，将当前群设为游戏群（需先解除后台限制或配合后台使用）。</summary>
public sealed class BindGroupFromChatHandler(BotSettingsStore botSettings) : ICommandHandler
{
    public string Name => "绑定本群";
    public IEnumerable<string> Aliases => ["绑群"];

    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!context.Message.IsGroup)
            return Task.FromResult(CommandResult.Reply("请在微信群内发送【绑定本群】。"));

        botSettings.BindGroup(context.Message.ChatId, context.Message.SenderNick ?? context.Message.ChatId);
        var total = botSettings.GetBoundChatRooms().Count;
        return Task.FromResult(CommandResult.Reply($"""
            ✅已绑定本群（共 {total} 个游戏群，数据互通）
            🆔{context.Message.ChatId}
            任意绑定群内同一微信账号数据共享。
            封群换群：新群发【切换绑定#旧群ID】或后台「切换游戏群」。
            """));
    }
}
