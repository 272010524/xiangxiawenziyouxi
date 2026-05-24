using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class RegisterCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "注册";
    public IEnumerable<string> Aliases => ["开始", "进入游戏"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var wxId = context.Message.SenderWxId;
        var nick = context.Message.SenderNick;
        var (created, player, error) = await players.RegisterAsync(wxId, nick, cancellationToken);

        if (!created && error == "已注册")
        {
            return CommandResult.Reply($"""
                道友已注册，无需重复注册。
                发送【属性】查看状态，【菜单】查看指令。
                """);
        }

        return CommandResult.Reply($"""
            🎉欢迎【{nick ?? "道友"}】踏入仙途！
            ==================
            🧼初始灵石：1000
            🌿灵草×30 ⛏玄铁×15
            🪫潜能+2
            请发送【地图】选地图 →【移动地图#2】→【历练】
            【菜单】查看全部指令
            """);
    }
}
