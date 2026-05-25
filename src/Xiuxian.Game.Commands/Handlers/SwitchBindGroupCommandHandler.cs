using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Infrastructure.Bot;

namespace Xiuxian.Game.Commands.Handlers;

/// <summary>在新群内将旧群绑定迁移到当前群（封群换群）。</summary>
public sealed class SwitchBindGroupCommandHandler(BotSettingsStore botSettings) : ICommandHandler
{
    public string Name => "切换绑定";
    public IEnumerable<string> Aliases => ["迁移绑定", "换绑群"];

    public Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!context.Message.IsGroup)
            return Task.FromResult(CommandResult.Reply("请在微信群内发送。"));

        if (context.Args.Count < 1 || string.IsNullOrWhiteSpace(context.Args[0]))
        {
            return Task.FromResult(CommandResult.Reply("""
                用法：在新群内发送
                【切换绑定#原群ID】
                例：【切换绑定#56970395083@chatroom】
                将把原群绑定替换为当前群，玩家数据不变。
                """));
        }

        var oldId = context.Args[0].Trim();
        var (ok, msg) = botSettings.ReplaceBoundGroup(oldId, context.Message.ChatId, context.Message.ChatId);
        return Task.FromResult(CommandResult.Reply(ok ? $"✅{msg}" : msg));
    }
}
